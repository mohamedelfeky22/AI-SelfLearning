using System.Text;

namespace Lab.Ex04;

public sealed record Chunk(string DocId, int Index, string Text);

public static class Chunker
{
    /// <summary>Fixed-size character windows. Each window starts (size - overlap) characters after the previous one.</summary>
    public static List<Chunk> Split(Doc doc, int size, int overlap)
    {
        var chunks = new List<Chunk>();
        int step = size - overlap;
        for (int start = 0, i = 0; start < doc.Text.Length; start += step, i++)
        {
            int length = Math.Min(size, doc.Text.Length - start);
            chunks.Add(new Chunk(doc.Id, i, doc.Text.Substring(start, length)));
            if (start + length >= doc.Text.Length) break; // the last window reached the end
        }
        return chunks;
    }
}

/// <summary>Turns text into search terms for BM25. Deliberately simple, with light Arabic handling.</summary>
public static class Tokenizer
{
    private static readonly HashSet<string> StopWords = new(
        new[]
        {
            // English
            "the", "a", "an", "of", "to", "in", "on", "for", "and", "or", "is", "are", "be", "by", "at", "with", "from",
            "this", "that", "it", "as", "what", "which", "how", "who", "does", "do", "did", "will", "was", "were", "must", "much", "many",
            // Arabic
            "في", "من", "على", "إلى", "عن", "ما", "هي", "هو", "هل", "كم", "مع", "هذا", "هذه", "أو", "أن", "إذا", "التي", "الذي", "كل", "قد", "لا",
        }.Select(Normalize));

    public static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();
        foreach (char c in Normalize(text) + " ")
        {
            if (char.IsLetterOrDigit(c))
            {
                current.Append(c);
                continue;
            }
            if (current.Length > 0)
            {
                var token = current.ToString();
                current.Clear();
                if (StopWords.Contains(token)) continue;
                token = StripArabicPrefix(token);
                if (token.Length >= 2 && !StopWords.Contains(token)) tokens.Add(token);
            }
        }
        return tokens;
    }

    // Lower-case; for Arabic remove diacritics and unify letter variants (أ إ آ -> ا, ى -> ي, ة -> ه).
    private static string Normalize(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char c in text.ToLowerInvariant())
        {
            if (c is >= '\u064B' and <= '\u0652' or '\u0640') continue; // tashkeel and tatweel
            sb.Append(c switch
            {
                'أ' or 'إ' or 'آ' => 'ا',
                'ى' => 'ي',
                'ة' => 'ه',
                _ => c,
            });
        }
        return sb.ToString();
    }

    // "الفاتورة", "والفاتورة", "للفاتورة" -> "فاتوره". No real stemming, only the definite article.
    private static string StripArabicPrefix(string token)
    {
        if (token[0] < '\u0600' || token[0] > '\u06FF') return token;
        foreach (var prefix in new[] { "وال", "بال", "كال", "فال" })
            if (token.Length >= 6 && token.StartsWith(prefix, StringComparison.Ordinal)) return token[3..];
        if (token.Length >= 5 && token.StartsWith("لل", StringComparison.Ordinal)) return token[2..];
        if (token.Length >= 5 && token.StartsWith("ال", StringComparison.Ordinal)) return token[2..];
        return token;
    }
}

/// <summary>Okapi BM25 written by hand over a list of chunks.</summary>
public sealed class Bm25Index
{
    private const double K1 = 1.2;  // how fast repeated terms stop adding score
    private const double B = 0.75;  // how strongly long chunks are penalised

    private readonly List<Dictionary<string, int>> _termCounts = [];
    private readonly List<int> _lengths = [];
    private readonly Dictionary<string, int> _docFrequency = [];
    private readonly double _averageLength;

    public Bm25Index(IReadOnlyList<Chunk> chunks)
    {
        foreach (var chunk in chunks)
        {
            var tokens = Tokenizer.Tokenize(chunk.Text);
            var counts = new Dictionary<string, int>();
            foreach (var t in tokens) counts[t] = counts.GetValueOrDefault(t) + 1;
            _termCounts.Add(counts);
            _lengths.Add(tokens.Count);
            foreach (var term in counts.Keys) _docFrequency[term] = _docFrequency.GetValueOrDefault(term) + 1;
        }
        _averageLength = _lengths.Count == 0 ? 0 : _lengths.Average();
    }

    /// <summary>One BM25 score per chunk for the query.</summary>
    public double[] Score(string query)
    {
        var scores = new double[_termCounts.Count];
        int n = _termCounts.Count;
        foreach (var term in Tokenizer.Tokenize(query).Distinct())
        {
            if (!_docFrequency.TryGetValue(term, out int df)) continue;
            double idf = Math.Log(1 + (n - df + 0.5) / (df + 0.5)); // rare terms count more
            for (int i = 0; i < n; i++)
            {
                if (!_termCounts[i].TryGetValue(term, out int tf)) continue;
                double lengthNorm = 1 - B + B * _lengths[i] / _averageLength;
                scores[i] += idf * tf * (K1 + 1) / (tf + K1 * lengthNorm);
            }
        }
        return scores;
    }
}

public static class VectorMath
{
    public static double Cosine(float[] a, float[] b)
    {
        double dot = 0, na = 0, nb = 0;
        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            na += a[i] * a[i];
            nb += b[i] * b[i];
        }
        return na == 0 || nb == 0 ? 0 : dot / (Math.Sqrt(na) * Math.Sqrt(nb));
    }

    /// <summary>Scales scores to 0..1 so BM25 scores and cosine similarities can be mixed.</summary>
    public static double[] MinMax(double[] scores)
    {
        double min = scores.Min(), max = scores.Max();
        return max - min < 1e-12 ? new double[scores.Length] : scores.Select(s => (s - min) / (max - min)).ToArray();
    }
}
