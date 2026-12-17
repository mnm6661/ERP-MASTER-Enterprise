namespace ERP.Master.Core;

public sealed record Company(long Id, string Name, string NameEn, string VatNumber, string Currency = "SAR");
public sealed record Branch(long Id, long CompanyId, string Name, string NameEn);
public sealed record Customer(long Id, long CompanyId, string Name, string Phone, decimal CreditLimit);
public sealed record Supplier(long Id, long CompanyId, string Name, string Phone);
public sealed record Product(long Id, long CompanyId, string Sku, string Name, string NameEn, decimal UnitPrice,
    decimal Cost, int ReorderLevel);

public sealed record InvoiceLine(long ProductId, decimal Quantity, decimal UnitPrice, decimal VatRate);

public sealed record SalesInvoice(long Id, long CompanyId, long BranchId, long CustomerId, string Number,
    DateTime IssueDate, IReadOnlyList<InvoiceLine> Lines, bool Posted);

public static class InvoiceCalculator
{
    public static (decimal Net, decimal Vat, decimal Total) Calculate(IReadOnlyList<InvoiceLine> lines)
    {
        if (lines.Any(x => x.Quantity < 0 || x.UnitPrice < 0 || x.VatRate < 0))
            throw new ArgumentException("Invoice quantities, prices and VAT rates cannot be negative.");

        var net = lines.Sum(x => decimal.Round(x.Quantity * x.UnitPrice, 2));
        var vat = lines.Sum(x => decimal.Round(x.Quantity * x.UnitPrice * x.VatRate, 2));
        var total = decimal.Round(net + vat, 2);
        return (decimal.Round(net, 2), decimal.Round(vat, 2), total);
    }
}
