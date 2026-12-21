// Exercise 04 - retrieval evaluation: chunk size x retrieval method, measured with recall@k on a golden set.
// No LLM answer generation here: the question is only "did we retrieve the right document?".
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Lab.Ex04;
using Lab.Shared;

Console.OutputEncoding = Encoding.UTF8;
var inv = CultureInfo.InvariantCulture;

int[] chunkSizes = [300, 800, 1200];
const int Overlap = 100;
int[] ks = [1, 3, 5];
bool useEmbeddings = !args.Contains("--no-embed"); // embeddings are optional
const string EmbedModel = OllamaApi.DefaultEmbedModel;

var docs = Corpus.Documents;
var golden = Corpus.Golden;
Console.WriteLine($"Documents: {docs.Count} ({docs.Count(d => d.Lang == "ar")} Arabic), average length {docs.Average(d => d.Text.Length):0} chars. Questions: {golden.Count}.");

using var ollama = new OllamaApi(timeout: TimeSpan.FromMinutes(10));
float[][]? queryVectors = null;
if (useEmbeddings)
{
    try
    {
        queryVectors = await ollama.EmbedAsync(golden.Select(g => g.Question).ToList(), EmbedModel);
        Console.WriteLine($"Embeddings: {EmbedModel} via {ollama.BaseUrl}/api/embed, {queryVectors[0].Length} dimensions.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Embeddings unavailable ({ex.Message}). Continuing with BM25 only.");
        useEmbeddings = false;
    }
}
else
{
    Console.WriteLine("Embeddings skipped (--no-embed). BM25 only.");
}
Console.WriteLine();

var results = new List<Result>();
foreach (int size in chunkSizes)
{
    var chunks = docs.SelectMany(d => Chunker.Split(d, size, Overlap)).ToList();

    var sw = Stopwatch.StartNew();
    var bm25 = new Bm25Index(chunks);
    var bm25Scores = golden.Select(g => bm25.Score(g.Question)).ToList();
    double bm25Seconds = sw.Elapsed.TotalSeconds;
    results.Add(Evaluate(size, "BM25", chunks, bm25Scores, bm25Seconds));

    if (!useEmbeddings) continue;

    sw.Restart();
    var chunkVectors = new List<float[]>();
    foreach (var batch in chunks.Select(c => c.Text).Chunk(16)) // small batches: gentle on memory
        chunkVectors.AddRange(await ollama.EmbedAsync(batch, EmbedModel));
    var embScores = queryVectors!.Select(q => chunkVectors.Select(c => VectorMath.Cosine(q, c)).ToArray()).ToList();
    double embSeconds = sw.Elapsed.TotalSeconds;
    results.Add(Evaluate(size, "Embeddings", chunks, embScores, embSeconds));

    // Hybrid: bring both score lists to 0..1 per question, then 0.5 * BM25 + 0.5 * embeddings.
    var hybridScores = bm25Scores.Zip(embScores, (b, e) =>
    {
        var bn = VectorMath.MinMax(b);
        var en = VectorMath.MinMax(e);
        return bn.Zip(en, (x, y) => 0.5 * x + 0.5 * y).ToArray();
    }).ToList();
    results.Add(Evaluate(size, "Hybrid 0.5/0.5", chunks, hybridScores, bm25Seconds + embSeconds));
}

if (useEmbeddings) await ollama.UnloadAsync(EmbedModel);

// ---- summary table (markdown, so it can be pasted into the README) ---------------------------
Console.WriteLine("| Chunk size | Method | Chunks | recall@1 | recall@3 | recall@5 | Index + query time |");
Console.WriteLine("|-----------:|--------|-------:|---------:|---------:|---------:|-------------------:|");
foreach (var r in results)
    Console.WriteLine($"| {r.ChunkSize} | {r.Method} | {r.ChunkCount} | {Pct(r.Recall[1])} | {Pct(r.Recall[3])} | {Pct(r.Recall[5])} | {r.Seconds.ToString("0.00", inv)} s |");
Console.WriteLine();

// ---- detail: rank of the correct document for every question ---------------------------------
Console.WriteLine("Rank of the correct document per question (1 = best, '-' = not in the top 5):");
Console.WriteLine();
var header = string.Join(" | ", results.Select(r => $"{Short(r.Method)}{r.ChunkSize}"));
Console.WriteLine($"| Q | Doc | {header} | Question |");
Console.WriteLine($"|--:|-----|{string.Concat(results.Select(_ => "--:|"))}----------|");
for (int q = 0; q < golden.Count; q++)
{
    var ranks = string.Join(" | ", results.Select(r => r.Ranks[q] <= 5 ? r.Ranks[q].ToString() : "-"));
    Console.WriteLine($"| {q + 1} | {golden[q].DocId} | {ranks} | {golden[q].Question} |");
}
return;

// Ranks documents by their best chunk and measures where the correct document lands.
Result Evaluate(int size, string method, List<Chunk> chunks, List<double[]> scoresPerQuestion, double seconds)
{
    var ranks = new int[golden.Count];
    for (int q = 0; q < golden.Count; q++)
    {
        var scores = scoresPerQuestion[q];
        var rankedDocs = chunks
            .Select((c, i) => (c.DocId, Score: scores[i]))
            .GroupBy(x => x.DocId)
            .Select(g => (DocId: g.Key, Score: g.Max(x => x.Score)))
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.DocId, StringComparer.Ordinal)
            .ToList();
        int position = rankedDocs.FindIndex(x => x.DocId == golden[q].DocId);
        // A document with score 0 was not really retrieved (BM25 found no shared term).
        ranks[q] = position >= 0 && rankedDocs[position].Score > 0 ? position + 1 : int.MaxValue;
    }
    var recall = ks.ToDictionary(k => k, k => ranks.Count(r => r <= k) / (double)golden.Count);
    return new Result(size, method, chunks.Count, recall, ranks, seconds);
}

string Pct(double v) => (v * 100).ToString("0.0", inv) + "%";
static string Short(string method) => method.StartsWith("BM25") ? "BM25-" : method.StartsWith("Emb") ? "Emb-" : "Hyb-";

record Result(int ChunkSize, string Method, int ChunkCount, Dictionary<int, double> Recall, int[] Ranks, double Seconds);
