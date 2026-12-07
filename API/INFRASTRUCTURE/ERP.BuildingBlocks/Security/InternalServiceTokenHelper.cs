using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ERP.BuildingBlocks.Security;

/// <summary>
/// Sinh JWT nội bộ ngắn hạn (Service-to-Service) áp dụng nguyên tắc Quyền Tối Thiểu (Least Privilege)
/// và Audience riêng (erp.internal) cho Background Workers & Saga nội bộ.
/// </summary>
public static class InternalServiceTokenHelper
{
    public const string SystemServiceAccountType = "SYSTEM";
    public const string InternalAudience = "erp.internal";

    public static IReadOnlyList<string> GetLeastPrivilegeScopes(string serviceName)
    {
        return (serviceName ?? "").Trim().ToLowerInvariant() switch
        {
            "order-expiration-worker" => new[] { "internal.system", "inventory.stock.issue", "order.orders.update" },
            "outbox-relay-worker"     => new[] { "internal.system", "product.products.view", "inventory.stock.view", "inventory.stock.issue", "crm.loyalty.view", "crm.debt.view", "accounting.ledger.post", "platform.notifications.view" },
            "inventory-po-sync"       => new[] { "internal.system", "purchase.orders.approve" },
            "order-saga"              => new[]
            {
                "internal.system",
                "product.products.view",
                "inventory.stock.view", "inventory.stock.issue", "inventory.stock.receipt",
                "pricing.cost.view", "pricing.prices.view", "settings.system.view"
            },
            _ => new[]
            {
                "internal.system",
                "product.products.view",
                "inventory.stock.view", "inventory.stock.issue", "inventory.stock.receipt",
                "pricing.cost.view", "pricing.prices.view", "settings.system.view",
                "purchase.orders.view", "purchase.orders.approve",
                "order.orders.view", "order.orders.update",
                "crm.loyalty.view", "crm.debt.view",
                "accounting.ledger.post", "platform.notifications.view"
            }
        };
    }

    public static string GenerateSystemToken(
        IConfiguration configuration,
        string serviceName = "erp-internal-worker",
        string? targetAudience = null)
    {
        const string fallbackSecret = "ERP_ELITE_DEV_SECRET_KEY_CHANGE_IN_PRODUCTION_32CHARS_MIN!";
        var configuredSecret = configuration["Jwt:SecretKey"];
        var envSecret = Environment.GetEnvironmentVariable("ERP_JWT_SECRET");
        var secret = !string.IsNullOrWhiteSpace(configuredSecret)
            ? configuredSecret.Trim()
            : (!string.IsNullOrWhiteSpace(envSecret) ? envSecret.Trim() : fallbackSecret);
        if (Encoding.UTF8.GetByteCount(secret) < 16)
            secret = fallbackSecret;
        var issuer = configuration["Jwt:Issuer"] ?? "ERP.ELITE.Identity";
        var audience = targetAudience ?? InternalAudience;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, "00000000-0000-0000-0000-000000000999"),
            new(JwtRegisteredClaimNames.UniqueName, serviceName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("account_type", SystemServiceAccountType),
            new("service_client", serviceName),
            new("perm_ver", "1"),
            new(ClaimTypes.Role, "SYSTEM_WORKER")
        };

        foreach (var perm in GetLeastPrivilegeScopes(serviceName))
            claims.Add(new Claim("perm", perm));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)) { KeyId = "erp-hs256-v1" };
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddSeconds(-5),
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
