// Exercise 01 - tokens, latency, cost estimate, JSON extraction, usage log per user.
// Everything runs against a LOCAL Ollama server. All texts are synthetic.
using System.Globalization;
using System.Text;
using System.Text.Json;
using Lab.Shared;

Console.OutputEncoding = Encoding.UTF8;
var inv = CultureInfo.InvariantCulture;

// ---- configuration (command line, with defaults) --------------------------------------------
// Prices are "USD per 1 million tokens" of an imaginary paid API. Change them to compare.
double priceIn = GetArg("--price-in", 3.00);
double priceOut = GetArg("--price-out", 15.00);
string csvPath = GetArgText("--csv", "usage-log.csv");

using var ollama = new OllamaApi();
Console.WriteLine($"Model: {ollama.Model}   Server: {ollama.BaseUrl}   keep_alive: {ollama.KeepAlive}");
Console.WriteLine($"Price assumption: {priceIn.ToString("0.00", inv)} USD / 1M input tokens, {priceOut.ToString("0.00", inv)} USD / 1M output tokens");
Console.WriteLine();

var usage = new List<UsageRow>();

// ---- part 1: three prompt sizes ----------------------------------------------------------------
var prompts = new (string Name, string User, string Prompt)[]
{
    ("short", "alice", "In one sentence, what is a token in a large language model?"),
    ("medium", "bob", "Summarise the following notes in two sentences.\n\n" + string.Join("\n\n", SampleText.Paragraphs.Take(2))),
    ("long", "carol", "Summarise the following notes in three bullet points.\n\n" + string.Join("\n\n", SampleText.Paragraphs)),
};

Console.WriteLine("== Part 1: prompt size vs tokens and latency ==");
Console.WriteLine($"{"call",-8}{"user",-7}{"chars",7}{"prompt_tok",12}{"output_tok",12}{"tok/sec",9}{"load s",8}{"total s",9}{"est. cost USD",15}");
foreach (var (name, user, prompt) in prompts)
{
    var r = await ollama.ChatAsync(prompt, numPredict: 200);
    var row = Log(user, name, r);
    Console.WriteLine($"{name,-8}{user,-7}{prompt.Length,7}{r.PromptTokens,12}{r.OutputTokens,12}{r.TokensPerSecond.ToString("0.0", inv),9}{r.LoadSeconds.ToString("0.00", inv),8}{r.TotalSeconds.ToString("0.00", inv),9}{row.CostUsd.ToString("0.000000", inv),15}");
}
Console.WriteLine();

// ---- part 2: JSON extraction with validation against the source text ---------------------------
Console.WriteLine("== Part 2: JSON extraction (format=json) + validation ==");
var invoices = new (string Name, string User, string Text)[]
{
    ("invoice-A", "alice", SampleText.InvoiceA),
    ("invoice-B", "bob", SampleText.InvoiceB), // has NO date on purpose
};
string[] fields = ["invoice_number", "date", "amount"];

foreach (var (name, user, text) in invoices)
{
    var prompt =
        "Extract these fields from the invoice text below and answer with a JSON object only.\n" +
        "Fields: invoice_number, date, amount.\n" +
        "Copy each value exactly as it is written in the text, as a string. " +
        "If a field is not in the text, use null.\n\n" +
        "Invoice text:\n" + text;

    var r = await ollama.ChatAsync(prompt, json: true, numPredict: 150);
    Log(user, "extract-" + name, r);

    Console.WriteLine($"-- {name} (user {user}) --");
    Console.WriteLine("raw model output: " + r.Content.ReplaceLineEndings(" ").Trim());

    Dictionary<string, string?> extracted;
    try
    {
        extracted = ParseFlatJson(r.Content);
    }
    catch (JsonException ex)
    {
        Console.WriteLine("  JSON parse failed, nothing kept: " + ex.Message);
        continue;
    }

    var kept = new Dictionary<string, string>();
    foreach (var field in fields)
    {
        extracted.TryGetValue(field, out var value);
        if (string.IsNullOrWhiteSpace(value))
            Console.WriteLine($"  {field,-15} MISSING  (model returned nothing)");
        else if (ExistsInSource(value, text))
        {
            kept[field] = value;
            Console.WriteLine($"  {field,-15} OK       \"{value}\" found in source text");
        }
        else
            Console.WriteLine($"  {field,-15} DROPPED  \"{value}\" is NOT in the source text");
    }
    Console.WriteLine("  validated result: " + JsonSerializer.Serialize(kept));
    Console.WriteLine();
}

// The model may behave in a run, so always show the validator catching an invented value (no LLM call here).
Console.WriteLine("-- validator self-check with made-up values --");
Console.WriteLine($"  \"INV-9999\" in invoice-A? {(ExistsInSource("INV-9999", SampleText.InvoiceA) ? "OK" : "DROPPED (not in the source text)")}");
Console.WriteLine($"  \"1250.50\"  in invoice-A? {(ExistsInSource("1250.50", SampleText.InvoiceA) ? "OK (matches 1,250.50 after removing the comma)" : "DROPPED")}");
Console.WriteLine();

// ---- part 3: usage log to CSV and per-user summary ---------------------------------------------
var csv = new StringBuilder();
csv.AppendLine("timestamp_utc,user,call,model,prompt_tokens,output_tokens,total_seconds,tokens_per_sec,est_cost_usd");
foreach (var u in usage)
    csv.AppendLine(string.Join(",", u.TimestampUtc.ToString("o", inv), u.User, u.Call, u.Model, u.PromptTokens, u.OutputTokens,
        u.TotalSeconds.ToString("0.000", inv), u.TokensPerSecond.ToString("0.0", inv), u.CostUsd.ToString("0.000000", inv)));
await File.WriteAllTextAsync(csvPath, csv.ToString());

Console.WriteLine($"== Part 3: usage per user (log written to {csvPath}) ==");
Console.WriteLine($"{"user",-8}{"calls",6}{"prompt_tok",12}{"output_tok",12}{"total s",9}{"est. cost USD",15}");
foreach (var g in usage.GroupBy(u => u.User).OrderBy(g => g.Key))
    Console.WriteLine($"{g.Key,-8}{g.Count(),6}{g.Sum(u => u.PromptTokens),12}{g.Sum(u => u.OutputTokens),12}{g.Sum(u => u.TotalSeconds).ToString("0.00", inv),9}{g.Sum(u => u.CostUsd).ToString("0.000000", inv),15}");
Console.WriteLine($"{"ALL",-8}{usage.Count,6}{usage.Sum(u => u.PromptTokens),12}{usage.Sum(u => u.OutputTokens),12}{usage.Sum(u => u.TotalSeconds).ToString("0.00", inv),9}{usage.Sum(u => u.CostUsd).ToString("0.000000", inv),15}");

double perCall = usage.Sum(u => u.CostUsd) / usage.Count;
Console.WriteLine();
Console.WriteLine($"At this average ({perCall.ToString("0.000000", inv)} USD per call), 100,000 calls per month would cost about {(perCall * 100_000).ToString("0.00", inv)} USD on the paid API.");

await ollama.UnloadAsync();
return;

// ---- helpers -----------------------------------------------------------------------------------
UsageRow Log(string user, string call, ChatResult r)
{
    var cost = r.PromptTokens / 1_000_000.0 * priceIn + r.OutputTokens / 1_000_000.0 * priceOut;
    var row = new UsageRow(DateTime.UtcNow, user, call, ollama.Model, r.PromptTokens, r.OutputTokens, r.TotalSeconds, r.TokensPerSecond, cost);
    usage.Add(row);
    return row;
}

// Reads a flat JSON object into field -> text. Numbers keep their raw text (so 1250.50 stays "1250.50").
static Dictionary<string, string?> ParseFlatJson(string json)
{
    using var doc = JsonDocument.Parse(json);
    if (doc.RootElement.ValueKind != JsonValueKind.Object)
        throw new JsonException("Expected a JSON object.");
    var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
    foreach (var p in doc.RootElement.EnumerateObject())
    {
        result[p.Name] = p.Value.ValueKind switch
        {
            JsonValueKind.String => p.Value.GetString(),
            JsonValueKind.Number => p.Value.GetRawText(),
            _ => null, // null, objects, arrays, booleans: treat as "no value"
        };
    }
    return result;
}

// A value is valid only if it literally appears in the source text.
// Small tolerance: ignore case, surrounding spaces and thousands separators (1,250.50 == 1250.50).
static bool ExistsInSource(string value, string source)
{
    static string Norm(string s) => s.Replace(",", "").Trim();
    return Norm(source).Contains(Norm(value), StringComparison.OrdinalIgnoreCase);
}

double GetArg(string name, double fallback) =>
    double.TryParse(GetArgText(name, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;

string GetArgText(string name, string fallback)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
}

record UsageRow(DateTime TimestampUtc, string User, string Call, string Model, int PromptTokens, int OutputTokens,
    double TotalSeconds, double TokensPerSecond, double CostUsd);

static class SampleText
{
    // Invented meeting notes for an invented company.
    public static readonly string[] Paragraphs =
    [
        "Blue Heron Logistics held its weekly operations meeting on Monday. The warehouse team reported that the new shelving in aisle four is finished and that picking times dropped by about eight percent during the first week. Two forklifts are still waiting for replacement batteries, so the night shift is sharing one machine. The team asked for a clear date for the battery delivery because the busy season starts next month.",
        "The customer service lead presented the complaint numbers for the last thirty days. There were forty-two complaints in total, most of them about late deliveries to the northern region after the road closure. Average first response time was three hours, which is inside the target of four hours. She proposed a short template for apology emails so that agents stop writing every reply from scratch.",
        "Finance explained that fuel costs were eleven percent above the budget, mainly because of longer detour routes. To balance this, the team suggested grouping small orders for the northern region into two delivery days per week instead of five. Sales was worried that some customers would not accept slower delivery, and asked for a list of the customers affected before any decision is made.",
        "The IT team gave an update on the tracking software. The mobile scanner app now works offline and synchronises when the truck returns to an area with signal. A bug that printed duplicate labels was fixed on Thursday. The next release will add a simple dashboard that shows late shipments by region, and the team needs three volunteers from the warehouse to test it for one week.",
        "Human resources reminded everyone that the safety training must be completed before the end of the month. So far sixty percent of warehouse staff have finished it. New starters will get the training on their first day from now on. There was also a short discussion about the summer schedule, and managers were asked to collect holiday requests early to avoid gaps in the night shift.",
        "At the end of the meeting the operations manager listed the actions. The warehouse team will confirm the battery delivery date by Wednesday. Customer service will draft the apology template. Finance and sales will prepare the list of affected northern customers together. IT will send the invitation for the dashboard test. The next meeting is planned for the following Monday at nine in the morning.",
    ];

    public const string InvoiceA = """
        Quill Stationery - Tax Invoice
        Invoice No: INV-2040
        Invoice date: 14 March 2025
        Bill to: Blue Heron Logistics, Cedar Street office
        Items: printer paper (40 boxes), toner cartridges (6 units)
        Total amount due: 1,250.50 USD
        Payment terms: 30 days
        """;

    // No date anywhere in this text: a correct extraction returns null for "date".
    public const string InvoiceB = """
        Maple Facility Care
        Invoice number MFC-0117 for cleaning services at the Cedar Street office.
        One extra deep-cleaning visit is included.
        Amount payable: 1,070.00 USD. Please pay within 30 days of receipt.
        """;
}
