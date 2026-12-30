using System.Text.Json;

namespace TextCases;

public sealed record Document(string Id, string Language, string Text, string Vendor, string Date, decimal Total, string Currency, string Category, decimal[] Lines);
public sealed record Review(string Text, string Sentiment);
public sealed record Translation(string Arabic, string Reference);

public sealed record Data(List<Document> Documents, List<Review> Reviews, List<Translation> Translations)
{
    /// <summary>The invoice planted with a total that does not match its lines.</summary>
    public const string PlantedAnomaly = "AR2";

    public static Data Load() => JsonSerializer.Deserialize<Data>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data.json")), JsonSerializerOptions.Web)!;
}
