using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using AccountingService.Repositories;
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
    private readonly BankReconciliationRepository _repo;
    public BankReconciliationAppService(BankReconciliationRepository repo) => _repo = repo;

    public Task<List<dynamic>> GetStatementsAsync(Guid orgId) => _repo.GetStatementsAsync(orgId);

    /// <summary>
    /// DEF-V20-007 & Zero-Client-Trust: Tải bút toán TK 112 thực tế từ CSDL, chạy BankReconciliationEngine.AutoMatch
    /// phía server và lưu kết quả đối soát chính xác (TUYỆT ĐỐI bỏ qua matchStatus/matchedJournalId do client gửi).
    /// </summary>
    public async Task<object> ImportAndAutoMatchAsync(Guid orgId, ImportBankStatementRequest req, string actor)
    {
        if (req.Lines == null || req.Lines.Count == 0)
            throw new BusinessException("Sao kê ngân hàng phải có ít nhất 1 dòng giao dịch.");

        var ledger112 = await _repo.GetUnreconciledBookEntriesAsync(orgId, 90);
        var bankInputs = req.Lines.Select(l => new BankStatementLineInput(
            Guid.NewGuid(),
            l.TransactionDate.Date,
            l.Amount,
            l.ReferenceText ?? string.Empty
        )).ToList();

        var autoMatch = BankReconciliationEngine.AutoMatch(bankInputs, ledger112, dateWindowDays: 3);
        var matchByLineId = autoMatch.Matches.ToDictionary(m => m.StatementLineId);

        var payload = bankInputs.Select(b =>
        {
            var m = matchByLineId[b.StatementLineId];
            return new
            {
                transactionDate = b.TransactionDate,
                amount = b.Amount,
                referenceText = b.ReferenceText,
                matchStatus = m.Status,
                confidenceScore = m.ConfidenceScore,
                matchedJournalId = m.MatchedJournalId
            };
        });

        try
        {
            var statement = await _repo.ImportAndAutoMatchAsync(orgId, req, JsonSerializer.Serialize(payload), actor);
            return new
            {
                statement,
                matchedCount = autoMatch.MatchedCount,
                suspenseCount = autoMatch.SuspenseCount,
                matches = autoMatch.Matches
            };
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }
}
