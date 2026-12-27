using AccountingService.Models;
using ERP.BuildingBlocks.Exceptions;

namespace AccountingService.Services;

public sealed record VasAccountBalanceInput(string AccountCode, decimal DebitBalance, decimal CreditBalance);

public sealed record AutoClose911Result(decimal NetProfit, List<JournalLineInput> Lines);

public static class VasAccountingEngine
{
    private static readonly HashSet<string> ClosableAccounts = new(StringComparer.OrdinalIgnoreCase)
    {
        "511", "515", "521", "632", "635", "641", "642", "711", "811"
    };

    public static List<JournalLineInput> BuildVoidReversalLines(IReadOnlyList<JournalLineInput> originalLines, string reason)
    {
        if (originalLines == null || originalLines.Count < 2)
            throw new BusinessException("Bút toán gốc phải có ít nhất 2 dòng để đảo ngược.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessException("Lý do đảo bút toán là bắt buộc.");

        AccountingAppService.ValidateDoubleEntryBalance(originalLines);

        var reversed = originalLines.Select(l => new JournalLineInput
        {
            AccountCode = l.AccountCode,
            DebitAmount = l.CreditAmount,
            CreditAmount = l.DebitAmount,
            LineNote = $"[ĐẢO] {l.LineNote}".Trim()
        }).ToList();

        AccountingAppService.ValidateDoubleEntryBalance(reversed);
        return reversed;
    }

    public static AutoClose911Result BuildAutoCloseTo911(IReadOnlyList<VasAccountBalanceInput> periodBalances)
    {
        if (periodBalances == null)
            throw new BusinessException("Danh sách số dư kỳ kế toán không được null.");

        var lines = new List<JournalLineInput>();
        decimal totalRevTo911 = 0m;
        decimal totalExpTo911 = 0m;

        foreach (var acc in periodBalances)
        {
            if (!ClosableAccounts.Contains(acc.AccountCode)) continue;
            var net = acc.CreditBalance - acc.DebitBalance;
            if (net > 0m)
            {
                totalRevTo911 += net;
                lines.Add(new JournalLineInput
                {
                    AccountCode = acc.AccountCode,
                    DebitAmount = net,
                    CreditAmount = 0m,
                    LineNote = $"Kết chuyển doanh thu/thu nhập TK {acc.AccountCode} sang 911"
                });
            }
            else if (net < 0m)
            {
                var exp = Math.Abs(net);
                totalExpTo911 += exp;
                lines.Add(new JournalLineInput
                {
                    AccountCode = acc.AccountCode,
                    DebitAmount = 0m,
                    CreditAmount = exp,
                    LineNote = $"Kết chuyển chi phí/giảm trừ TK {acc.AccountCode} sang 911"
                });
            }
        }

        if (totalRevTo911 > 0m)
        {
            lines.Add(new JournalLineInput
            {
                AccountCode = "911",
                DebitAmount = 0m,
                CreditAmount = totalRevTo911,
                LineNote = "Tổng doanh thu kết chuyển sang 911"
            });
        }

        if (totalExpTo911 > 0m)
        {
            lines.Add(new JournalLineInput
            {
                AccountCode = "911",
                DebitAmount = totalExpTo911,
                CreditAmount = 0m,
                LineNote = "Tổng chi phí kết chuyển sang 911"
            });
        }

        var netProfit = totalRevTo911 - totalExpTo911;
        if (netProfit > 0m)
        {
            lines.Add(new JournalLineInput { AccountCode = "911", DebitAmount = netProfit, CreditAmount = 0m, LineNote = "Kết chuyển lãi thuần sang 421" });
            lines.Add(new JournalLineInput { AccountCode = "421", DebitAmount = 0m, CreditAmount = netProfit, LineNote = "Lợi nhuận chưa phân phối" });
        }
        else if (netProfit < 0m)
        {
            var loss = Math.Abs(netProfit);
            lines.Add(new JournalLineInput { AccountCode = "421", DebitAmount = loss, CreditAmount = 0m, LineNote = "Kết chuyển lỗ thuần kỳ kế toán" });
            lines.Add(new JournalLineInput { AccountCode = "911", DebitAmount = 0m, CreditAmount = loss, LineNote = "Kết chuyển lỗ thuần từ 911" });
        }

        if (lines.Count >= 2)
            AccountingAppService.ValidateDoubleEntryBalance(lines);

        return new AutoClose911Result(netProfit, lines);
    }
}
