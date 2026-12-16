using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.Json;
using AccountingService.Data;
using Dapper;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;

namespace AccountingService.Services;

public sealed record BankStatementLineInput(
    Guid StatementLineId,
    DateTime TransactionDate,
    decimal Amount,
    string ReferenceText);

public sealed record LedgerBankLineInput(
    Guid JournalEntryId,
    DateTime EntryDate,
    decimal Amount,
    string ReferenceCode);

public sealed record BankReconcileMatchItem(
    Guid StatementLineId,
    Guid? MatchedJournalId,
    string Status,          // MATCHED_EXACT | MATCHED_FUZZY | UNMATCHED_SUSPENSE
    decimal ConfidenceScore);

public sealed record BankReconcileBatchResult(
    int MatchedCount,
    int SuspenseCount,
    IReadOnlyList<BankReconcileMatchItem> Matches);

public static class BankReconciliationEngine
{
    public static BankReconcileBatchResult AutoMatch(
        IReadOnlyList<BankStatementLineInput> bankLines,
        IReadOnlyList<LedgerBankLineInput> ledger112Lines,
        int dateWindowDays = 3)
    {
        var usedLedger = new HashSet<Guid>();
        var matches = new List<BankReconcileMatchItem>();
        int matched = 0, suspense = 0;

        foreach (var bank in bankLines ?? Array.Empty<BankStatementLineInput>())
        {
            LedgerBankLineInput? best = null;
            decimal bestScore = 0m;
            bool isExact = false;

            foreach (var gl in ledger112Lines ?? Array.Empty<LedgerBankLineInput>())
            {
                if (usedLedger.Contains(gl.JournalEntryId)) continue;
                if (gl.Amount != bank.Amount) continue;

                var dayDiff = Math.Abs((bank.TransactionDate.Date - gl.EntryDate.Date).Days);
                if (dayDiff > dateWindowDays) continue;

                var refHit = !string.IsNullOrWhiteSpace(gl.ReferenceCode)
                    && bank.ReferenceText.Contains(gl.ReferenceCode, StringComparison.OrdinalIgnoreCase);

                var score = refHit && dayDiff == 0 ? 1.00m
                    : refHit ? 0.95m
                    : dayDiff == 0 ? 0.85m
                    : 0.75m;

                if (score > bestScore)
                {
                    bestScore = score;
                    best = gl;
                    isExact = refHit;
                }
            }

            if (best != null)
            {
                usedLedger.Add(best.JournalEntryId);
                matched++;
                matches.Add(new BankReconcileMatchItem(
                    bank.StatementLineId,
                    best.JournalEntryId,
                    isExact ? "MATCHED_EXACT" : "MATCHED_FUZZY",
                    bestScore));
            }
            else
            {
                suspense++;
                matches.Add(new BankReconcileMatchItem(
                    bank.StatementLineId,
                    null,
                    "UNMATCHED_SUSPENSE",
                    0m));
            }
        }

        return new BankReconcileBatchResult(matched, suspense, matches);
    }
}

public sealed class ImportBankStatementRequest
{
    [Required] public string BankAccountNo { get; set; } = string.Empty;
    [Required] public string BankName { get; set; } = string.Empty;
    public DateTime? StatementDate { get; set; }
    public string? FileName { get; set; }
    [Required] public List<BankStatementImportLineDto> Lines { get; set; } = new();
}

public sealed class BankStatementImportLineDto
{
    public DateTime TransactionDate { get; set; }
    public decimal Amount { get; set; }
    public string ReferenceText { get; set; } = string.Empty;
    public string MatchStatus { get; set; } = "UNMATCHED_SUSPENSE";
    public decimal ConfidenceScore { get; set; }
    public Guid? MatchedJournalId { get; set; }
}

public sealed class BankReconciliationAppService
{
    private readonly AccountingDbContext _db;
    public BankReconciliationAppService(AccountingDbContext db) => _db = db;

    public async Task<List<dynamic>> GetStatementsAsync(Guid orgId)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_BankStatement_GetStatements",
            new { OrganizationId = orgId },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<dynamic?> ImportAndAutoMatchAsync(Guid orgId, ImportBankStatementRequest req, string actor)
    {
        var payload = req.Lines.Select(l => new
        {
            transactionDate = l.TransactionDate.Date,
            amount = l.Amount,
            referenceText = l.ReferenceText,
            matchStatus = l.MatchStatus,
            confidenceScore = l.ConfidenceScore,
            matchedJournalId = l.MatchedJournalId
        });

        using var conn = _db.CreateConnection();
        try
        {
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_BankStatement_ImportAndAutoMatch",
                new
                {
                    OrganizationId = orgId,
                    req.BankAccountNo,
                    req.BankName,
                    StatementDate = (req.StatementDate ?? DateTime.UtcNow).Date,
                    req.FileName,
                    LinesJson = JsonSerializer.Serialize(payload),
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }
}
