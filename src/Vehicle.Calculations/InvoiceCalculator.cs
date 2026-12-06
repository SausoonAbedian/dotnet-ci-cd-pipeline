namespace Vehicle.Calculations;

public sealed record InvoiceLine(string Sku, decimal UnitPrice, int Quantity);

public sealed record InvoiceRequest(IReadOnlyList<InvoiceLine> Lines, decimal TaxRate);

public sealed record InvoiceResult(
    decimal Subtotal,
    decimal DiscountRate,
    decimal Discount,
    decimal TaxableAmount,
    decimal Tax,
    decimal Total);

public sealed class InvoiceValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("The invoice request is invalid.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

/// <summary>
/// Invoice rules, in order:
/// 1. At least one line; every line has a SKU, a unit price of 0 or more, and a quantity from 1 to 1000.
/// 2. Tax rate is between 0 and 0.25 inclusive.
/// 3. Subtotal is the sum of unit price times quantity.
/// 4. Volume discount by subtotal: under 100 none, from 100 5%, from 500 10%, from 1000 15%.
/// 5. The discount is capped at 200.
/// 6. Tax is charged on the subtotal after discount.
/// 7. Discount, tax and total are rounded to 2 decimals, midpoints away from zero.
/// </summary>
public static class InvoiceCalculator
{
    public const decimal MaxTaxRate = 0.25m;
    public const decimal DiscountCap = 200m;
    public const int MaxQuantityPerLine = 1000;

    private static readonly (decimal From, decimal Rate)[] Tiers =
    [
        (1000m, 0.15m),
        (500m, 0.10m),
        (100m, 0.05m),
    ];

    public static InvoiceResult Calculate(InvoiceRequest request)
    {
        Validate(request);

        var subtotal = request.Lines.Sum(l => l.UnitPrice * l.Quantity);
        var rate = DiscountRateFor(subtotal);
        var discount = Math.Min(Round(subtotal * rate), DiscountCap);
        var taxable = subtotal - discount;
        var tax = Round(taxable * request.TaxRate);

        return new InvoiceResult(
            Subtotal: Round(subtotal),
            DiscountRate: rate,
            Discount: discount,
            TaxableAmount: Round(taxable),
            Tax: tax,
            Total: Round(taxable + tax));
    }

    public static decimal DiscountRateFor(decimal subtotal)
    {
        foreach (var (from, rate) in Tiers)
        {
            if (subtotal >= from) return rate;
        }
        return 0m;
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static void Validate(InvoiceRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.Lines is null || request.Lines.Count == 0)
        {
            errors["lines"] = ["At least one line is required."];
        }
        else
        {
            for (var i = 0; i < request.Lines.Count; i++)
            {
                var line = request.Lines[i];
                var problems = new List<string>();
                if (string.IsNullOrWhiteSpace(line.Sku)) problems.Add("SKU is required.");
                if (line.UnitPrice < 0) problems.Add("Unit price cannot be negative.");
                if (line.Quantity < 1) problems.Add("Quantity must be at least 1.");
                if (line.Quantity > MaxQuantityPerLine) problems.Add($"Quantity cannot be more than {MaxQuantityPerLine}.");
                if (problems.Count > 0) errors[$"lines[{i}]"] = [.. problems];
            }
        }

        if (request.TaxRate is < 0 or > MaxTaxRate)
        {
            errors["taxRate"] = [$"Tax rate must be between 0 and {MaxTaxRate}."];
        }

        if (errors.Count > 0) throw new InvoiceValidationException(errors);
    }
}
