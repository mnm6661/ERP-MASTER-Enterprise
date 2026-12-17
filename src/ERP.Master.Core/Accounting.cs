namespace ERP.Master.Core;

public enum BalanceType
{
    Debit,
    Credit
}

public sealed record Account(long Id, string Code, string Name, string NameEn, BalanceType NormalBalance, bool IsActive = true);

public sealed record JournalLine(long AccountId, decimal Debit, decimal Credit, string Description = "");

public sealed record JournalEntry(long Id, long CompanyId, long BranchId, DateTime EntryDate, string Reference,
    string Description, IReadOnlyList<JournalLine> Lines, bool Posted, DateTimeOffset CreatedAt);

public sealed class AccountingEngine
{
    public void ValidateBalanced(IReadOnlyList<JournalLine> lines)
    {
        if (lines.Count == 0)
            throw new InvalidOperationException("A journal entry must contain at least one line.");

        var debits = lines.Sum(x => x.Debit);
        var credits = lines.Sum(x => x.Credit);
        if (debits != credits)
            throw new InvalidOperationException($"Journal is unbalanced: debit {debits:F2}, credit {credits:F2}.");

        if (lines.Any(x => x.Debit < 0 || x.Credit < 0))
            throw new InvalidOperationException("Debit and credit amounts cannot be negative.");

        if (lines.Any(x => x.Debit > 0 && x.Credit > 0))
            throw new InvalidOperationException("A journal line cannot contain both debit and credit amounts.");
    }

    public IReadOnlyList<JournalLine> BuildSalesEntry(long receivableAccountId, long salesAccountId,
        long vatOutputAccountId, decimal netAmount, decimal vatAmount)
    {
        var lines = new[]
        {
            new JournalLine(receivableAccountId, netAmount + vatAmount, 0m, "Customer receivable"),
            new JournalLine(salesAccountId, 0m, netAmount, "Sales revenue"),
            new JournalLine(vatOutputAccountId, 0m, vatAmount, "VAT output")
        };
        ValidateBalanced(lines);
        return lines;
    }
}

public static class VatCalculator
{
    public const decimal SaudiVatRate = 0.15m;

    public static decimal Calculate(decimal amount, bool priceIncludesVat, decimal rate = SaudiVatRate)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (rate < 0) throw new ArgumentOutOfRangeException(nameof(rate));
        return priceIncludesVat
            ? decimal.Round(amount - (amount / (1m + rate)), 2)
            : decimal.Round(amount * rate, 2);
    }

    public static decimal NetAmount(decimal amount, bool priceIncludesVat, decimal rate = SaudiVatRate)
        => priceIncludesVat ? decimal.Round(amount - Calculate(amount, true, rate), 2)
            : decimal.Round(amount, 2);
}
