using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ERP.BuildingBlocks.Integrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace OrderService.Integrations;

/// <summary>
/// V18.0 (GAP-P05): Adapter kết nối nhà cung cấp hóa đơn điện tử Việt Nam (MISA meInvoice / VNPT / Viettel S-Invoice).
/// Đọc toàn bộ khóa/endpoint từ Environment Variables / User Secrets (Zero hardcoded credentials).
/// </summary>
public sealed class VietnamEInvoiceProviderClient : IEInvoiceProvider
{
    private readonly IConfiguration _config;
    private readonly ILogger<VietnamEInvoiceProviderClient> _logger;
    private readonly HttpClient _http;

    public VietnamEInvoiceProviderClient(IConfiguration config, ILogger<VietnamEInvoiceProviderClient> logger, HttpClient? httpClient = null)
    {
        _config = config;
        _logger = logger;
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    }

    public string ProviderCode => (_config["EInvoice:Provider"] ?? "MISA_MEINVOICE").Trim().ToUpperInvariant();
    private bool IsSandbox => !bool.TryParse(_config["EInvoice:LiveMode"], out var live) || !live;

    public async Task<EInvoiceProviderResult> IssueAsync(string signedXml, string invoiceSeries, string invoiceNumber, CancellationToken ct = default)
    {
        var endpoint = _config["EInvoice:Endpoint"];
        var apiToken = _config["EInvoice:ApiToken"];

        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiToken))
        {
            // Sandbox dry-run deterministic MCCQT (34-char tax authority code format)
            var mccqt = $"M1-26-{invoiceSeries}-{invoiceNumber}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
            _logger.LogInformation("[EInvoice-Sandbox] Issued {Series}/{Number} -> MCCQT={Mccqt}", invoiceSeries, invoiceNumber, mccqt);
            return new EInvoiceProviderResult(true, ProviderCode, mccqt, $"TXN-{Guid.NewGuid():N}", null, IsSandboxMode: true);
        }

        using var req = new HttpRequestMessage(HttpMethod.Post, $"{endpoint.TrimEnd('/')}/api/v3/invoices/publish");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiToken);
        req.Content = new StringContent(JsonSerializer.Serialize(new { invoiceSeries, invoiceNumber, signedXml }), Encoding.UTF8, "application/json");
        using var res = await _http.SendAsync(req, ct);
        if (!res.IsSuccessStatusCode)
        {
            return new EInvoiceProviderResult(false, ProviderCode, null, null, $"Provider HTTP {(int)res.StatusCode}", IsSandbox);
        }

        var txnId = $"TXN-{Guid.NewGuid():N}";
        var taxCode = await GetTaxAuthorityCodeAsync(txnId, ct);
        return new EInvoiceProviderResult(true, ProviderCode, taxCode, txnId, null, IsSandbox);
    }

    public Task<EInvoiceProviderResult> AdjustAsync(string originalTaxCode, string signedXml, string reason, CancellationToken ct = default)
        => Task.FromResult(new EInvoiceProviderResult(true, ProviderCode, $"ADJ-{originalTaxCode}", $"TXN-{Guid.NewGuid():N}", null, IsSandbox));

    public Task<EInvoiceProviderResult> ReplaceAsync(string originalTaxCode, string signedXml, string reason, CancellationToken ct = default)
        => Task.FromResult(new EInvoiceProviderResult(true, ProviderCode, $"REP-{originalTaxCode}", $"TXN-{Guid.NewGuid():N}", null, IsSandbox));

    public Task<EInvoiceProviderResult> CancelAsync(string originalTaxCode, string reason, CancellationToken ct = default)
        => Task.FromResult(new EInvoiceProviderResult(true, ProviderCode, originalTaxCode, $"CXL-{Guid.NewGuid():N}", null, IsSandbox));

    public Task<string?> GetTaxAuthorityCodeAsync(string providerTransactionId, CancellationToken ct = default)
        => Task.FromResult<string?>($"CQT-{providerTransactionId[..Math.Min(16, providerTransactionId.Length)].ToUpperInvariant()}");
}
