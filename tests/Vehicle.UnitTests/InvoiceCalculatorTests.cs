using Vehicle.Calculations;

namespace Vehicle.UnitTests;

public class InvoiceCalculatorTests
{
    private static InvoiceRequest OneLine(decimal unitPrice, int quantity = 1, decimal taxRate = 0m) =>
        new([new InvoiceLine("SKU-1", unitPrice, quantity)], taxRate);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(99.99, 0)]
    [InlineData(100, 0.05)]
    [InlineData(499.99, 0.05)]
    [InlineData(500, 0.10)]
    [InlineData(999.99, 0.10)]
    [InlineData(1000, 0.15)]
    [InlineData(50000, 0.15)]
    public void Discount_rate_follows_the_tier_boundaries(decimal subtotal, decimal expectedRate)
    {
        Assert.Equal(expectedRate, InvoiceCalculator.DiscountRateFor(subtotal));
    }

    [Fact]
    public void Subtotal_sums_price_times_quantity_over_all_lines()
    {
        var request = new InvoiceRequest(
            [new InvoiceLine("A", 10m, 3), new InvoiceLine("B", 2.5m, 4)],
            TaxRate: 0m);

        var result = InvoiceCalculator.Calculate(request);

        Assert.Equal(40m, result.Subtotal);
        Assert.Equal(0m, result.Discount);
        Assert.Equal(40m, result.Total);
    }

    [Fact]
    public void Discount_is_capped_at_200()
    {
        // 15% of 2000 is 300, so the cap applies.
        var result = InvoiceCalculator.Calculate(OneLine(2000m));

        Assert.Equal(0.15m, result.DiscountRate);
        Assert.Equal(InvoiceCalculator.DiscountCap, result.Discount);
        Assert.Equal(1800m, result.Total);
    }

    [Fact]
    public void Discount_just_under_the_cap_is_not_capped()
    {
        // 15% of 1333.20 is 199.98, under the cap, so the full tier rate applies.
        var result = InvoiceCalculator.Calculate(OneLine(1333.20m));

        Assert.Equal(199.98m, result.Discount);
    }

    [Fact]
    public void Tax_is_charged_after_the_discount()
    {
        // 500 less 10% is 450; 20% tax on 450 is 90.
        var result = InvoiceCalculator.Calculate(OneLine(500m, taxRate: 0.20m));

        Assert.Equal(50m, result.Discount);
        Assert.Equal(450m, result.TaxableAmount);
        Assert.Equal(90m, result.Tax);
        Assert.Equal(540m, result.Total);
    }

    [Fact]
    public void Tax_midpoints_round_away_from_zero()
    {
        // 10% of 0.05 is 0.005. Banker's rounding (the .NET default) would give 0.00; the rule says 0.01.
        var result = InvoiceCalculator.Calculate(OneLine(0.05m, taxRate: 0.10m));

        Assert.Equal(0.01m, result.Tax);
        Assert.Equal(0.06m, result.Total);
    }

    [Fact]
    public void Zero_price_line_is_allowed()
    {
        var result = InvoiceCalculator.Calculate(OneLine(0m, quantity: 5, taxRate: 0.2m));

        Assert.Equal(0m, result.Total);
    }

    [Fact]
    public void Empty_lines_are_rejected()
    {
        var ex = Assert.Throws<InvoiceValidationException>(
            () => InvoiceCalculator.Calculate(new InvoiceRequest([], 0m)));

        Assert.True(ex.Errors.ContainsKey("lines"));
    }

    [Theory]
    [InlineData("SKU", 1, 0, "Quantity must be at least 1.")]
    [InlineData("SKU", 1, -2, "Quantity must be at least 1.")]
    [InlineData("SKU", -0.01, 1, "Unit price cannot be negative.")]
    [InlineData(" ", 1, 1, "SKU is required.")]
    public void Invalid_lines_are_rejected_with_the_line_index(string sku, decimal price, int quantity, string message)
    {
        var request = new InvoiceRequest(
            [new InvoiceLine("OK", 1m, 1), new InvoiceLine(sku, price, quantity)],
            TaxRate: 0m);

        var ex = Assert.Throws<InvoiceValidationException>(() => InvoiceCalculator.Calculate(request));

        Assert.Contains(message, ex.Errors["lines[1]"]);
        Assert.False(ex.Errors.ContainsKey("lines[0]"));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(0.2501)]
    public void Tax_rate_outside_0_to_25_percent_is_rejected(decimal taxRate)
    {
        var ex = Assert.Throws<InvoiceValidationException>(
            () => InvoiceCalculator.Calculate(OneLine(10m, taxRate: taxRate)));

        Assert.True(ex.Errors.ContainsKey("taxRate"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.25)]
    public void Tax_rate_boundaries_are_allowed(decimal taxRate)
    {
        var result = InvoiceCalculator.Calculate(OneLine(100m, taxRate: taxRate));

        Assert.Equal(95m * (1 + taxRate), result.Total);
    }

    [Fact]
    public void Quantity_above_1000_on_one_line_is_rejected()
    {
        var ex = Assert.Throws<InvoiceValidationException>(
            () => InvoiceCalculator.Calculate(OneLine(1m, quantity: 1001)));

        Assert.Contains("Quantity cannot be more than 1000.", ex.Errors["lines[0]"]);
    }

    [Fact]
    public void Quantity_of_exactly_1000_is_allowed()
    {
        var result = InvoiceCalculator.Calculate(OneLine(1m, quantity: 1000));

        Assert.Equal(1000m, result.Subtotal);
    }
}
