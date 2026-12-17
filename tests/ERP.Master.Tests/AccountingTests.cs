using ERP.Master.Core;

namespace ERP.Master.Tests;

public class AccountingTests
{
    [Fact]
    public void JournalEntry_MustBeBalanced()
    {
        var engine = new AccountingEngine();
        var lines = new[] { new JournalLine(1, 115m, 0m), new JournalLine(2, 0m, 115m) };
        engine.ValidateBalanced(lines);
        Assert.Equal(115m, lines.Sum(x => x.Debit));
        Assert.Equal(115m, lines.Sum(x => x.Credit));
    }

    [Fact]
    public void JournalEntry_MustRejectUnbalancedLines()
    {
        var engine = new AccountingEngine();
        var lines = new[] { new JournalLine(1, 100m, 0m), new JournalLine(2, 0m, 90m) };
        Assert.Throws<InvalidOperationException>(() => engine.ValidateBalanced(lines));
    }

    [Fact]
    public void SaudiVat_IsFifteenPercent()
    {
        Assert.Equal(15m, VatCalculator.Calculate(100m, false));
    }

    [Fact]
    public void VatIncluded_CalculatesNetAndVat()
    {
        Assert.Equal(15m, VatCalculator.Calculate(115m, true));
        Assert.Equal(100m, VatCalculator.NetAmount(115m, true));
    }

    [Fact]
    public void SalesEntry_PostsReceivableSalesAndVat()
    {
        var engine = new AccountingEngine();
        var lines = engine.BuildSalesEntry(10, 20, 30, 100m, 15m);
        Assert.Equal(115m, lines.Sum(x => x.Debit));
        Assert.Equal(115m, lines.Sum(x => x.Credit));
    }

    [Fact]
    public void InvoiceCalculator_ReturnsNetVatAndTotal()
    {
        var lines = new[] { new InvoiceLine(1, 2m, 100m, 0.15m) };
        var (net, vat, total) = InvoiceCalculator.Calculate(lines);
        Assert.Equal(200m, net);
        Assert.Equal(30m, vat);
        Assert.Equal(230m, total);
    }
}
