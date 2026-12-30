using TextCases;

public class TextCasesTests
{
    private static readonly Invoice Good = new("Acme Ltd", "2026-03-12", 350, "USD", "Office", [250, 100]);
    private static Document Doc(string language) => new("X", language, "", "Acme Ltd", "2026-03-12", 350, "USD", "Office", [250, 100]);

    [Fact]
    public void A_good_invoice_has_no_errors() => Assert.Empty(Validator.Validate(Good));

    [Theory]
    [InlineData("12 March 2026")]
    [InlineData("2026-02-30")]
    [InlineData("")]
    public void A_date_must_parse(string date) =>
        Assert.Contains(Validator.Validate(Good with { Date = date }), e => e.StartsWith("date"));

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void A_total_must_be_above_zero(int total) =>
        Assert.Contains(Validator.Validate(Good with { Total = total }), e => e.StartsWith("total"));

    [Theory]
    [InlineData("GBP")]
    [InlineData("usd")]
    [InlineData("$")]
    public void A_currency_must_be_in_the_list(string currency) =>
        Assert.Contains(Validator.Validate(Good with { Currency = currency }), e => e.StartsWith("currency"));

    [Fact]
    public void Vendor_and_category_are_checked() =>
        Assert.Equal(2, Validator.Validate(Good with { Vendor = " ", Category = "Food" }).Count);

    [Fact]
    public void Total_mismatch_needs_item_lines()
    {
        Assert.False(Validator.TotalMismatch(Good));
        Assert.True(Validator.TotalMismatch(Good with { Total = 400 }));
        Assert.False(Validator.TotalMismatch(Good with { Total = 400, LineAmounts = [] }));
        Assert.False(Validator.TotalMismatch(Good with { LineAmounts = null! }));
    }

    [Theory]
    [InlineData("vendor", true)]
    [InlineData("date", false)]
    [InlineData("total", true)]
    public void Vendor_ignores_case_and_punctuation_only(string field, bool correct) =>
        Assert.Equal(correct, Accuracy.IsCorrect(field, Doc("en"), Good with { Vendor = " acme  LTD. ", Date = "2026-12-03" }));

    [Fact]
    public void A_different_vendor_name_is_wrong() =>
        Assert.False(Accuracy.IsCorrect("vendor", Doc("en"), Good with { Vendor = "Acme" }));

    [Fact]
    public void Score_counts_per_field_and_language_and_no_result_is_wrong()
    {
        Extracted[] results = [new(Doc("en"), Good), new(Doc("en"), Good with { Total = 1 }), new(Doc("ar"), null)];

        Assert.Equal((1, 2), Accuracy.Score(results, "total", "en"));
        Assert.Equal((0, 1), Accuracy.Score(results, "total", "ar"));
        Assert.Equal((2, 3), Accuracy.Score(results, "vendor"));
    }

    [Fact]
    public void LineScore_needs_exactly_the_same_amounts()
    {
        Extracted[] results =
        [
            new(Doc("en"), Good with { LineAmounts = [100, 250] }),
            new(Doc("en"), Good with { LineAmounts = [250] }),
            new(Doc("en"), Good with { LineAmounts = [250, 250, 100, 100] }),
            new(Doc("en") with { Lines = [] }, Good),
        ];

        Assert.Equal((1, 3), Accuracy.LineScore(results));
    }

    [Fact]
    public void Only_the_planted_invoice_has_lines_that_do_not_add_up() =>
        Assert.Equal([Data.PlantedAnomaly], Data.Load().Documents
            .Where(d => d.Lines.Length > 0 && d.Lines.Sum() != d.Total).Select(d => d.Id));

    [Fact]
    public void Dataset_is_valid_and_has_the_expected_shape()
    {
        var data = Data.Load();

        Assert.Equal(5, data.Documents.Count(d => d.Language == "en"));
        Assert.Equal(5, data.Documents.Count(d => d.Language == "ar"));
        Assert.Equal(6, data.Reviews.Count);
        Assert.Equal(3, data.Translations.Count);
        Assert.Contains(data.Documents, d => d.Id == Data.PlantedAnomaly);
        Assert.All(data.Documents, d => Assert.Empty(Validator.Validate(
            new Invoice(d.Vendor, d.Date, d.Total, d.Currency, d.Category, []))));
    }
}
