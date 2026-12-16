using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Integrations;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using OrderService.Data;
using OrderService.Integrations;

namespace OrderService.Controllers;

public sealed class IssueEInvoiceRequest
{
    public Guid OrderId { get; set; }
    [Required] public string InvoiceSeries { get; set; } = "1C26TAA";
    public string? InvoiceNumber { get; set; }
    public string? BuyerTaxCode { get; set; }
    public string? BuyerName { get; set; }
    public string? BuyerAddress { get; set; }
    public decimal TotalBeforeTax { get; set; }
    public decimal TotalTax { get; set; }
    public decimal GrandTotal { get; set; }
}

public sealed class EInvoiceLifecycleActionRequest
{
    [Required, StringLength(500, MinimumLength = 3)]
    public string Reason { get; set; } = string.Empty;
}

public sealed class EInvoiceRepository
{
    private readonly OrderDbContext _db;
    public EInvoiceRepository(OrderDbContext db) => _db = db;

    public async Task<PagedResult<dynamic>> GetPagedAsync(Guid organizationId, string? status, int page, int pageSize)
    {
        using var conn = _db.CreateConnection();
        using var multi = await conn.QueryMultipleAsync(
            "ord.usp_EInvoice_GetPaged",
            new { OrganizationId = organizationId, Status = status, Page = page, PageSize = pageSize },
            commandType: CommandType.StoredProcedure);
        var items = (await multi.ReadAsync<dynamic>()).ToList();
        var total = await multi.ReadFirstOrDefaultAsync<int>();
        return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task<dynamic?> CreateDraftAsync(Guid orgId, IssueEInvoiceRequest req, string invNumber, string providerCode, string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "ord.usp_EInvoice_CreateDraft",
            new
            {
                OrganizationId = orgId,
                req.OrderId,
                ActionType = "ISSUE",
                ProviderCode = providerCode,
                req.InvoiceSeries,
                InvoiceNumber = invNumber,
                req.BuyerTaxCode,
                req.BuyerName,
                req.TotalBeforeTax,
                req.TotalTax,
                req.GrandTotal,
                Actor = actor
            },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<dynamic?> MarkSignedAsync(Guid orgId, Guid eInvoiceId, string mccqt, string providerTxnId, string signedXml, string sha256, string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "ord.usp_EInvoice_MarkSigned",
            new
            {
                OrganizationId = orgId,
                EInvoiceId = eInvoiceId,
                TaxAuthorityCode = mccqt,
                ProviderTxnId = providerTxnId,
                SignedXml = signedXml,
                SignedXmlSha256 = sha256,
                Actor = actor
            },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<dynamic?> MarkLifecycleAsync(Guid orgId, Guid eInvoiceId, string targetStatus, string reason, string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "ord.usp_EInvoice_MarkAdjustedOrCancelled",
            new { OrganizationId = orgId, EInvoiceId = eInvoiceId, TargetStatus = targetStatus, Reason = reason, Actor = actor },
            commandType: CommandType.StoredProcedure);
    }
}

public sealed class EInvoiceAppService
{
    private readonly EInvoiceRepository _repo;
    private readonly IEInvoiceProvider _provider;
    private readonly IConfiguration _config;

    public EInvoiceAppService(EInvoiceRepository repo, IEInvoiceProvider provider, IConfiguration config)
    {
        _repo = repo;
        _provider = provider;
        _config = config;
    }

    public Task<PagedResult<dynamic>> GetPagedAsync(Guid orgId, string? status, int page, int pageSize)
    {
        var (p, ps) = PaginationGuard.ValidateAndClamp(page, pageSize, 100);
        return _repo.GetPagedAsync(orgId, status, p, ps);
    }

    public async Task<dynamic?> IssueSignedInvoiceAsync(Guid orgId, IssueEInvoiceRequest req, string actor, CancellationToken ct)
    {
        var invNo = string.IsNullOrWhiteSpace(req.InvoiceNumber)
            ? DateTime.UtcNow.ToString("HHmmssff")
            : req.InvoiceNumber.Trim();

        try
        {
            var draft = await _repo.CreateDraftAsync(orgId, req, invNo, _provider.ProviderCode, actor);
            Guid eInvoiceId = draft!.EInvoiceId;

            var xml = VietnamEInvoiceXmlBuilder.BuildNd123Xml(new EInvoiceXmlInput(
                req.InvoiceSeries, invNo, DateTime.UtcNow,
                _config["EInvoice:SellerTaxCode"] ?? "0316868001",
                _config["EInvoice:SellerName"] ?? "ERP ELITE Enterprise",
                _config["EInvoice:SellerAddress"] ?? "TP. Hồ Chí Minh",
                req.BuyerTaxCode ?? string.Empty,
                req.BuyerName ?? "Khách lẻ",
                req.BuyerAddress ?? string.Empty,
                "TM/CK", req.TotalBeforeTax, req.TotalTax, req.GrandTotal,
                new[] { new EInvoiceXmlLine(1, "ORDER", $"Đơn hàng {req.OrderId:N}", "Gói", 1m, req.TotalBeforeTax, 10m, req.TotalBeforeTax) }));

            using var cert = ResolveSigningCertificate();
            var signed = XmlDsigEInvoiceSigner.SignNd123Xml(xml, cert);
            var provRes = await _provider.IssueAsync(signed.SignedXml, req.InvoiceSeries, invNo, ct);
            if (!provRes.Success)
                throw new ServiceUnavailableException($"Phát hành hóa đơn điện tử thất bại: {provRes.ErrorMessage}");

            return await _repo.MarkSignedAsync(orgId, eInvoiceId, provRes.TaxAuthorityCode ?? "", provRes.ProviderTransactionId ?? "", signed.SignedXml, signed.SignedXmlSha256, actor);
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<dynamic?> ApplyLifecycleAsync(Guid orgId, Guid eInvoiceId, string targetStatus, string reason, string actor)
    {
        try
        {
            return await _repo.MarkLifecycleAsync(orgId, eInvoiceId, targetStatus, reason, actor);
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    private X509Certificate2 ResolveSigningCertificate()
    {
        var certPath = _config["EInvoice:SigningCertPath"];
        var certPassword = _config["EInvoice:SigningCertPassword"];
        if (!string.IsNullOrWhiteSpace(certPath) && File.Exists(certPath))
        {
            return new X509Certificate2(certPath, certPassword, X509KeyStorageFlags.Exportable);
        }

        // Sandbox self-signed ephemeral cert when no HSM/PFX configured
        using var rsa = RSA.Create(2048);
        var csr = new CertificateRequest("CN=ERP-ELITE-SANDBOX-EINVOICE, C=VN", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var self = csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        return new X509Certificate2(self.Export(X509ContentType.Pfx, "sandbox"), "sandbox", X509KeyStorageFlags.Exportable);
    }
}

[ApiController]
[Route("api/einvoices")]
public sealed class EInvoicesController : ControllerBase
{
    private readonly EInvoiceAppService _service;
    private readonly TenantContext _tenant;

    public EInvoicesController(EInvoiceAppService service, TenantContext tenant)
    {
        _service = service;
        _tenant = tenant;
    }

    [HttpGet]
    [Authorize(Policy = "order.orders.view")]
    public async Task<IActionResult> GetPaged([FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
        var paged = await _service.GetPagedAsync(_tenant.OrganizationId.Value, status, page, pageSize);
        return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged));
    }

    [HttpPost("issue")]
    [Authorize(Policy = "order.orders.update")]
    public async Task<IActionResult> Issue([FromBody] IssueEInvoiceRequest req, CancellationToken ct)
    {
        if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
        var saved = await _service.IssueSignedInvoiceAsync(_tenant.OrganizationId.Value, req, User.Identity?.Name ?? "admin", ct);
        return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã ký số XMLDSig & phát hành hóa đơn điện tử NĐ 123."));
    }

    [HttpPost("{id:guid}/adjust")]
    [Authorize(Policy = "order.orders.update")]
    public async Task<IActionResult> Adjust(Guid id, [FromBody] EInvoiceLifecycleActionRequest req)
    {
        if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
        var saved = await _service.ApplyLifecycleAsync(_tenant.OrganizationId.Value, id, "ADJUSTED", req.Reason, User.Identity?.Name ?? "admin");
        return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lập hóa đơn điều chỉnh NĐ 123."));
    }

    [HttpPost("{id:guid}/replace")]
    [Authorize(Policy = "order.orders.update")]
    public async Task<IActionResult> Replace(Guid id, [FromBody] EInvoiceLifecycleActionRequest req)
    {
        if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
        var saved = await _service.ApplyLifecycleAsync(_tenant.OrganizationId.Value, id, "REPLACED", req.Reason, User.Identity?.Name ?? "admin");
        return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lập hóa đơn thay thế NĐ 123."));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = "order.orders.cancel")]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] EInvoiceLifecycleActionRequest req)
    {
        if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
        var saved = await _service.ApplyLifecycleAsync(_tenant.OrganizationId.Value, id, "CANCELLED", req.Reason, User.Identity?.Name ?? "admin");
        return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã hủy hóa đơn điện tử NĐ 123."));
    }
}
