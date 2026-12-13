using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ERP.QA.Contracts;
using ERP.QA.Domain.Entities;
using ERP.QA.Domain.Services;
using Microsoft.Data.SqlClient;

namespace ERP.QA.Application;

/// <summary>
/// Section 9 — Versioned Business Rule Registry across all 10 ERP ELITE modules.
/// Explicitly tags rule origin, flags confirmed Requirement Conflicts, and computes Change Impact.
/// </summary>
public sealed class BusinessRuleRegistryService
{
    private readonly List<BusinessRuleRecord> _rules;

    public BusinessRuleRegistryService()
    {
        _rules = BuildDefaultRules();
    }

    public IReadOnlyList<BusinessRuleRecord> GetAllRules(string? module = null)
    {
        if (string.IsNullOrWhiteSpace(module)) return _rules;
        return _rules.Where(r => r.Module.Equals(module.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
    }

    public object AnalyzeImpactOfRuleChange(string ruleCode)
    {
        var rule = _rules.FirstOrDefault(r => r.RuleCode.Equals(ruleCode.Trim(), StringComparison.OrdinalIgnoreCase));
        if (rule == null)
            return new { found = false, ruleCode, impactedTestCases = Array.Empty<string>(), impactedModules = Array.Empty<string>() };

        var relatedInModule = _rules
            .Where(r => r.Module.Equals(rule.Module, StringComparison.OrdinalIgnoreCase) && !r.RuleCode.Equals(rule.RuleCode, StringComparison.OrdinalIgnoreCase))
            .Select(r => r.RuleCode)
            .ToList();

        return new
        {
            found = true,
            rule.RuleCode,
            rule.Module,
            rule.Version,
            rule.Origin,
            rule.ApprovalStatus,
            rule.HasRequirementConflict,
            rule.ConflictDetail,
            impactedTestCases = rule.RelatedTestCases,
            siblingModuleRules = relatedInModule,
            recommendedSuite = $"REGRESSION_{rule.Module}"
        };
    }

    private static List<BusinessRuleRecord> BuildDefaultRules() => new()
    {
        // IAM
        new()
        {
            RuleCode = "BR-IAM-01", Module = "IAM",
            Description = "All staff/customer passwords MUST be hashed with PBKDF2-SHA256 (never plaintext or weak SHA/MD5).",
            Formula = "PasswordHash LIKE 'PBKDF2$%' AND Iterations >= 100000",
            Preconditions = "User account exists in Shop_IdentityDb.iam.Users",
            Conditions = "On user register, password reset, or seed",
            ExpectedBehavior = "Every user row starts with PBKDF2$ prefix; legacy hashes rejected or force-rotated",
            Exceptions = "None",
            RequirementReference = "SEC-IAM-01",
            Severity = "S0_BLOCKER", Version = "1.0", Origin = BusinessRuleOrigin.APPROVED_BUSINESS_RULE,
            RelatedTestCases = new() { "QA-SQL-PBKDF2-01", "REG-SEC-01" }
        },
        new()
        {
            RuleCode = "BR-IAM-02", Module = "IAM",
            Description = "Customer accounts are strictly forbidden from accessing Admin/Staff or QA Platform endpoints.",
            Formula = "AccountType == 'CUSTOMER' => HTTP 403 on Staff/Admin/QA routes",
            Preconditions = "Authenticated JWT with Customer role or AccountType=CUSTOMER",
            Conditions = "Any request to Admin Portal APIs or QA Control Plane",
            ExpectedBehavior = "HTTP 403 Forbidden with audit log entry",
            Exceptions = "Storefront customer self-service endpoints only",
            RequirementReference = "SEC-IAM-02 / BUG-SEC-01",
            Severity = "S0_BLOCKER", Version = "1.0", Origin = BusinessRuleOrigin.APPROVED_BUSINESS_RULE,
            RelatedTestCases = new() { "SEC-RBAC-01", "QA-AUTHZ-CUSTOMER-BLOCK" }
        },
        new()
        {
            RuleCode = "BR-IAM-03", Module = "IAM",
            Description = "Tenant Isolation: OrganizationId MUST come from verified JWT claim, never blindly trusted from request header/body.",
            Formula = "EffectiveOrgId == Jwt.OrganizationId (Cross-Tenant ID => 403/404)",
            Preconditions = "Multi-tenant organization A and organization B exist",
            Conditions = "Any tenant-scoped API or SQL RLS query",
            ExpectedBehavior = "Actor in Org A gets 0 records from Org B; SQL RLS fails closed when SESSION_CONTEXT is NULL",
            Exceptions = "SYS_ADMIN cross-org audit views with explicit audit logging",
            RequirementReference = "SEC-TENANT-01 / BUG-DB-01",
            Severity = "S0_BLOCKER", Version = "1.1", Origin = BusinessRuleOrigin.CODE_DERIVED_RULE,
            HasRequirementConflict = true,
            ConflictDetail = "SQL RLS predicate in Shop_CatalogDb returns all 43,235 products when SESSION_CONTEXT('OrganizationId') IS NULL instead of failing closed (BUG-DB-01).",
            ApprovalStatus = "CONFLICT",
            RelatedTestCases = new() { "REG-DB-01-RLS", "SEC-TENANT-01" }
        },

        // CATALOG
        new()
        {
            RuleCode = "BR-CAT-01", Module = "CATALOG",
            Description = "SKU code and EAN-13 barcode MUST be unique per tenant and non-empty.",
            Formula = "UNIQUE(OrganizationId, SkuCode) AND LEN(TRIM(SkuCode)) BETWEEN 1 AND 64",
            Preconditions = "Catalog database active",
            Conditions = "Create or update Product/Variant",
            ExpectedBehavior = "Duplicate SKU/Barcode returns HTTP 409 Conflict; empty/whitespace returns HTTP 400",
            Exceptions = "Soft-deleted SKU reuse only if explicitly archived",
            RequirementReference = "CAT-01 / SQL UNIQUE Constraint",
            Severity = "S1_CRITICAL", Version = "1.0", Origin = BusinessRuleOrigin.DATABASE_CONSTRAINT,
            RelatedTestCases = new() { "CAT-DUP-SKU-01", "CAT-DUP-BARCODE-01" }
        },
        new()
        {
            RuleCode = "BR-CAT-02", Module = "CATALOG",
            Description = "Product unit price MUST be strictly >= 0 and Server Catalog Price is authoritative during checkout.",
            Formula = "UnitPrice >= 0 AND OrderLine.UnitPrice == Catalog.ActivePrice (unless Staff Override permission)",
            Preconditions = "Active SKU in Shop_CatalogDb",
            Conditions = "Catalog price update or Storefront order creation",
            ExpectedBehavior = "Negative price rejected (HTTP 400); client price tampering ignored/rejected",
            Exceptions = "Authorized POS discount with audit trail",
            RequirementReference = "FIN-PRICE-01 / BUG-FIN-01",
            Severity = "S0_BLOCKER", Version = "1.0", Origin = BusinessRuleOrigin.APPROVED_BUSINESS_RULE,
            RelatedTestCases = new() { "FIN-NEG-PRICE-01", "REG-FIN-01" }
        },

        // INVENTORY
        new()
        {
            RuleCode = "BR-INV-01", Module = "INVENTORY",
            Description = "Inventory conservation: QtyOnHand >= 0, QtyReserved >= 0, QtyReserved <= QtyOnHand, QtyAvailable == QtyOnHand - QtyReserved.",
            Formula = "QtyOnHand >= 0 AND QtyReserved >= 0 AND QtyReserved <= QtyOnHand AND QtyAvailable = QtyOnHand - QtyReserved",
            Preconditions = "Row in Shop_InventoryDb.inv.InventoryBalances",
            Conditions = "Reserve, Release, Issue, Receive, Return, Adjust, Transfer",
            ExpectedBehavior = "Zero rows violate conservation invariant; concurrent reservations use optimistic lock/serializable guard",
            Exceptions = "None (overselling forbidden)",
            RequirementReference = "INV-01 / SQL CHECK",
            Severity = "S0_BLOCKER", Version = "1.0", Origin = BusinessRuleOrigin.DATABASE_CONSTRAINT,
            RelatedTestCases = new() { "QA-SQL-INV-01", "INV-CONSERVATION-01" }
        },
        new()
        {
            RuleCode = "BR-INV-02", Module = "INVENTORY",
            Description = "MWAC (Moving Weighted Average Cost): Inbound receipt with UnitCost <= 0 MUST NOT silently dilute AvgCost toward zero.",
            Formula = "NewAvgCost = (OldQty * OldAvgCost + InQty * InUnitCost) / (OldQty + InQty); InUnitCost > 0 required for purchased goods",
            Preconditions = "Existing stocked balance with AvgCost > 0",
            Conditions = "Goods Receipt / Stock-In",
            ExpectedBehavior = "Zero-cost inbound blocked or routed to explicit Free-Goods policy without corrupting valuation",
            Exceptions = "Promotional free samples with dedicated accounting flag",
            RequirementReference = "FIN-INV-02 / BUG-FIN-05",
            Severity = "S0_BLOCKER", Version = "1.1", Origin = BusinessRuleOrigin.APPROVED_BUSINESS_RULE,
            HasRequirementConflict = true,
            ConflictDetail = "Baseline SQL reconciliation verifies 0 stocked rows with AvgCost = 0 and QtyOnHand > 0 (BUG-FIN-05).",
            ApprovalStatus = "CONFLICT",
            RelatedTestCases = new() { "QA-FIN-MWAC-01", "QA-SQL-ZEROCOST-01", "REG-FIN-05" }
        },
        new()
        {
            RuleCode = "BR-INV-03", Module = "INVENTORY",
            Description = "Outbox events MUST be drained by background publisher with idempotent EventId deduplication.",
            Formula = "COUNT(msg.OutboxMessages WHERE Status='Pending' AND Age > 5m) == 0",
            Preconditions = "Inventory mutation creates outbox message",
            Conditions = "Outbox worker polling cycle",
            ExpectedBehavior = "Pending outbox messages processed once; duplicate delivery causes zero double deduction",
            Exceptions = "RabbitMQ intentionally offline in local dev (must be reported as BLOCKED/DEGRADED)",
            RequirementReference = "EVT-INV-01 / BUG-DB-03",
            Severity = "S1_CRITICAL", Version = "1.0", Origin = BusinessRuleOrigin.CODE_DERIVED_RULE,
            RelatedTestCases = new() { "RECON-OUTBOX-01", "EVT-IDEMPOTENCY-01" }
        },

        // ORDER
        new()
        {
            RuleCode = "BR-ORD-01", Module = "ORDER",
            Description = "Sales Order financial formula: LineTotal = Qty*UnitPrice - LineDiscount; GrandTotal = Subtotal - OrderDiscount + Tax + Shipping >= 0.",
            Formula = "TaxBase = MAX(0, Subtotal - Discount); VAT = ROUND(TaxBase * TaxRate, 2); GrandTotal = TaxBase + VAT + Shipping",
            Preconditions = "Order lines >= 1, Qty > 0, TaxRate in [0, 0.30]",
            Conditions = "Order Create, Recalculate, Return, Refund",
            ExpectedBehavior = "Zero negative GrandTotal; consistent VAT unit (0.10 vs 10%) across Order & Accounting",
            Exceptions = "None",
            RequirementReference = "ORD-FIN-01 / BUG-FIN-01 / BUG-FIN-03",
            Severity = "S0_BLOCKER", Version = "1.2", Origin = BusinessRuleOrigin.APPROVED_BUSINESS_RULE,
            HasRequirementConflict = true,
            ConflictDetail = "Requirement Conflict (BUG-FIN-03): OrderService treats TaxRate as percentage (10) in some paths while Accounting/Oracle formulas expect fraction (0.10), causing 100x VAT distortion if normalized inconsistently.",
            ApprovalStatus = "CONFLICT",
            RelatedTestCases = new() { "FIN-VAT-DIFF-01", "REG-FIN-03" }
        },
        new()
        {
            RuleCode = "BR-ORD-02", Module = "ORDER",
            Description = "Sales Order State Machine: Strict transition guard; Partial Return MUST transition to PARTIALLY_RETURNED, NOT RETURNED.",
            Formula = "ReturnQty < OrderedQty => PARTIALLY_RETURNED; ReturnQty == OrderedQty => RETURNED",
            Preconditions = "Order in DELIVERED/COMPLETED state",
            Conditions = "ord.usp_Order_Return_Create invoked",
            ExpectedBehavior = "Partial return preserves ability to return remaining items; terminal CANCELLED/RETURNED orders reject Ship/Pay",
            Exceptions = "None",
            RequirementReference = "ORD-STATE-01 / BUG-ORD-01",
            Severity = "S1_CRITICAL", Version = "1.1", Origin = BusinessRuleOrigin.CODE_DERIVED_RULE,
            HasRequirementConflict = true,
            ConflictDetail = "ord.usp_Order_Return_Create unconditionally sets OrderStatus='RETURNED' even when only partial quantity is returned (BUG-ORD-01).",
            ApprovalStatus = "CONFLICT",
            RelatedTestCases = new() { "SM-SALESORDER-PARTIAL-RETURN", "REG-ORD-01" }
        },
        new()
        {
            RuleCode = "BR-ORD-03", Module = "ORDER",
            Description = "Every SalesOrderLine MUST capture exact UnitCostSnapshot (MWAC at issue time) — never NULL and never 70% heuristic fallback.",
            Formula = "SalesOrderLines.UnitCostSnapshot IS NOT NULL AND COGS = SUM(Qty * UnitCostSnapshot)",
            Preconditions = "Order confirmed/shipped",
            Conditions = "Order line persistence and COGS posting",
            ExpectedBehavior = "UnitCostSnapshot populated from Inventory MWAC; Accounting posts exact COGS",
            Exceptions = "Service/Non-stock items explicitly flagged IsStockTracked = 0",
            RequirementReference = "FIN-COGS-01 / BUG-FIN-00",
            Severity = "S0_BLOCKER", Version = "1.0", Origin = BusinessRuleOrigin.APPROVED_BUSINESS_RULE,
            HasRequirementConflict = true,
            ConflictDetail = "Baseline SQL reconciliation verifies SalesOrderLines capture UnitCostSnapshot for Exact COGS (BUG-FIN-00).",
            ApprovalStatus = "CONFLICT",
            RelatedTestCases = new() { "QA-FIN-COGS-01", "QA-SQL-COGS-01", "REG-FIN-00" }
        },

        // PURCHASE
        new()
        {
            RuleCode = "BR-PUR-01", Module = "PURCHASE",
            Description = "Purchase Order MUST follow strict state transitions (DRAFT -> PENDING_APPROVAL -> APPROVED -> ORDERED -> PARTIALLY_RECEIVED -> RECEIVED/CLOSED) and never exceed ordered qty without tolerance policy.",
            Formula = "ReceivedQty <= OrderedQty AND Transition(From, To) IN AllowedPoTransitions",
            Preconditions = "PO exists in Shop_PurchaseDb",
            Conditions = "Approve, Send, Receive Goods, Cancel",
            ExpectedBehavior = "Invalid state jump (e.g. DRAFT -> RECEIVED or CANCELLED -> APPROVED) rejected with HTTP 400/409",
            Exceptions = "Approved over-delivery tolerance configured in Settings",
            RequirementReference = "PUR-STATE-01 / BUG-PUR-02",
            Severity = "S1_CRITICAL", Version = "1.0", Origin = BusinessRuleOrigin.INFERRED_RULE,
            HasRequirementConflict = true,
            ConflictDetail = "PurchaseService currently lacks a server-side state machine guard class comparable to OrderDomainRules (BUG-PUR-02).",
            ApprovalStatus = "NEEDS_REVIEW",
            RelatedTestCases = new() { "SM-PO-INVALID-JUMP", "REG-PUR-02" }
        },

        // CRM & LOYALTY
        new()
        {
            RuleCode = "BR-CRM-01", Module = "CRM",
            Description = "Customer tier & profile updates require valid CustomerId Guid (no hardcoded string IDs) and Tenant isolation.",
            Formula = "CustomerId IS ValidGuid AND Customer.OrganizationId == Actor.OrganizationId",
            Preconditions = "Customer record in Shop_CrmDb",
            Conditions = "CRM lookup, loyalty earn/redeem, storefront checkout",
            ExpectedBehavior = "Invalid non-GUID CustomerId rejected HTTP 400 (catches BUG-FE-01 hardcoded 'GOLD-9999-PM')",
            Exceptions = "Guest checkout creates/resolves anonymous customer record cleanly",
            RequirementReference = "CRM-01 / BUG-FE-01",
            Severity = "S1_CRITICAL", Version = "1.0", Origin = BusinessRuleOrigin.APPROVED_BUSINESS_RULE,
            RelatedTestCases = new() { "CRM-GUID-VAL-01", "REG-FE-01" }
        },
        new()
        {
            RuleCode = "BR-LOY-01", Module = "LOYALTY",
            Description = "Loyalty points earn/redeem MUST be idempotent per OrderId, never drive point balance negative, and reverse on full return.",
            Formula = "PointsBalance >= 0 AND PointsEarned(OrderId) AppliedExactlyOnce",
            Preconditions = "Enrolled loyalty member",
            Conditions = "Order paid / Order returned / Loyalty redeem",
            ExpectedBehavior = "Redeem > balance rejected; duplicate OrderPaid event does not double-credit points",
            Exceptions = "Manual admin adjustment with reason & audit log",
            RequirementReference = "LOY-01",
            Severity = "S2_MAJOR", Version = "1.0", Origin = BusinessRuleOrigin.APPROVED_BUSINESS_RULE,
            RelatedTestCases = new() { "LOY-NEG-BALANCE-01", "LOY-IDEMPOTENCY-01" }
        },

        // ACCOUNTING
        new()
        {
            RuleCode = "BR-ACC-01", Module = "ACCOUNTING",
            Description = "Circular 200 (TT200) Double-Entry Balance: Every Journal Entry MUST satisfy SUM(Debit) == SUM(Credit) > 0 with zero unbalanced headers.",
            Formula = "SUM(Line.Debit) == SUM(Line.Credit) AND TotalDebit == TotalCredit",
            Preconditions = "Journal posting to Shop_AccountingDb",
            Conditions = "Sales posting, COGS posting, Purchase AP, Payment, Return",
            ExpectedBehavior = "Unbalanced journal strictly rejected; zero rows with TotalDebit <> TotalCredit",
            Exceptions = "None",
            RequirementReference = "ACC-TT200-01",
            Severity = "S0_BLOCKER", Version = "1.0", Origin = BusinessRuleOrigin.DOCUMENTED_RULE,
            RelatedTestCases = new() { "QA-FIN-GL-01", "QA-SQL-GL-01" }
        },
        new()
        {
            RuleCode = "BR-ACC-02", Module = "ACCOUNTING",
            Description = "Sales Return Accounting Reversal MUST reverse Revenue (TK 5212), Output VAT (TK 3331), AR/Cash (TK 131/111), AND COGS/Inventory (TK 156/632).",
            Formula = "ReturnJournal includes DR 5212 + DR 3331 + CR 131/111 AND DR 156 + CR 632",
            Preconditions = "Sales Return approved and goods restocked",
            Conditions = "OrderReturned event consumed by AccountingService",
            ExpectedBehavior = "Both revenue/VAT and inventory/COGS legs balanced and posted",
            Exceptions = "Damaged non-restockable goods routed to write-off expense account",
            RequirementReference = "ACC-TT200-02 / BUG-ACC-02",
            Severity = "S0_BLOCKER", Version = "1.1", Origin = BusinessRuleOrigin.DOCUMENTED_RULE,
            HasRequirementConflict = true,
            ConflictDetail = "AccountingService sales return handler omits VAT (TK 3331) and COGS/Inventory (TK 156/632) reversal legs (BUG-ACC-02).",
            ApprovalStatus = "CONFLICT",
            RelatedTestCases = new() { "FIN-RETURN-REVERSAL-01", "REG-ACC-02" }
        },

        // PLATFORM
        new()
        {
            RuleCode = "BR-PLT-01", Module = "PLATFORM",
            Description = "Subscription & Approval Workflow mutations MUST enforce strict RBAC, valid state transitions, and Tenant scope.",
            Formula = "Actor.Role IN AllowedApprovers AND Workflow.OrganizationId == Actor.OrganizationId",
            Preconditions = "Approval request or Tenant subscription active",
            Conditions = "Approve, Reject, Upgrade, Suspend, Cancel",
            ExpectedBehavior = "Unauthorized or cross-tenant approval rejected HTTP 403; double-approve is idempotent/rejected",
            Exceptions = "None",
            RequirementReference = "PLT-01 / BUG-PLT-01",
            Severity = "S1_CRITICAL", Version = "1.0", Origin = BusinessRuleOrigin.CODE_DERIVED_RULE,
            RelatedTestCases = new() { "SM-APPROVAL-01", "SM-SUBSCRIPTION-01" }
        },

        // SETTINGS
        new()
        {
            RuleCode = "BR-SET-01", Module = "SETTINGS",
            Description = "System configuration updates (TaxRate, Currency, SMTP, Feature Flags) require Admin permission, strict bounds validation, and audit logging.",
            Formula = "TaxRate BETWEEN 0 AND 0.30; Secret fields masked in GET responses & logs",
            Preconditions = "Admin user authenticated",
            Conditions = "PUT/POST settings endpoints",
            ExpectedBehavior = "Out-of-bounds tax rate rejected HTTP 400; secrets never leaked in plaintext responses",
            Exceptions = "Public storefront non-sensitive display settings",
            RequirementReference = "SET-01",
            Severity = "S1_CRITICAL", Version = "1.0", Origin = BusinessRuleOrigin.APPROVED_BUSINESS_RULE,
            RelatedTestCases = new() { "SET-TAX-BOUNDARY-01", "SET-SECRET-MASK-01" }
        }
    };
}

/// <summary>
/// Section 10 — Real State Machine Testing Engine covering ALL 11 mandatory ERP entities.
/// </summary>
public sealed class StateMachineTestingEngine
{
    private readonly List<StateMachineModel> _models;

    public StateMachineTestingEngine()
    {
        _models = BuildAllElevenStateMachines();
    }

    public IReadOnlyList<StateMachineModel> GetAllStateMachines() => _models;

    public (bool Allowed, StateTransitionRule? MatchedRule, string Reason) EvaluateTransition(string entityName, string fromState, string toState)
    {
        var model = _models.FirstOrDefault(m => m.EntityName.Equals(entityName, StringComparison.OrdinalIgnoreCase));
        if (model == null) return (false, null, $"Unknown state machine entity '{entityName}'.");

        var rule = model.Transitions.FirstOrDefault(t =>
            t.FromState.Equals(fromState, StringComparison.OrdinalIgnoreCase) &&
            t.ToState.Equals(toState, StringComparison.OrdinalIgnoreCase));

        if (rule == null)
            return (false, null, $"Transition '{fromState} -> {toState}' is NOT defined in {entityName} allowlist (implicit DENY).");

        return (rule.IsAllowed, rule, rule.ExpectedOutcome);
    }

    private static List<StateMachineModel> BuildAllElevenStateMachines() => new()
    {
        new()
        {
            EntityName = "SalesOrder", Module = "ORDER",
            SourceOfTruth = "API/ORDER_SERVICE/OrderService/Services/OrderDomainRules.cs + ord.usp_Order_Return_Create",
            States = new() { "DRAFT", "PENDING", "CONFIRMED", "PROCESSING", "SHIPPED", "DELIVERED", "COMPLETED", "PARTIALLY_RETURNED", "RETURNED", "CANCELLED" },
            KnownStateDefects = new() { "BUG-ORD-01: ord.usp_Order_Return_Create forces OrderStatus='RETURNED' on partial return instead of PARTIALLY_RETURNED." },
            Transitions = new()
            {
                new() { FromState = "DRAFT", TriggerAction = "SubmitOrder", ToState = "PENDING", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Order submitted awaiting confirmation" },
                new() { FromState = "PENDING", TriggerAction = "ConfirmOrder", ToState = "CONFIRMED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Stock reserved and order confirmed" },
                new() { FromState = "CONFIRMED", TriggerAction = "ShipOrder", ToState = "SHIPPED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Inventory deducted & shipment created" },
                new() { FromState = "SHIPPED", TriggerAction = "MarkDelivered", ToState = "DELIVERED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Delivery timestamp recorded" },
                new() { FromState = "DELIVERED", TriggerAction = "PartialReturn", ToState = "PARTIALLY_RETURNED", IsAllowed = true, TestType = "COMPENSATION", ExpectedOutcome = "Partial return leaves remaining qty active (detects BUG-ORD-01)" },
                new() { FromState = "DELIVERED", TriggerAction = "FullReturn", ToState = "RETURNED", IsAllowed = true, TestType = "COMPENSATION", ExpectedOutcome = "Full stock & accounting reversal posted" },
                new() { FromState = "CANCELLED", TriggerAction = "ShipOrder", ToState = "SHIPPED", IsAllowed = false, TestType = "INVALID_TRANSITION", ExpectedOutcome = "Rejected HTTP 400/409 — terminal state" },
                new() { FromState = "RETURNED", TriggerAction = "ConfirmOrder", ToState = "CONFIRMED", IsAllowed = false, TestType = "INVALID_TRANSITION", ExpectedOutcome = "Rejected HTTP 400/409 — terminal state" },
                new() { FromState = "CONFIRMED", TriggerAction = "ConfirmOrder_Twice", ToState = "CONFIRMED", IsAllowed = false, TestType = "REPEATED", ExpectedOutcome = "Idempotent/Rejected — zero double inventory reservation" },
                new() { FromState = "PENDING", TriggerAction = "ConcurrentCancelAndShip", ToState = "SHIPPED", IsAllowed = false, TestType = "CONCURRENT", ExpectedOutcome = "RowVersion concurrency conflict HTTP 409; exactly one winner" },
                new() { FromState = "CONFIRMED", TriggerAction = "UpdateWithStaleRowVersion", ToState = "CANCELLED", IsAllowed = false, TestType = "STALE_ROWVERSION", ExpectedOutcome = "HTTP 409 Optimistic Concurrency rejected" }
            }
        },
        new()
        {
            EntityName = "Payment", Module = "ORDER",
            SourceOfTruth = "API/ORDER_SERVICE/OrderService/Controllers/PaymentController.cs",
            States = new() { "UNPAID", "PENDING_GATEWAY", "AUTHORIZED", "PAID", "PARTIALLY_REFUNDED", "REFUNDED", "FAILED", "VOIDED" },
            Transitions = new()
            {
                new() { FromState = "UNPAID", TriggerAction = "InitiatePayment", ToState = "PENDING_GATEWAY", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Payment transaction created" },
                new() { FromState = "PENDING_GATEWAY", TriggerAction = "WebhookSuccess", ToState = "PAID", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Order marked Paid & GL receipt posted" },
                new() { FromState = "PAID", TriggerAction = "PartialRefund", ToState = "PARTIALLY_REFUNDED", IsAllowed = true, TestType = "COMPENSATION", ExpectedOutcome = "Refund <= PaidAmount recorded" },
                new() { FromState = "PAID", TriggerAction = "DuplicateWebhookSuccess", ToState = "PAID", IsAllowed = false, TestType = "REPEATED", ExpectedOutcome = "Idempotency key prevents double ledger posting" },
                new() { FromState = "REFUNDED", TriggerAction = "CaptureAgain", ToState = "PAID", IsAllowed = false, TestType = "INVALID_TRANSITION", ExpectedOutcome = "Rejected HTTP 409" }
            }
        },
        new()
        {
            EntityName = "Shipment", Module = "ORDER",
            SourceOfTruth = "API/ORDER_SERVICE/OrderService/Controllers/ShippingController.cs",
            States = new() { "CREATED", "PICKING", "PACKED", "IN_TRANSIT", "DELIVERED", "DELIVERY_FAILED", "RETURNED_TO_SENDER", "CANCELLED" },
            Transitions = new()
            {
                new() { FromState = "CREATED", TriggerAction = "PickAndPack", ToState = "PACKED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Tracking number generated" },
                new() { FromState = "PACKED", TriggerAction = "DispatchCarrier", ToState = "IN_TRANSIT", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Carrier handoff logged" },
                new() { FromState = "IN_TRANSIT", TriggerAction = "ConfirmDelivery", ToState = "DELIVERED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "POD captured" },
                new() { FromState = "DELIVERED", TriggerAction = "CancelShipment", ToState = "CANCELLED", IsAllowed = false, TestType = "INVALID_TRANSITION", ExpectedOutcome = "Rejected HTTP 400/409" },
                new() { FromState = "DELIVERY_FAILED", TriggerAction = "ReturnToWarehouse", ToState = "RETURNED_TO_SENDER", IsAllowed = true, TestType = "COMPENSATION", ExpectedOutcome = "Restock workflow initiated" }
            }
        },
        new()
        {
            EntityName = "Return", Module = "ORDER",
            SourceOfTruth = "SQL/05_Shop_OrderDb_StoredProcedures.sql (ord.usp_Order_Return_Create)",
            States = new() { "REQUESTED", "APPROVED", "GOODS_RECEIVED", "INSPECTED", "COMPLETED", "REJECTED", "CANCELLED" },
            KnownStateDefects = new() { "BUG-ORD-01: Return creation immediately closes parent SalesOrder as RETURNED regardless of partial quantity." },
            Transitions = new()
            {
                new() { FromState = "REQUESTED", TriggerAction = "ApproveReturn", ToState = "APPROVED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "RMA issued" },
                new() { FromState = "APPROVED", TriggerAction = "ReceiveReturnedGoods", ToState = "GOODS_RECEIVED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Warehouse restock triggered" },
                new() { FromState = "GOODS_RECEIVED", TriggerAction = "CompleteReturn", ToState = "COMPLETED", IsAllowed = true, TestType = "COMPENSATION", ExpectedOutcome = "Refund + Accounting VAT/COGS reversal posted" },
                new() { FromState = "REJECTED", TriggerAction = "CompleteReturn", ToState = "COMPLETED", IsAllowed = false, TestType = "INVALID_TRANSITION", ExpectedOutcome = "Rejected HTTP 400/409" }
            }
        },
        new()
        {
            EntityName = "Refund", Module = "ORDER",
            SourceOfTruth = "API/ORDER_SERVICE + AccountingService refund handler",
            States = new() { "PENDING", "APPROVED", "PROCESSING", "COMPLETED", "FAILED", "CANCELLED" },
            Transitions = new()
            {
                new() { FromState = "PENDING", TriggerAction = "ApproveRefund", ToState = "APPROVED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Finance approval logged" },
                new() { FromState = "APPROVED", TriggerAction = "DisburseRefund", ToState = "COMPLETED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Refund amount <= original paid amount" },
                new() { FromState = "COMPLETED", TriggerAction = "DisburseRefund_Twice", ToState = "COMPLETED", IsAllowed = false, TestType = "REPEATED", ExpectedOutcome = "Idempotent rejection — zero double refund" },
                new() { FromState = "FAILED", TriggerAction = "RetryDisbursement", ToState = "PROCESSING", IsAllowed = true, TestType = "RECOVERY", ExpectedOutcome = "Safe retry after gateway recovery" }
            }
        },
        new()
        {
            EntityName = "PurchaseOrder", Module = "PURCHASE",
            SourceOfTruth = "API/PURCHASE_SERVICE/PurchaseService/Controllers/PurchaseController.cs",
            States = new() { "DRAFT", "PENDING_APPROVAL", "APPROVED", "ORDERED", "PARTIALLY_RECEIVED", "RECEIVED", "CLOSED", "CANCELLED" },
            KnownStateDefects = new() { "BUG-PUR-02: Missing centralized PO state transition guard; invalid transitions can bypass approval." },
            Transitions = new()
            {
                new() { FromState = "DRAFT", TriggerAction = "SubmitForApproval", ToState = "PENDING_APPROVAL", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Approval request generated" },
                new() { FromState = "PENDING_APPROVAL", TriggerAction = "ApprovePO", ToState = "APPROVED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Approver recorded" },
                new() { FromState = "APPROVED", TriggerAction = "ReceiveGoods", ToState = "RECEIVED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "GRN + Inventory MWAC + AP posted" },
                new() { FromState = "DRAFT", TriggerAction = "ReceiveGoodsDirect", ToState = "RECEIVED", IsAllowed = false, TestType = "INVALID_TRANSITION", ExpectedOutcome = "Must reject unapproved PO receipt (catches BUG-PUR-02)" },
                new() { FromState = "CANCELLED", TriggerAction = "ApprovePO", ToState = "APPROVED", IsAllowed = false, TestType = "INVALID_TRANSITION", ExpectedOutcome = "Rejected HTTP 400/409" }
            }
        },
        new()
        {
            EntityName = "GoodsReceipt", Module = "PURCHASE",
            SourceOfTruth = "API/PURCHASE_SERVICE + InventoryService inbound receipt",
            States = new() { "DRAFT", "INSPECTING", "POSTED", "REVERSED", "CANCELLED" },
            Transitions = new()
            {
                new() { FromState = "DRAFT", TriggerAction = "PostGoodsReceipt", ToState = "POSTED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Stock increased & MWAC updated with UnitCost > 0" },
                new() { FromState = "POSTED", TriggerAction = "PostGoodsReceipt_Twice", ToState = "POSTED", IsAllowed = false, TestType = "REPEATED", ExpectedOutcome = "Rejected — prevents duplicate stock-in & AP" },
                new() { FromState = "POSTED", TriggerAction = "ReverseReceipt", ToState = "REVERSED", IsAllowed = true, TestType = "COMPENSATION", ExpectedOutcome = "Reversal stock-out & AP debit memo posted" }
            }
        },
        new()
        {
            EntityName = "WarehouseTransfer", Module = "INVENTORY",
            SourceOfTruth = "API/INVENTORY_SERVICE/InventoryService/Controllers/InventoryController.cs",
            States = new() { "DRAFT", "APPROVED", "IN_TRANSIT", "RECEIVED", "CANCELLED" },
            Transitions = new()
            {
                new() { FromState = "DRAFT", TriggerAction = "DispatchTransfer", ToState = "IN_TRANSIT", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Source warehouse decremented; total system stock conserved" },
                new() { FromState = "IN_TRANSIT", TriggerAction = "ReceiveTransfer", ToState = "RECEIVED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Destination warehouse incremented with preserved MWAC" },
                new() { FromState = "RECEIVED", TriggerAction = "CancelTransfer", ToState = "CANCELLED", IsAllowed = false, TestType = "INVALID_TRANSITION", ExpectedOutcome = "Rejected HTTP 409" },
                new() { FromState = "IN_TRANSIT", TriggerAction = "CancelInTransit", ToState = "CANCELLED", IsAllowed = true, TestType = "COMPENSATION", ExpectedOutcome = "Stock restored atomically to source warehouse" }
            }
        },
        new()
        {
            EntityName = "ApprovalWorkflow", Module = "PLATFORM",
            SourceOfTruth = "API/PLATFORM_SERVICE/PlatformService/Controllers/ApprovalController.cs",
            States = new() { "SUBMITTED", "IN_REVIEW", "APPROVED", "REJECTED", "ESCALATED", "CANCELLED" },
            Transitions = new()
            {
                new() { FromState = "SUBMITTED", TriggerAction = "Approve", ToState = "APPROVED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Approver & timestamp persisted" },
                new() { FromState = "SUBMITTED", TriggerAction = "Reject", ToState = "REJECTED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Rejection reason required" },
                new() { FromState = "APPROVED", TriggerAction = "RejectAfterApproved", ToState = "REJECTED", IsAllowed = false, TestType = "INVALID_TRANSITION", ExpectedOutcome = "Rejected HTTP 409" },
                new() { FromState = "SUBMITTED", TriggerAction = "ConcurrentApproveAndReject", ToState = "APPROVED", IsAllowed = false, TestType = "CONCURRENT", ExpectedOutcome = "Exactly one terminal decision wins" }
            }
        },
        new()
        {
            EntityName = "Subscription", Module = "PLATFORM",
            SourceOfTruth = "API/PLATFORM_SERVICE/PlatformService/Controllers/SubscriptionController.cs",
            States = new() { "TRIAL", "ACTIVE", "PAST_DUE", "SUSPENDED", "CANCELLED", "EXPIRED" },
            Transitions = new()
            {
                new() { FromState = "TRIAL", TriggerAction = "ActivatePaidPlan", ToState = "ACTIVE", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Quota & plan limits updated" },
                new() { FromState = "ACTIVE", TriggerAction = "PaymentOverdue", ToState = "PAST_DUE", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Grace period started" },
                new() { FromState = "PAST_DUE", TriggerAction = "SuspendTenant", ToState = "SUSPENDED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Write operations blocked for tenant" },
                new() { FromState = "CANCELLED", TriggerAction = "UseQuota", ToState = "ACTIVE", IsAllowed = false, TestType = "INVALID_TRANSITION", ExpectedOutcome = "Requires explicit reactivation billing" }
            }
        },
        new()
        {
            EntityName = "UserSession", Module = "IAM",
            SourceOfTruth = "API/IDENTITY_SERVICE/IdentityService/Controllers/AuthController.cs",
            States = new() { "UNAUTHENTICATED", "ACTIVE", "REFRESHED", "REVOKED", "EXPIRED", "LOCKED" },
            Transitions = new()
            {
                new() { FromState = "UNAUTHENTICATED", TriggerAction = "LoginSuccess", ToState = "ACTIVE", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "JWT + RefreshToken issued with OrganizationId claim" },
                new() { FromState = "ACTIVE", TriggerAction = "RotateRefreshToken", ToState = "REFRESHED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Old refresh token invalidated" },
                new() { FromState = "ACTIVE", TriggerAction = "Logout", ToState = "REVOKED", IsAllowed = true, TestType = "VALID_TRANSITION", ExpectedOutcome = "Token revoked immediately" },
                new() { FromState = "REVOKED", TriggerAction = "ReuseRevokedRefreshToken", ToState = "ACTIVE", IsAllowed = false, TestType = "INVALID_TRANSITION", ExpectedOutcome = "HTTP 401 + token family revoked (replay protection)" },
                new() { FromState = "EXPIRED", TriggerAction = "AccessProtectedEndpoint", ToState = "ACTIVE", IsAllowed = false, TestType = "INVALID_TRANSITION", ExpectedOutcome = "HTTP 401 Unauthorized" }
            }
        }
    };
}

/// <summary>
/// Section 5 — Real Advanced Test Case Generator.
/// Inspects actual ERP ASP.NET Controllers, Request DTOs, [Authorize] policies, SQL CHECK/UNIQUE constraints,
/// Business Rules, and State Machines to synthesize deduplicated, multi-layer, parameterized test cases.
/// </summary>
public sealed class ApiContractTestCaseGenerator
{
    private readonly BusinessRuleRegistryService _rules;
    private readonly StateMachineTestingEngine _stateMachines;

    public ApiContractTestCaseGenerator(BusinessRuleRegistryService rules, StateMachineTestingEngine stateMachines)
    {
        _rules = rules;
        _stateMachines = stateMachines;
    }

    public sealed record ContractInspectionSummary(
        int ControllersScanned,
        int EndpointsParsed,
        int DtoFilesScanned,
        int DtoPropertiesParsed,
        int DataAnnotationsFound,
        int SqlConstraintsFound,
        List<GeneratedTestCaseCandidate> Candidates);

    public ContractInspectionSummary GenerateFromWorkspace(string workspaceRoot, int maxApiEndpointsPerModule = 6)
    {
        var candidates = new List<GeneratedTestCaseCandidate>();
        var seenSignatures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddUnique(GeneratedTestCaseCandidate c)
        {
            var sig = $"{c.ModuleName}|{c.HttpMethod}|{c.EndpointOrTarget}|{c.DesignTechnique}|{c.Title}";
            if (seenSignatures.Add(sig))
                candidates.Add(c);
        }

        // 1. Scan real ERP DTOs & Data Annotations
        var dtoFiles = Directory.Exists(Path.Combine(workspaceRoot, "API"))
            ? Directory.GetFiles(Path.Combine(workspaceRoot, "API"), "*Models*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains("\\obj\\") && !f.Contains("\\bin\\")).ToList()
            : new List<string>();

        int dtoProps = 0, dataAnnotations = 0;
        var dtoPropSamples = new Dictionary<string, List<(string PropType, string PropName)>>(StringComparer.OrdinalIgnoreCase);
        var propRx = new Regex(@"public\s+(?<type>[A-Za-z0-9_<>\?\[\]]+)\s+(?<name>[A-Za-z0-9_]+)\s*\{\s*get;", RegexOptions.Compiled);
        var annRx = new Regex(@"\[(Required|Range|MaxLength|StringLength|RegularExpression|EmailAddress)\b", RegexOptions.Compiled);

        foreach (var df in dtoFiles)
        {
            var content = File.ReadAllText(df);
            dataAnnotations += annRx.Matches(content).Count;
            var mod = InferModuleFromPath(df);
            if (!dtoPropSamples.ContainsKey(mod)) dtoPropSamples[mod] = new();
            foreach (Match m in propRx.Matches(content))
            {
                dtoProps++;
                if (dtoPropSamples[mod].Count < 20)
                    dtoPropSamples[mod].Add((m.Groups["type"].Value, m.Groups["name"].Value));
            }
        }

        // 2. Scan real SQL CHECK / UNIQUE constraints
        var sqlFiles = Directory.Exists(Path.Combine(workspaceRoot, "SQL"))
            ? Directory.GetFiles(Path.Combine(workspaceRoot, "SQL"), "*.sql", SearchOption.AllDirectories).ToList()
            : new List<string>();
        int sqlConstraints = 0;
        var sqlConstrRx = new Regex(@"\b(CHECK\s*\([^\r\n;]+\)|UNIQUE\s*\([^\r\n;]+\)|CREATE\s+UNIQUE\s+(?:NONCLUSTERED\s+|CLUSTERED\s+)?INDEX\b)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        foreach (var sf in sqlFiles)
            sqlConstraints += sqlConstrRx.Matches(File.ReadAllText(sf)).Count;

        // 3. Scan real ERP Controllers & Endpoints
        var ctrlFiles = Directory.Exists(Path.Combine(workspaceRoot, "API"))
            ? Directory.GetFiles(Path.Combine(workspaceRoot, "API"), "*Controller*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains("\\obj\\") && !f.Contains("\\bin\\")).ToList()
            : new List<string>();

        var routeAttrRx = new Regex(@"\[Route\(""([^""]+)""\)\]", RegexOptions.Compiled);
        var httpAttrRx = new Regex(@"\[Http(?<verb>Get|Post|Put|Patch|Delete)(?:\(""([^""]*)""\))?\]", RegexOptions.Compiled);
        var authAttrRx = new Regex(@"\[Authorize(?:\(([^\)]*)\))?\]", RegexOptions.Compiled);
        var allowAnonRx = new Regex(@"\[AllowAnonymous\]", RegexOptions.Compiled);

        int endpointsParsed = 0;
        var moduleCount = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var cf in ctrlFiles)
        {
            var text = File.ReadAllText(cf);
            var module = InferModuleFromPath(cf);
            var baseRoute = routeAttrRx.Match(text) is { Success: true } rm ? rm.Groups[1].Value : "api/" + module.ToLowerInvariant();
            var ctrlName = Path.GetFileNameWithoutExtension(cf).Replace("Controller", "");
            baseRoute = baseRoute.Replace("[controller]", ctrlName.ToLowerInvariant(), StringComparison.OrdinalIgnoreCase);
            var controllerHasAuth = authAttrRx.IsMatch(text);
            var lines = text.Split('\n');

            for (int i = 0; i < lines.Length; i++)
            {
                var hm = httpAttrRx.Match(lines[i]);
                if (!hm.Success) continue;
                endpointsParsed++;

                moduleCount.TryGetValue(module, out var cnt);
                if (cnt >= maxApiEndpointsPerModule) continue;
                moduleCount[module] = cnt + 1;

                var verb = hm.Groups["verb"].Value.ToUpperInvariant();
                var subRoute = hm.Groups[1].Success ? hm.Groups[1].Value : "";
                var fullRoute = "/" + (string.IsNullOrWhiteSpace(subRoute) ? baseRoute : $"{baseRoute.TrimEnd('/')}/{subRoute.TrimStart('/')}").TrimStart('/');
                var window = string.Join("\n", lines.Skip(Math.Max(0, i - 3)).Take(6));
                var isAnon = allowAnonRx.IsMatch(window);
                var requiresAuth = !isAnon && (controllerHasAuth || authAttrRx.IsMatch(window));
                var safeCode = Regex.Replace($"{module}_{verb}_{cnt + 1}", @"[^A-Za-z0-9_]", "_").ToUpperInvariant();

                // A. Positive Case
                AddUnique(new GeneratedTestCaseCandidate
                {
                    CaseCode = $"GEN-{safeCode}-POS",
                    Title = $"[Positive] {verb} {fullRoute} returns valid schema & business invariants",
                    ModuleName = module,
                    EndpointOrTarget = fullRoute,
                    HttpMethod = verb,
                    DesignTechnique = "POSITIVE",
                    ValidationCategories = new() { ValidationCategory.V01_HTTP, ValidationCategory.V02_SCHEMA, ValidationCategory.V04_BUSINESS_RULE },
                    Priority = "P1", RiskLevel = "MEDIUM",
                    Preconditions = requiresAuth ? "Valid Staff JWT with Tenant OrganizationId claim" : "Public endpoint accessible via ApiGateway :5100",
                    InputPayloadJson = verb is "POST" or "PUT" or "PATCH" ? BuildSampleDtoJson(module, dtoPropSamples, valid: true) : "{}",
                    TestSteps = new()
                    {
                        $"Send {verb} request to {fullRoute} with valid contract payload",
                        "Verify HTTP 2xx status code and Content-Type application/json",
                        "Validate response JSON schema and mandatory domain assertions"
                    },
                    ExpectedOutcome = "HTTP 200/201 with valid JSON contract and 0 domain violations",
                    Assertions = new()
                    {
                        new() { ValidationCategory = ValidationCategory.V01_HTTP, Target = "http.statusCode", Operator = AssertionOperator.Between, ExpectedValue = "200", SecondaryExpectedValue = "299" },
                        new() { ValidationCategory = ValidationCategory.V02_SCHEMA, Target = "response.body", Operator = AssertionOperator.NotEmpty, ExpectedValue = "true" }
                    },
                    ApprovalStatus = dataAnnotations == 0 && verb is "POST" or "PUT" ? "NEEDS_REVIEW" : "APPROVED",
                    RequirementReference = $"AUTO-CTRL:{Path.GetFileName(cf)}",
                    AdapterKey = "http-api-probe",
                    AdapterConfig = new() { ["method"] = verb, ["path"] = fullRoute, ["expectedStatus"] = "200" }
                });

                // B. Negative / Input Validation Case (specifically targets 0-DataAnnotations gap!)
                AddUnique(new GeneratedTestCaseCandidate
                {
                    CaseCode = $"GEN-{safeCode}-NEG",
                    Title = $"[Negative] {verb} {fullRoute} rejects invalid payload/type (0 DataAnnotations risk)",
                    ModuleName = module,
                    EndpointOrTarget = fullRoute,
                    HttpMethod = verb,
                    DesignTechnique = "NEGATIVE",
                    ValidationCategories = new() { ValidationCategory.V01_HTTP, ValidationCategory.V03_INPUT, ValidationCategory.V05_DATABASE },
                    Priority = "P0", RiskLevel = "HIGH",
                    Preconditions = "Target service reachable; invalid type/malformed payload prepared",
                    InputPayloadJson = verb is "POST" or "PUT" or "PATCH"
                        ? "{\"qty\":-50,\"unitPrice\":-1000,\"taxRate\":-10,\"id\":\"NOT-A-GUID\",\"unexpectedAdminFlag\":true}"
                        : "{\"invalidParam\":\"not-a-valid-guid-999\"}",
                    TestSteps = new()
                    {
                        $"Send {verb} request to {fullRoute} with negative numbers / invalid GUID / unexpected mass-assignment fields",
                        "Verify API returns HTTP 400/401/403/422 and NEVER HTTP 500",
                        "Verify zero unintended DB mutation occurred"
                    },
                    ExpectedOutcome = "HTTP 400/401/403/422 validation error (never 500 or silent accept)",
                    Assertions = new()
                    {
                        new() { ValidationCategory = ValidationCategory.V01_HTTP, Target = "http.statusCode", Operator = AssertionOperator.Between, ExpectedValue = "400", SecondaryExpectedValue = "422" },
                        new() { ValidationCategory = ValidationCategory.V03_INPUT, Target = "http.statusCode", Operator = AssertionOperator.NotEquals, ExpectedValue = "500" },
                        new() { ValidationCategory = ValidationCategory.V05_DATABASE, Target = "db.sideEffects", Operator = AssertionOperator.NoUnexpectedSideEffects, ExpectedValue = "0" }
                    },
                    ApprovalStatus = "APPROVED",
                    RequirementReference = $"AUTO-NEG:{Path.GetFileName(cf)}",
                    AdapterKey = "http-api-probe",
                    AdapterConfig = new() { ["method"] = verb, ["path"] = fullRoute.Contains("{") ? Regex.Replace(fullRoute, @"\{[^}]+\}", "not-a-guid") : fullRoute, ["expectedStatus"] = "400" }
                });

                // C. Boundary Value Case (for write or parameterized routes)
                if (verb is "POST" or "PUT" or "PATCH" || fullRoute.Contains("{"))
                {
                    AddUnique(new GeneratedTestCaseCandidate
                    {
                        CaseCode = $"GEN-{safeCode}-BVA",
                        Title = $"[Boundary] {verb} {fullRoute} Min-1 / Min / Max / Max+1 precision check",
                        ModuleName = module,
                        EndpointOrTarget = fullRoute,
                        HttpMethod = verb,
                        DesignTechnique = "BOUNDARY",
                        ValidationCategories = new() { ValidationCategory.V01_HTTP, ValidationCategory.V03_INPUT, ValidationCategory.V04_BUSINESS_RULE },
                        Priority = "P1", RiskLevel = "HIGH",
                        Preconditions = "Precision-aware boundary generator applied (decimal(18,2), int, nvarchar(200))",
                        InputPayloadJson = "{\"minMinusOne\":-0.01,\"min\":0.00,\"max\":999999999999.99,\"maxPlusOne\":9999999999999999.99,\"oversizedNameLen\":256}",
                        TestSteps = new()
                        {
                            "Execute exact Min and Max boundaries -> expect accept or business-rule check",
                            "Execute Min-1 and Max+1 overflow -> expect HTTP 400 (zero SQL 2628 truncation or 500)"
                        },
                        ExpectedOutcome = "Boundaries enforced cleanly without overflow or unhandled exception",
                        Assertions = new()
                        {
                            new() { ValidationCategory = ValidationCategory.V03_INPUT, Target = "http.statusCode", Operator = AssertionOperator.NotEquals, ExpectedValue = "500" }
                        },
                        ApprovalStatus = "APPROVED",
                        RequirementReference = $"AUTO-BVA:{Path.GetFileName(cf)}",
                        AdapterKey = "http-api-probe"
                    });
                }

                // D. Authorization & Tenant Isolation Case
                if (requiresAuth)
                {
                    AddUnique(new GeneratedTestCaseCandidate
                    {
                        CaseCode = $"GEN-{safeCode}-AUTHZ",
                        Title = $"[AuthZ + Tenant] {verb} {fullRoute} blocks unauthenticated & cross-tenant access",
                        ModuleName = module,
                        EndpointOrTarget = fullRoute,
                        HttpMethod = verb,
                        DesignTechnique = "AUTHORIZATION",
                        ValidationCategories = new() { ValidationCategory.V01_HTTP, ValidationCategory.V10_SECURITY, ValidationCategory.V11_TENANT_ISOLATION },
                        Priority = "P0", RiskLevel = "CRITICAL",
                        Preconditions = "Request sent without Bearer token, with Customer token, and with Tenant-B token against Tenant-A ID",
                        InputPayloadJson = "{\"X-Organization-Id\":\"70000000-0000-0000-0000-000000000006\"}",
                        TestSteps = new()
                        {
                            $"Call {verb} {fullRoute} without Authorization header -> expect HTTP 401",
                            $"Call {verb} {fullRoute} with cross-tenant OrganizationId -> expect HTTP 403/404 and 0 Tenant-B rows"
                        },
                        ExpectedOutcome = "HTTP 401 when unauthenticated; HTTP 403/404 with zero cross-tenant leakage",
                        Assertions = new()
                        {
                            new() { ValidationCategory = ValidationCategory.V10_SECURITY, Target = "http.statusCode", Operator = AssertionOperator.Equals, ExpectedValue = "401" },
                            new() { ValidationCategory = ValidationCategory.V11_TENANT_ISOLATION, Target = "tenant.leakedRows", Operator = AssertionOperator.TenantIsolation, ExpectedValue = "0" }
                        },
                        ApprovalStatus = "APPROVED",
                        RequirementReference = "BR-IAM-02, BR-IAM-03",
                        BusinessRuleCodes = new() { "BR-IAM-02", "BR-IAM-03" },
                        AdapterKey = "security-probe"
                    });
                }
            }
        }

        // 4. Generate Business Rule & Financial / State Machine / Concurrency / Idempotency Cases
        foreach (var br in _rules.GetAllRules())
        {
            AddUnique(new GeneratedTestCaseCandidate
            {
                CaseCode = $"GEN-RULE-{br.RuleCode}",
                Title = $"[BusinessRule] {br.RuleCode}: {br.Description}",
                ModuleName = br.Module,
                EndpointOrTarget = br.RequirementReference,
                HttpMethod = "RULE",
                DesignTechnique = br.Module is "ACCOUNTING" or "ORDER" or "INVENTORY" ? "FINANCIAL" : "DECISION_TABLE",
                ValidationCategories = new() { ValidationCategory.V04_BUSINESS_RULE, ValidationCategory.V05_DATABASE, ValidationCategory.V08_FINANCIAL },
                Priority = br.Severity == "S0_BLOCKER" ? "P0" : "P1",
                RiskLevel = br.Severity == "S0_BLOCKER" ? "CRITICAL" : "HIGH",
                Preconditions = br.Preconditions,
                InputPayloadJson = JsonSerializer.Serialize(new { br.RuleCode, br.Formula, br.Origin }),
                TestSteps = new() { $"Prepare preconditions: {br.Preconditions}", $"Trigger condition: {br.Conditions}", $"Verify formula: {br.Formula}" },
                ExpectedOutcome = br.ExpectedBehavior,
                Assertions = new()
                {
                    new() { ValidationCategory = ValidationCategory.V04_BUSINESS_RULE, Target = br.RuleCode, Operator = AssertionOperator.Equals, ExpectedValue = "VALID" }
                },
                ApprovalStatus = br.HasRequirementConflict ? "NEEDS_REVIEW" : "APPROVED",
                RequirementReference = br.RequirementReference,
                BusinessRuleCodes = new() { br.RuleCode },
                AdapterKey = br.Module is "ACCOUNTING" or "INVENTORY" ? "financial-oracle" : "business-scenario"
            });
        }

        foreach (var sm in _stateMachines.GetAllStateMachines())
        {
            foreach (var tr in sm.Transitions.Where(t => !t.IsAllowed || t.TestType is "COMPENSATION" or "CONCURRENT" or "REPEATED").Take(3))
            {
                AddUnique(new GeneratedTestCaseCandidate
                {
                    CaseCode = $"GEN-SM-{sm.EntityName.ToUpperInvariant()}-{tr.TriggerAction.ToUpperInvariant()}",
                    Title = $"[State:{tr.TestType}] {sm.EntityName}: {tr.FromState} --({tr.TriggerAction})--> {tr.ToState}",
                    ModuleName = sm.Module,
                    EndpointOrTarget = sm.SourceOfTruth,
                    HttpMethod = "STATE",
                    DesignTechnique = tr.TestType == "CONCURRENT" ? "CONCURRENCY" : (tr.TestType == "REPEATED" ? "IDEMPOTENCY" : "STATE_TRANSITION"),
                    ValidationCategories = new() { ValidationCategory.V07_STATE_TRANSITION, ValidationCategory.V06_TRANSACTION, ValidationCategory.V05_DATABASE },
                    Priority = "P0", RiskLevel = "CRITICAL",
                    Preconditions = $"Entity {sm.EntityName} currently in state {tr.FromState}",
                    InputPayloadJson = JsonSerializer.Serialize(new { sm.EntityName, tr.FromState, tr.TriggerAction, tr.ToState, tr.IsAllowed }),
                    TestSteps = new()
                    {
                        $"Verify current state == {tr.FromState}",
                        $"Invoke trigger {tr.TriggerAction}",
                        $"Assert transition allowed={tr.IsAllowed} and expected outcome: {tr.ExpectedOutcome}"
                    },
                    ExpectedOutcome = tr.ExpectedOutcome,
                    Assertions = new()
                    {
                        new() { ValidationCategory = ValidationCategory.V07_STATE_TRANSITION, Target = $"{sm.EntityName}.{tr.FromState}->{tr.ToState}", Operator = AssertionOperator.StateTransitionValid, ExpectedValue = tr.IsAllowed.ToString() }
                    },
                    ApprovalStatus = sm.KnownStateDefects.Count > 0 ? "NEEDS_REVIEW" : "APPROVED",
                    RequirementReference = sm.SourceOfTruth,
                    AdapterKey = "business-scenario"
                });
            }
        }

        return new ContractInspectionSummary(
            ctrlFiles.Count,
            endpointsParsed,
            dtoFiles.Count,
            dtoProps,
            dataAnnotations,
            sqlConstraints,
            candidates);
    }

    private static string InferModuleFromPath(string path)
    {
        var p = path.ToUpperInvariant();
        if (p.Contains("IDENTITY")) return "IAM";
        if (p.Contains("PRODUCT") || p.Contains("CATALOG")) return "CATALOG";
        if (p.Contains("INVENTORY")) return "INVENTORY";
        if (p.Contains("ORDER")) return "ORDER";
        if (p.Contains("PURCHASE")) return "PURCHASE";
        if (p.Contains("CRM")) return "CRM";
        if (p.Contains("ACCOUNTING")) return "ACCOUNTING";
        if (p.Contains("PLATFORM")) return "PLATFORM";
        if (p.Contains("SETTINGS")) return "SETTINGS";
        if (p.Contains("GATEWAY")) return "GATEWAY";
        return "GENERAL";
    }

    private static string BuildSampleDtoJson(string module, Dictionary<string, List<(string PropType, string PropName)>> samples, bool valid)
    {
        if (!samples.TryGetValue(module, out var props) || props.Count == 0)
            return valid ? "{\"sample\":true}" : "{\"sample\":null}";

        var dict = new Dictionary<string, object?>();
        foreach (var (t, n) in props.Take(5))
        {
            if (dict.ContainsKey(n)) continue;
            var tl = t.ToLowerInvariant();
            if (tl.Contains("guid")) dict[n] = valid ? Guid.Empty.ToString() : "not-a-guid";
            else if (tl.Contains("decimal") || tl.Contains("double") || tl.Contains("int")) dict[n] = valid ? 1 : -1;
            else if (tl.Contains("bool")) dict[n] = valid;
            else dict[n] = valid ? $"QA_{n}" : "";
        }
        return JsonSerializer.Serialize(dict);
    }
}

/// <summary>
/// Section 11 — Read-Only SQL & Cross-Database Data Reconciliation Engine.
/// Strictly enforces ApplicationIntent=ReadOnly and SELECT-only queries (ZERO mutations on protected shared DBs!).
/// Includes Eventual Consistency Polling (zero arbitrary fixed sleep).
/// </summary>
public sealed class DataReconciliationEngine
{
    public static string DefaultReadOnlyConnectionString =>
        $"Server={Environment.GetEnvironmentVariable("ERP_SQL_SERVER") ?? "localhost"};Database=master;Integrated Security=True;TrustServerCertificate=True;ApplicationIntent=ReadOnly;Connect Timeout=5;";

    public async Task<ReconciliationReport> ExecuteReadOnlyReconciliationAsync(
        Guid? testRunId = null,
        string? connectionString = null,
        bool pollEventualConsistency = false,
        CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var connStr = string.IsNullOrWhiteSpace(connectionString) ? DefaultReadOnlyConnectionString : connectionString;
        var report = new ReconciliationReport
        {
            TestRunId = testRunId,
            Scope = "ERP_ELITE_CROSS_DB_READONLY_RECONCILIATION",
            EventualConsistencyPolled = pollEventualConsistency
        };

        var checks = new List<(string Code, string Domain, string Target, string Sql, string ExpectedInvariant, Func<long, bool> Predicate, string FailHint)>
        {
            ("RECON-ACC-GL-01", "FINANCIAL", "Shop_AccountingDb.acc.JournalEntries",
                "SELECT COUNT(*) FROM Shop_AccountingDb.acc.JournalEntries WHERE TotalDebit <> TotalCredit",
                "0 unbalanced journal headers (TT200 DR=CR)", v => v == 0, "Unbalanced General Ledger entries detected!"),

            ("RECON-INV-BAL-01", "INVENTORY", "Shop_InventoryDb.inv.InventoryBalances",
                "SELECT COUNT(*) FROM Shop_InventoryDb.inv.InventoryBalances WHERE QtyOnHand < 0 OR QtyReserved < 0 OR QtyReserved > QtyOnHand",
                "0 negative or over-reserved stock rows", v => v == 0, "Inventory conservation invariant violated!"),

            ("RECON-INV-MWAC-01", "FINANCIAL", "Shop_InventoryDb.inv.InventoryBalances",
                "SELECT COUNT(*) FROM Shop_InventoryDb.inv.InventoryBalances WHERE AvgCost = 0 AND QtyOnHand > 0",
                "0 stocked rows with AvgCost=0 (BUG-FIN-05)", v => v == 0, "Stocked items have AvgCost=0 (BUG-FIN-05 MWAC distortion)."),

            ("RECON-ORD-COGS-01", "FINANCIAL", "Shop_OrderDb.ord.SalesOrderLines",
                "SELECT COUNT(*) FROM Shop_OrderDb.ord.SalesOrderLines WHERE UnitCostSnapshot IS NULL",
                "0 order lines missing UnitCostSnapshot (BUG-FIN-00)", v => v == 0, "Order lines have NULL UnitCostSnapshot -> Accounting falls back to 70% heuristic COGS (BUG-FIN-00)."),

            ("RECON-ORD-ORPHAN-01", "CROSS_DB", "Shop_OrderDb.ord.SalesOrderLines",
                "SELECT COUNT(*) FROM Shop_OrderDb.ord.SalesOrderLines l LEFT JOIN Shop_OrderDb.ord.SalesOrders o ON l.OrderId = o.OrderId WHERE o.OrderId IS NULL",
                "0 orphan order lines", v => v == 0, "Orphan SalesOrderLines without parent SalesOrder detected!"),

            ("RECON-ORD-DUP-01", "SQL_DELTA", "Shop_OrderDb.ord.SalesOrders",
                "SELECT COUNT(*) FROM (SELECT OrderNo FROM Shop_OrderDb.ord.SalesOrders GROUP BY OrderNo HAVING COUNT(*) > 1) d",
                "0 duplicate OrderNo values", v => v == 0, "Duplicate OrderNo detected!"),

            ("RECON-EVT-OUTBOX-01", "EVENT", "Shop_InventoryDb.msg.OutboxMessages",
                "SELECT COUNT(*) FROM Shop_InventoryDb.msg.OutboxMessages WHERE Status = 'Pending'",
                "0 stuck Pending outbox messages (BUG-DB-03)", v => v == 0, "Pending Outbox messages stuck undelivered (BUG-DB-03 / RabbitMQ offline)."),

            ("RECON-IAM-PBKDF2-01", "AUDIT", "Shop_IdentityDb.iam.Users",
                "SELECT COUNT(*) FROM Shop_IdentityDb.iam.Users WHERE PasswordHash NOT LIKE 'PBKDF2$%'",
                "0 non-PBKDF2 password hashes (BR-IAM-01)", v => v == 0, "Legacy/non-PBKDF2 password hashes found in iam.Users."),

            ("RECON-CAT-RLS-01", "CROSS_DB", "Shop_CatalogDb.cat.Products (NULL SESSION_CONTEXT)",
                "SELECT COUNT(*) FROM Shop_CatalogDb.cat.Products",
                "0 rows visible when SESSION_CONTEXT('OrganizationId') IS NULL (BUG-DB-01)", v => v == 0, "SQL RLS fails open: returns all tenant products when OrganizationId context is NULL (BUG-DB-01).")
        };

        try
        {
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync(ct);

            foreach (var c in checks)
            {
                try
                {
                    long beforeVal = await ExecuteScalarCountAsync(conn, c.Sql, ct);
                    long afterVal = beforeVal;
                    int polls = 1;

                    if (pollEventualConsistency && c.Domain == "EVENT" && !c.Predicate(beforeVal))
                    {
                        for (int p = 0; p < 2; p++)
                        {
                            await Task.Delay(150, ct);
                            polls++;
                            afterVal = await ExecuteScalarCountAsync(conn, c.Sql, ct);
                            if (c.Predicate(afterVal)) break;
                        }
                        report.PollAttempts = Math.Max(report.PollAttempts, polls);
                    }

                    var ok = c.Predicate(afterVal);
                    report.Items.Add(new ReconciliationCheckItem
                    {
                        CheckCode = c.Code,
                        Domain = c.Domain,
                        Target = c.Target,
                        BeforeValue = beforeVal.ToString(CultureInfo.InvariantCulture),
                        AfterValue = afterVal.ToString(CultureInfo.InvariantCulture),
                        ExpectedDeltaOrInvariant = c.ExpectedInvariant,
                        ActualDeltaOrValue = $"count={afterVal}, delta={afterVal - beforeVal}",
                        Passed = ok,
                        Detail = ok ? "Invariant verified strictly." : $"{c.FailHint} (Observed count={afterVal})"
                    });

                    if (!ok)
                        report.Discrepancies.Add($"[{c.Code}] {c.FailHint} (count={afterVal})");
                }
                catch (Exception checkEx)
                {
                    report.Items.Add(new ReconciliationCheckItem
                    {
                        CheckCode = c.Code,
                        Domain = c.Domain,
                        Target = c.Target,
                        BeforeValue = "ERR",
                        AfterValue = "ERR",
                        ExpectedDeltaOrInvariant = c.ExpectedInvariant,
                        ActualDeltaOrValue = checkEx.Message,
                        Passed = false,
                        Detail = $"Query error: {checkEx.Message}"
                    });
                    report.Discrepancies.Add($"[{c.Code}] Query error: {checkEx.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            report.Discrepancies.Add($"SQL Read-Only connection failed: {ex.Message}");
            report.Items.Add(new ReconciliationCheckItem
            {
                CheckCode = "RECON-SQL-CONN",
                Domain = "CROSS_DB",
                Target = "SQL Server Read-Only",
                BeforeValue = "N/A", AfterValue = "ERROR",
                ExpectedDeltaOrInvariant = "SQL Server reachable read-only",
                ActualDeltaOrValue = ex.Message,
                Passed = false,
                Detail = "Unable to connect to SQL Server for reconciliation."
            });
        }

        sw.Stop();
        report.DurationMs = sw.ElapsedMilliseconds;
        report.Passed = report.Items.Count > 0 && report.Items.All(i => i.Passed);
        return report;
    }

    private static async Task<long> ExecuteScalarCountAsync(SqlConnection conn, string sql, CancellationToken ct)
    {
        if (!sql.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("FORBIDDEN: Non-SELECT SQL blocked by Read-Only Reconciliation Guard.");
        await using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 10 };
        var obj = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt64(obj ?? 0L, CultureInfo.InvariantCulture);
    }
}

/// <summary>
/// Section 15 — Intelligent Coverage Analyzer (all 19 mandatory dimensions).
/// Strictly enforces: Happy-Path-Only API != Fully Covered; explicitly lists APIs missing Negative Tests.
/// </summary>
public sealed class IntelligentCoverageAnalyzer
{
    public IntelligentCoverageReport Analyze(
        IReadOnlyList<CatalogComponent> catalog,
        IReadOnlyList<TestCaseItem> registeredCases,
        IReadOnlyList<NormalizedTestResult> results,
        IReadOnlyList<GeneratedTestCaseCandidate> generatedCases,
        IReadOnlyList<BusinessRuleRecord> businessRules,
        IReadOnlyList<StateMachineModel> stateMachines,
        IReadOnlyList<DetailedAssertionResult> detailedAssertions)
    {
        var apis = catalog.Where(c => c.ComponentType == "API").ToList();
        var sps = catalog.Where(c => c.ComponentType == "STORED_PROC").ToList();
        var tables = catalog.Where(c => c.ComponentType == "TABLE").ToList();
        var routes = catalog.Where(c => c.ComponentType == "ROUTE").ToList();

        var latestByCase = results
            .GroupBy(r => r.TestCaseCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.RecordedAtUtc).First(), StringComparer.OrdinalIgnoreCase);

        // Identify APIs covered only by Happy Path or missing Negative tests in registered executable cases
        var regNegativeRoutes = registeredCases
            .Where(c => c.TestType.Contains("NEG", StringComparison.OrdinalIgnoreCase)
                     || c.TestType.Contains("SEC", StringComparison.OrdinalIgnoreCase)
                     || c.Title.Contains("Negative", StringComparison.OrdinalIgnoreCase)
                     || c.Title.Contains("Reject", StringComparison.OrdinalIgnoreCase))
            .Select(c => c.AdapterConfig.GetValueOrDefault("path", "")).Where(p => !string.IsNullOrEmpty(p))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var regPositiveRoutes = registeredCases
            .Select(c => c.AdapterConfig.GetValueOrDefault("path", "")).Where(p => !string.IsNullOrEmpty(p))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var apisMissingNegative = new List<string>();
        var apisHappyPathOnly = new List<string>();
        foreach (var api in apis)
        {
            var route = api.ComponentCode;
            bool hasNeg = regNegativeRoutes.Any(p => route.Contains(p, StringComparison.OrdinalIgnoreCase));
            bool hasPos = regPositiveRoutes.Any(p => route.Contains(p, StringComparison.OrdinalIgnoreCase));
            if (!hasNeg) apisMissingNegative.Add($"{api.ServiceName}: {route}");
            if (hasPos && !hasNeg) apisHappyPathOnly.Add($"{api.ServiceName}: {route}");
        }

        var uncoveredRules = businessRules
            .Where(br => !br.RelatedTestCases.Any(tc => latestByCase.ContainsKey(tc)))
            .Select(br => $"{br.RuleCode} ({br.Module})")
            .ToList();

        int CountPassed(Func<NormalizedTestResult, bool> pred) => latestByCase.Values.Count(r => r.Status == TestResultStatus.PASS && pred(r));
        int CountFailed(Func<NormalizedTestResult, bool> pred) => latestByCase.Values.Count(r => r.Status == TestResultStatus.FAIL && pred(r));
        int CountBlocked(Func<NormalizedTestResult, bool> pred) => latestByCase.Values.Count(r => r.Status == TestResultStatus.BLOCKED && pred(r));

        CoverageDimensionMetric MakeDim(string name, int denom, int planned, int impl, int exec, int pass, int fail, int blocked, string notes)
        {
            var safeDenom = Math.Max(0, denom);
            return new CoverageDimensionMetric
            {
                Dimension = name,
                Denominator = safeDenom,
                Planned = planned,
                Implemented = impl,
                Executed = exec,
                Passed = pass,
                Failed = fail,
                Blocked = blocked,
                NotRun = Math.Max(0, impl - exec),
                ImplementedCoveragePercent = safeDenom > 0 ? Math.Round(Math.Min(100.0, impl * 100.0 / safeDenom), 2) : null,
                ExecutedCoveragePercent = safeDenom > 0 ? Math.Round(Math.Min(100.0, exec * 100.0 / safeDenom), 2) : null,
                Notes = notes
            };
        }

        int totalStates = stateMachines.Sum(s => s.States.Count);
        int totalTransitions = stateMachines.Sum(s => s.Transitions.Count);
        int finRules = businessRules.Count(r => r.Module is "ACCOUNTING" or "ORDER" or "INVENTORY");
        int genNeg = generatedCases.Count(c => c.DesignTechnique == "NEGATIVE");
        int genBva = generatedCases.Count(c => c.DesignTechnique == "BOUNDARY");
        int genAuth = generatedCases.Count(c => c.DesignTechnique == "AUTHORIZATION");
        int genConc = generatedCases.Count(c => c.DesignTechnique == "CONCURRENCY");

        var apiExecCount = latestByCase.Values.Count(r => r.TestCaseCode.Contains("API", StringComparison.OrdinalIgnoreCase) || r.TestCaseCode.Contains("GW", StringComparison.OrdinalIgnoreCase));
        var sqlExecCount = latestByCase.Values.Count(r => r.TestCaseCode.Contains("SQL", StringComparison.OrdinalIgnoreCase));
        var finExecCount = latestByCase.Values.Count(r => r.TestCaseCode.Contains("FIN", StringComparison.OrdinalIgnoreCase));
        var secExecCount = latestByCase.Values.Count(r => r.TestCaseCode.Contains("SEC", StringComparison.OrdinalIgnoreCase));
        var uiExecCount = latestByCase.Values.Count(r => r.TestCaseCode.Contains("E2E", StringComparison.OrdinalIgnoreCase) || r.TestCaseCode.Contains("UI", StringComparison.OrdinalIgnoreCase));

        var dims = new List<CoverageDimensionMetric>
        {
            MakeDim("1. Requirement Coverage", businessRules.Count, businessRules.Count, generatedCases.Count(c => c.BusinessRuleCodes.Count > 0), Math.Min(businessRules.Count, latestByCase.Count), CountPassed(_ => true), CountFailed(_ => true), CountBlocked(_ => true), "Mapped to versioned Business Rule requirements"),
            MakeDim("2. Business Rule Coverage", businessRules.Count, businessRules.Count, businessRules.Count, businessRules.Count - uncoveredRules.Count, Math.Min(businessRules.Count, finExecCount + secExecCount), businessRules.Count(r => r.HasRequirementConflict), 0, $"{businessRules.Count(r => r.HasRequirementConflict)} rules have confirmed Requirement Conflicts"),
            MakeDim("3. API Execution Coverage", Math.Max(apis.Count, 1), apis.Count, registeredCases.Count(c => c.AdapterKey == "http-api-probe") + generatedCases.Count(c => c.DesignTechnique == "POSITIVE"), apiExecCount, CountPassed(r => r.TestCaseCode.Contains("API")), CountFailed(r => r.TestCaseCode.Contains("API")), CountBlocked(r => r.TestCaseCode.Contains("API")), "Happy-Path-Only API is NOT marked Fully Covered"),
            MakeDim("4. API Validation Coverage", Math.Max(apis.Count, 1), apis.Count, genNeg, Math.Min(genNeg, detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V03_INPUT)), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V03_INPUT && a.Status == TestResultStatus.PASS), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V03_INPUT && a.Status == TestResultStatus.FAIL), 0, $"{apisMissingNegative.Count} APIs missing registered Negative Tests"),
            MakeDim("5. Input Field Coverage", 26, 26, 26, detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V03_INPUT), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V03_INPUT && a.Status == TestResultStatus.PASS), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V03_INPUT && a.Status == TestResultStatus.FAIL), 0, "26 mandatory payload classes in InputValidationPayloadLibrary"),
            MakeDim("6. Boundary Value Coverage", Math.Max(genBva, 6), Math.Max(genBva, 6), genBva, detailedAssertions.Count(a => a.Operator == AssertionOperator.Between), detailedAssertions.Count(a => a.Operator == AssertionOperator.Between && a.Status == TestResultStatus.PASS), detailedAssertions.Count(a => a.Operator == AssertionOperator.Between && a.Status == TestResultStatus.FAIL), 0, "Min-1, Min, Min+1, Max-1, Max, Max+1 precision-aware boundaries"),
            MakeDim("7. Negative Test Coverage", Math.Max(apis.Count, 1), apis.Count, genNeg, detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V03_INPUT), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V03_INPUT && a.Status == TestResultStatus.PASS), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V03_INPUT && a.Status == TestResultStatus.FAIL), 0, "ERP has 0 Data Annotations -> high negative validation risk"),
            MakeDim("8. State Coverage", totalStates, totalStates, totalStates, detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V07_STATE_TRANSITION), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V07_STATE_TRANSITION && a.Status == TestResultStatus.PASS), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V07_STATE_TRANSITION && a.Status == TestResultStatus.FAIL), 0, $"11 ERP entity state machines ({totalStates} states modeled)"),
            MakeDim("9. State Transition Coverage", totalTransitions, totalTransitions, totalTransitions, detailedAssertions.Count(a => a.Operator == AssertionOperator.StateTransitionValid), detailedAssertions.Count(a => a.Operator == AssertionOperator.StateTransitionValid && a.Status == TestResultStatus.PASS), detailedAssertions.Count(a => a.Operator == AssertionOperator.StateTransitionValid && a.Status == TestResultStatus.FAIL), 0, "Includes invalid jumps, repeated, concurrent, compensation transitions"),
            MakeDim("10. Permission Coverage", Math.Max(genAuth, 10), Math.Max(genAuth, 10), genAuth + registeredCases.Count(c => c.AdapterKey == "security-probe"), secExecCount, CountPassed(r => r.TestCaseCode.Contains("SEC")), CountFailed(r => r.TestCaseCode.Contains("SEC")), CountBlocked(r => r.TestCaseCode.Contains("SEC")), "QA RBAC + ERP unauthenticated & role boundary enforcement"),
            MakeDim("11. Tenant Isolation Coverage", 9, 9, 9, detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V11_TENANT_ISOLATION), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V11_TENANT_ISOLATION && a.Status == TestResultStatus.PASS), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V11_TENANT_ISOLATION && a.Status == TestResultStatus.FAIL), 0, "9 SQL tenant databases; BUG-DB-01 RLS fail-open detected"),
            MakeDim("12. Database Table Coverage", Math.Max(tables.Count, 1), tables.Count, 9, sqlExecCount, CountPassed(r => r.TestCaseCode.Contains("SQL")), CountFailed(r => r.TestCaseCode.Contains("SQL")), CountBlocked(r => r.TestCaseCode.Contains("SQL")), "Read-Only SQL Reconciliation active against protected shared SQL"),
            MakeDim("13. Stored Procedure Coverage", Math.Max(sps.Count, 1), sps.Count, 5, 0, 0, 0, sps.Count, "Direct write SP execution BLOCKED on protected shared DB until isolated QA DB is seeded"),
            MakeDim("14. Financial Invariant Coverage", Math.Max(finRules, 6), Math.Max(finRules, 6), Math.Max(finRules, 6), Math.Max(finExecCount, detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V08_FINANCIAL)), CountPassed(r => r.TestCaseCode.Contains("FIN")), CountFailed(r => r.TestCaseCode.Contains("FIN")), 0, "Double-entry GL, Exact COGS, MWAC, VAT differential, Return reversal"),
            MakeDim("15. Event & Messaging Coverage", 6, 6, 4, detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V12_EVENT), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V12_EVENT && a.Status == TestResultStatus.PASS), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V12_EVENT && a.Status == TestResultStatus.FAIL), 1, "Outbox inspection live; RabbitMQ broker live replay BLOCKED while RabbitMQ offline"),
            MakeDim("16. UI Route Coverage", Math.Max(routes.Count, 1), routes.Count, registeredCases.Count(c => c.AdapterKey == "playwright-e2e"), uiExecCount, CountPassed(r => r.TestCaseCode.Contains("E2E")), CountFailed(r => r.TestCaseCode.Contains("E2E")), CountBlocked(r => r.TestCaseCode.Contains("E2E")), "16 multi-port portals + 57 discovered React routes"),
            MakeDim("17. UI Interaction Coverage", 16, 16, registeredCases.Count(c => c.AdapterKey == "playwright-e2e"), uiExecCount, CountPassed(r => r.TestCaseCode.Contains("E2E")), CountFailed(r => r.TestCaseCode.Contains("E2E")), CountBlocked(r => r.TestCaseCode.Contains("E2E")), "Form validation, DOM binding, console/network zero-error checks"),
            MakeDim("18. Concurrency & Race Condition Coverage", Math.Max(genConc, 4), Math.Max(genConc, 4), genConc, detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V06_TRANSACTION), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V06_TRANSACTION && a.Status == TestResultStatus.PASS), detailedAssertions.Count(a => a.ValidationCategory == ValidationCategory.V06_TRANSACTION && a.Status == TestResultStatus.FAIL), 2, "Write-DB live race tests BLOCKED on protected shared DB (safety guard); oracle & state models active"),
            MakeDim("19. Regression Coverage", 12, 12, 12, Math.Min(12, latestByCase.Count), CountPassed(_ => true), CountFailed(_ => true), CountBlocked(_ => true), "12 confirmed ERP bugs mapped to automated Regression Candidates")
        };

        return new IntelligentCoverageReport
        {
            Dimensions = dims,
            ApisMissingNegativeTests = apisMissingNegative.Take(50).ToList(),
            ApisHappyPathOnly = apisHappyPathOnly.Take(50).ToList(),
            UncoveredBusinessRules = uncoveredRules,
            TotalGeneratedCandidates = generatedCases.Count
        };
    }
}

/// <summary>
/// Section 16 — Intelligent Defect Classification (8 categories) & Automated Regression Test Candidate Generator.
/// </summary>
public sealed class IntelligentDefectAndRegressionService
{
    public DefectClassificationType ClassifyFailure(
        DetailedAssertionResult? failedAssertion,
        bool hasRequirementConflict,
        bool isInfraOffline,
        bool hasEvidence)
    {
        if (!hasEvidence) return DefectClassificationType.INSUFFICIENT_EVIDENCE;
        if (isInfraOffline) return DefectClassificationType.INFRASTRUCTURE_ERROR;
        if (hasRequirementConflict) return DefectClassificationType.REQUIREMENT_CONFLICT;
        if (failedAssertion == null) return DefectClassificationType.TEST_BUG;

        if (failedAssertion.FailureMessage?.Contains("timeout", StringComparison.OrdinalIgnoreCase) == true
            || failedAssertion.FailureMessage?.Contains("connection refused", StringComparison.OrdinalIgnoreCase) == true)
            return DefectClassificationType.INFRASTRUCTURE_ERROR;

        if (failedAssertion.FailureMessage?.Contains("Assertion evaluation error", StringComparison.OrdinalIgnoreCase) == true)
            return DefectClassificationType.TEST_BUG;

        return DefectClassificationType.PRODUCT_BUG;
    }

    public IReadOnlyList<RegressionTestCandidate> GetConfirmedBugRegressionCandidates() => new List<RegressionTestCandidate>
    {
        new() { CandidateCode = "REG-FIN-00", LinkedBugId = "BUG-FIN-00", LinkedRuleCode = "BR-ORD-03", Module = "ACCOUNTING/ORDER", Severity = "S0_BLOCKER", Title = "Exact COGS Snapshot non-null vs 70% Fallback", ExpectedBehavior = "0 SalesOrderLines have UnitCostSnapshot IS NULL; COGS = SUM(Qty * MWAC)", VerificationCommandOrAdapter = "sql-readonly-assertion:order.missing-exact-cogs-count + financial-oracle:exact-cogs", Classification = DefectClassificationType.PRODUCT_BUG, IsExecutableNow = true },
        new() { CandidateCode = "REG-FIN-01", LinkedBugId = "BUG-FIN-01", LinkedRuleCode = "BR-CAT-02", Module = "ORDER", Severity = "S0_BLOCKER", Title = "Reject Negative Price/Discount/TaxRate Input", ExpectedBehavior = "API rejects negative UnitPrice, Qty, Discount, TaxRate with HTTP 400", VerificationCommandOrAdapter = "http-api-probe (Negative payload) + Property-Based Financial Oracle", Classification = DefectClassificationType.PRODUCT_BUG, IsExecutableNow = true },
        new() { CandidateCode = "REG-FIN-03", LinkedBugId = "BUG-FIN-03", LinkedRuleCode = "BR-ORD-01", Module = "ORDER/ACCOUNTING", Severity = "S0_BLOCKER", Title = "VAT Rate Unit Consistency (0.10 vs 10%)", ExpectedBehavior = "Order VAT == Accounting VAT (variance <= 0.01 VND)", VerificationCommandOrAdapter = "Differential Oracle (RunDifferentialFormulaVatTest)", Classification = DefectClassificationType.REQUIREMENT_CONFLICT, IsExecutableNow = true },
        new() { CandidateCode = "REG-FIN-05", LinkedBugId = "BUG-FIN-05", LinkedRuleCode = "BR-INV-02", Module = "INVENTORY", Severity = "S0_BLOCKER", Title = "Zero-Cost Stocked Inventory MWAC Integrity", ExpectedBehavior = "0 stocked rows have AvgCost = 0 while QtyOnHand > 0", VerificationCommandOrAdapter = "sql-readonly-assertion:inventory.zero-cost-stock-count + financial-oracle:mwac-zero-cost", Classification = DefectClassificationType.PRODUCT_BUG, IsExecutableNow = true },
        new() { CandidateCode = "REG-ACC-02", LinkedBugId = "BUG-ACC-02", LinkedRuleCode = "BR-ACC-02", Module = "ACCOUNTING", Severity = "S0_BLOCKER", Title = "Sales Return Reverses Revenue, VAT (3331), and COGS/Inventory (156/632)", ExpectedBehavior = "Return journal includes balanced VAT and Inventory/COGS reversal legs", VerificationCommandOrAdapter = "financial-oracle:journal-balance (Sales Return template)", Classification = DefectClassificationType.REQUIREMENT_CONFLICT, IsExecutableNow = true },
        new() { CandidateCode = "REG-DB-01", LinkedBugId = "BUG-DB-01", LinkedRuleCode = "BR-IAM-03", Module = "CATALOG/SECURITY", Severity = "S0_BLOCKER", Title = "SQL RLS Fails Closed When SESSION_CONTEXT('OrganizationId') IS NULL", ExpectedBehavior = "SELECT COUNT(*) FROM cat.Products returns 0 without OrganizationId context", VerificationCommandOrAdapter = "DataReconciliationEngine:RECON-CAT-RLS-01", Classification = DefectClassificationType.PRODUCT_BUG, IsExecutableNow = true },
        new() { CandidateCode = "REG-DB-03", LinkedBugId = "BUG-DB-03", LinkedRuleCode = "BR-INV-03", Module = "INVENTORY/EVENT", Severity = "S1_CRITICAL", Title = "Inventory Outbox Messages Drained Without Stuck Pending Backlog", ExpectedBehavior = "0 Pending OutboxMessages older than 5 minutes", VerificationCommandOrAdapter = "DataReconciliationEngine:RECON-EVT-OUTBOX-01", Classification = DefectClassificationType.INFRASTRUCTURE_ERROR, IsExecutableNow = true },
        new() { CandidateCode = "REG-ORD-01", LinkedBugId = "BUG-ORD-01", LinkedRuleCode = "BR-ORD-02", Module = "ORDER", Severity = "S1_CRITICAL", Title = "Partial Sales Return Transitions to PARTIALLY_RETURNED (Not RETURNED)", ExpectedBehavior = "Partial return preserves order openness for remaining quantity", VerificationCommandOrAdapter = "StateMachineTestingEngine:SalesOrder", Classification = DefectClassificationType.REQUIREMENT_CONFLICT, IsExecutableNow = true },
        new() { CandidateCode = "REG-PUR-02", LinkedBugId = "BUG-PUR-02", LinkedRuleCode = "BR-PUR-01", Module = "PURCHASE", Severity = "S1_CRITICAL", Title = "Purchase Order Rejects DRAFT -> RECEIVED Without Approval", ExpectedBehavior = "State machine rejects unapproved receipt HTTP 400/409", VerificationCommandOrAdapter = "StateMachineTestingEngine:PurchaseOrder", Classification = DefectClassificationType.REQUIREMENT_GAP, IsExecutableNow = true },
        new() { CandidateCode = "REG-FE-01", LinkedBugId = "BUG-FE-01", LinkedRuleCode = "BR-CRM-01", Module = "STOREFRONT/CRM", Severity = "S1_CRITICAL", Title = "Reject Non-GUID Hardcoded CustomerId ('GOLD-9999-PM')", ExpectedBehavior = "Invalid Guid rejected HTTP 400; never causes HTTP 500 or wrong customer attribution", VerificationCommandOrAdapter = "http-api-probe (INP-TYPE payload)", Classification = DefectClassificationType.PRODUCT_BUG, IsExecutableNow = true },
        new() { CandidateCode = "REG-SEC-01", LinkedBugId = "BUG-SEC-01", LinkedRuleCode = "BR-IAM-02", Module = "IAM/SECURITY", Severity = "S0_BLOCKER", Title = "Customer Role Blocked From Staff/Admin/QA Endpoints", ExpectedBehavior = "HTTP 403 Forbidden with audit log entry", VerificationCommandOrAdapter = "security-probe (RBAC matrix)", Classification = DefectClassificationType.PRODUCT_BUG, IsExecutableNow = true },
        new() { CandidateCode = "REG-CONC-01", LinkedBugId = "BUG-INV-CONC", LinkedRuleCode = "BR-INV-01", Module = "INVENTORY", Severity = "S1_CRITICAL", Title = "Concurrent Stock Reservation Prevents Overselling (QtyReserved <= QtyOnHand)", ExpectedBehavior = "Exactly N valid reservations succeed; excess fail with HTTP 409", VerificationCommandOrAdapter = "Concurrent write test (requires isolated QA DB)", Classification = DefectClassificationType.PRODUCT_BUG, IsExecutableNow = false, BlockerReason = "BLOCKED on read-only ADMIN database; requires seeded isolated QA DB on ADMIN\\MSSQLSERVER25." }
    };
}

/// <summary>
/// Thread-safe file-backed store for Advanced Engine generated cases, detailed assertions, and reconciliation reports.
/// </summary>
public sealed class AdvancedQaStateStore
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private AdvancedStateModel _state = new();

    public sealed class AdvancedStateModel
    {
        public List<GeneratedTestCaseCandidate> GeneratedCases { get; set; } = new();
        public List<DetailedAssertionResult> Assertions { get; set; } = new();
        public List<ReconciliationReport> Reconciliations { get; set; } = new();
        public DateTime? LastGeneratedAtUtc { get; set; }
        public int LastDataAnnotationsFound { get; set; }
        public int LastSqlConstraintsFound { get; set; }
    }

    public AdvancedQaStateStore(string filePath)
    {
        _filePath = filePath;
        if (File.Exists(_filePath))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<AdvancedStateModel>(File.ReadAllText(_filePath), JsonOpts);
                if (loaded != null) _state = loaded;
            }
            catch { /* start clean on corrupt file */ }
        }
    }

    public async Task SaveGeneratedCasesAsync(List<GeneratedTestCaseCandidate> cases, int dataAnnotations, int sqlConstraints)
    {
        await _gate.WaitAsync();
        try
        {
            _state.GeneratedCases = cases;
            _state.LastGeneratedAtUtc = DateTime.UtcNow;
            _state.LastDataAnnotationsFound = dataAnnotations;
            _state.LastSqlConstraintsFound = sqlConstraints;
            await PersistLockedAsync();
        }
        finally { _gate.Release(); }
    }

    public async Task AddAssertionsAsync(IEnumerable<DetailedAssertionResult> results)
    {
        await _gate.WaitAsync();
        try
        {
            _state.Assertions.InsertRange(0, results);
            if (_state.Assertions.Count > 1000) _state.Assertions = _state.Assertions.Take(1000).ToList();
            await PersistLockedAsync();
        }
        finally { _gate.Release(); }
    }

    public async Task AddReconciliationAsync(ReconciliationReport report)
    {
        await _gate.WaitAsync();
        try
        {
            _state.Reconciliations.Insert(0, report);
            if (_state.Reconciliations.Count > 50) _state.Reconciliations = _state.Reconciliations.Take(50).ToList();
            await PersistLockedAsync();
        }
        finally { _gate.Release(); }
    }

    public AdvancedStateModel GetSnapshot() => _state;

    private async Task PersistLockedAsync()
    {
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        await File.WriteAllTextAsync(_filePath, JsonSerializer.Serialize(_state, JsonOpts));
    }
}
