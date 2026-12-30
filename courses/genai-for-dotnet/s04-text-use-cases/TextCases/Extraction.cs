using System.ComponentModel;
using System.Globalization;

namespace TextCases;

/// <summary>What the model is asked to return (the JSON schema is generated from this record).</summary>
public sealed record Invoice(
    [property: Description("Company that issued the document, exactly as written, in its original language")] string Vendor,
    [property: Description("Document date as yyyy-MM-dd")] string Date,
    [property: Description("Total amount to pay, as stated in the document")] decimal Total,
    [property: Description("ISO currency code: USD, EUR, EGP, SAR or AED")] string Currency,
    [property: Description("One of: Office, IT, Cleaning, Travel, Utilities")] string Category,
    [property: Description("The amount of each item line, without the total. Empty if there are no item lines")] decimal[] LineAmounts);

public static class Validator
{
    public static readonly string[] Currencies = ["USD", "EUR", "EGP", "SAR", "AED"];
    public static readonly string[] Categories = ["Office", "IT", "Cleaning", "Travel", "Utilities"];

    public static List<string> Validate(Invoice invoice)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(invoice.Vendor)) errors.Add("vendor is empty");
        if (!DateOnly.TryParseExact(invoice.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            errors.Add($"date '{invoice.Date}' is not a yyyy-MM-dd date");
        if (invoice.Total <= 0) errors.Add($"total {invoice.Total.ToString(CultureInfo.InvariantCulture)} is not above 0");
        if (!Currencies.Contains(invoice.Currency)) errors.Add($"currency '{invoice.Currency}' is not allowed");
        if (!Categories.Contains(invoice.Category)) errors.Add($"category '{invoice.Category}' is not allowed");
        return errors;
    }

    /// <summary>True when there are item lines and they do not add up to the total.</summary>
    public static bool TotalMismatch(Invoice invoice) =>
        invoice.LineAmounts is { Length: > 0 } lines && lines.Sum() != invoice.Total;
}
