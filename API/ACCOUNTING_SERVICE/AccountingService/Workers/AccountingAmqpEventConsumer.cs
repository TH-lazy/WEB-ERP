using System.Text.Json;
using AccountingService.Repositories;
using ERP.BuildingBlocks.Messaging;

namespace AccountingService.Workers;

/// <summary>
/// V20.0 (DEF-V20-007): Concrete AMQP Consumer cho AccountingService.
/// Lắng nghe RabbitMQ topic exchange (PayrollApproved, WorkOrderMaterialIssued, WorkOrderCompleted)
/// và hạch toán idempotent qua Stored Procedure (Inbox pattern).
/// </summary>
public sealed class AccountingAmqpEventConsumer : AmqpEventBusConsumerBase
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AccountingAmqpEventConsumer> _logger;

    public AccountingAmqpEventConsumer(
        IConfiguration config,
        IServiceScopeFactory scopeFactory,
        ILogger<AccountingAmqpEventConsumer> logger)
        : base(config, logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override string QueueName => "erp.accounting.events";

    protected override IReadOnlyList<string> RoutingKeys => new[]
    {
        "PayrollApproved",
        "WorkOrderMaterialIssued",
        "WorkOrderCompleted"
    };

    protected override async Task<bool> HandleMessageAsync(string routingKey, Guid messageId, string payloadJson, CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(payloadJson);
        var root = doc.RootElement;
        if (!root.TryGetProperty("organizationId", out var orgProp) || !Guid.TryParse(orgProp.GetString(), out var orgId))
        {
            _logger.LogWarning("AccountingAmqpEventConsumer skipping {RoutingKey} ({MessageId}): missing organizationId.", routingKey, messageId);
            return true;
        }

        using var scope = _scopeFactory.CreateScope();
        var eventsRepo = scope.ServiceProvider.GetRequiredService<AccountingV20EventsRepository>();

        if (string.Equals(routingKey, "PayrollApproved", StringComparison.OrdinalIgnoreCase))
        {
            var year = root.TryGetProperty("periodYear", out var y) ? y.GetInt32() : DateTime.UtcNow.Year;
            var month = root.TryGetProperty("periodMonth", out var m) ? m.GetInt32() : DateTime.UtcNow.Month;
            var gross = root.TryGetProperty("totalGrossSalary", out var g) ? g.GetDecimal() : 0m;
            var empIns = root.TryGetProperty("totalEmpInsurance", out var ei) ? ei.GetDecimal() : 0m;
            var erIns = root.TryGetProperty("totalErInsurance", out var eri) ? eri.GetDecimal() : 0m;
            var pit = root.TryGetProperty("totalPitTax", out var p) ? p.GetDecimal() : 0m;
            var net = root.TryGetProperty("totalNetSalary", out var n) ? n.GetDecimal() : 0m;
            await eventsRepo.PostPayrollAsync(messageId, orgId, year, month, gross, empIns, erIns, pit, net);
            return true;
        }

        if (string.Equals(routingKey, "WorkOrderMaterialIssued", StringComparison.OrdinalIgnoreCase))
        {
            var woNo = root.TryGetProperty("workOrderNo", out var w) ? w.GetString() ?? "WO" : "WO";
            var amt = root.TryGetProperty("materialCost154", out var a) ? a.GetDecimal() : 0m;
            if (amt > 0m)
                await eventsRepo.PostManufacturingWipAsync(messageId, orgId, woNo, "MATERIAL_ISSUED", amt);
            return true;
        }

        if (string.Equals(routingKey, "WorkOrderCompleted", StringComparison.OrdinalIgnoreCase))
        {
            var woNo = root.TryGetProperty("workOrderNo", out var w) ? w.GetString() ?? "WO" : "WO";
            var amt = root.TryGetProperty("totalWipAmount", out var a) ? a.GetDecimal() : 0m;
            if (amt > 0m)
                await eventsRepo.PostManufacturingWipAsync(messageId, orgId, woNo, "FG_COMPLETED", amt);
            return true;
        }

        return true;
    }
}
