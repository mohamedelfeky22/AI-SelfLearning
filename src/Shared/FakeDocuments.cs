namespace Lab.Shared;

public sealed record FakeDocument(string Id, string Folder, string Title, string Body)
{
    public bool Archived { get; set; }
}

/// <summary>
/// Small in-memory "document store" used by exercises 02 and 03.
/// Everything here is invented: no real companies, people or numbers.
/// </summary>
public static class FakeDocuments
{
    public static readonly List<FakeDocument> All =
    [
        new("DOC-001", "contracts", "Office lease agreement - Blue Heron Logistics",
            "Lease of 240 square metres of office space on Cedar Street for 36 months. Monthly rent 4,200 USD, payable on the first day of each month. Either party may terminate with 90 days written notice."),
        new("DOC-002", "contracts", "Cleaning services contract - Maple Facility Care",
            "Daily cleaning of the Cedar Street office, five days per week. Fixed fee 950 USD per month. The contract renews automatically every 12 months unless cancelled 30 days before the renewal date."),
        new("DOC-003", "contracts", "Software maintenance agreement - Lantern Systems",
            "Maintenance and support for the warehouse tracking software. Response time for critical incidents is 4 hours. Annual fee 18,000 USD, invoiced quarterly."),
        new("DOC-004", "invoices", "Invoice INV-2031 - Lantern Systems",
            "Quarterly maintenance fee for January to March. Amount due 4,500 USD. Payment terms 30 days. Reference contract DOC-003."),
        new("DOC-005", "invoices", "Invoice INV-2032 - Maple Facility Care",
            "Cleaning services for March. Amount due 950 USD. One extra deep-cleaning visit charged at 120 USD. Total 1,070 USD."),
        new("DOC-006", "invoices", "Invoice INV-2040 - Quill Stationery",
            "Printer paper, 40 boxes, and toner cartridges, 6 units. Total 612 USD. Delivery to the Cedar Street office completed."),
        new("DOC-007", "invoices", "Invoice INV-1987 - Quill Stationery (duplicate)",
            "Duplicate copy of an older stationery invoice that was already paid last year. Kept by mistake. Total 208 USD."),
        new("DOC-008", "letters", "Complaint letter about a late delivery",
            "A customer complains that a pallet of garden tools arrived nine days late and two boxes were damaged. The customer asks for a refund of the delivery fee."),
        new("DOC-009", "letters", "Reply to the late delivery complaint",
            "We apologise for the late delivery, refund the delivery fee of 85 USD and offer a 10 percent discount on the next order."),
        new("DOC-010", "letters", "Notice of rent increase",
            "The landlord informs the tenant that the monthly rent for the Cedar Street office will increase by 3 percent from the start of next year."),
        new("DOC-011", "hr", "Remote work policy",
            "Employees may work from home up to two days per week with manager approval. Equipment is provided by the company. Core hours are 10:00 to 15:00."),
        new("DOC-012", "hr", "Annual leave policy",
            "Each employee receives 21 working days of paid annual leave. Up to 5 unused days may be carried over to the next year."),
    ];

    public static IReadOnlyList<string> Folders => All.Select(d => d.Folder).Distinct().Order().ToList();

    public static int CountInFolder(string folder)
    {
        var name = folder.Trim().Trim('/', '\\');
        if (!Folders.Contains(name, StringComparer.OrdinalIgnoreCase))
            throw new DirectoryNotFoundException($"Folder '{folder}' does not exist. Known folders: {string.Join(", ", Folders)}.");
        return All.Count(d => d.Folder.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Very simple keyword search: counts how many query words appear in title + body.</summary>
    public static IReadOnlyList<FakeDocument> Search(string query, int max = 5)
    {
        var words = query.Split([' ', ',', '.', ';', ':', '?', '!', '"', '\''], StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 2)
            .Select(w => w.ToLowerInvariant())
            .Distinct()
            .ToList();
        if (words.Count == 0) return [];

        return All
            .Select(d => new { Doc = d, Text = (d.Title + " " + d.Body + " " + d.Folder).ToLowerInvariant() })
            .Select(x => new { x.Doc, Score = words.Count(w => x.Text.Contains(w)) })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Doc.Id)
            .Take(max)
            .Select(x => x.Doc)
            .ToList();
    }

    public static FakeDocument? Get(string id) =>
        All.FirstOrDefault(d => d.Id.Equals(id.Trim(), StringComparison.OrdinalIgnoreCase));
}
