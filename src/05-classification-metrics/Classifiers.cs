using System.Text;

namespace Lab.Ex05;

public static class TextTools
{
    // Lower-case; Arabic: drop diacritics, unify alef / ya / ta marbuta. Same idea as exercise 04.
    public static string Normalize(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char c in text.ToLowerInvariant())
        {
            if (c is >= '\u064B' and <= '\u0652' or '\u0640') continue;
            sb.Append(c switch { 'أ' or 'إ' or 'آ' => 'ا', 'ى' => 'ي', 'ة' => 'ه', _ => c });
        }
        return sb.ToString();
    }

    public static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();
        foreach (char c in Normalize(text) + " ")
        {
            if (char.IsLetterOrDigit(c)) { current.Append(c); continue; }
            if (current.Length == 0) continue;
            var token = current.ToString();
            current.Clear();
            if (token.Length >= 5 && token.StartsWith("ال", StringComparison.Ordinal)) token = token[2..];
            if (token.Length >= 2) tokens.Add(token);
        }
        return tokens;
    }
}

/// <summary>Baseline 1: a fixed list of "angry" words. Complaint if any of them appears.</summary>
public static class KeywordClassifier
{
    private static readonly string[] Keywords = new[]
    {
        "late", "broken", "damaged", "disappointed", "refund", "problem", "complain", "wrong", "terrible", "unacceptable", "never", "still",
        "متأخر", "تأخير", "مكسور", "تالف", "مستاء", "استرداد", "مشكلة", "شكوى", "خطأ", "سيء", "سوء", "لم",
    }.Select(TextTools.Normalize).ToArray();

    public static bool IsComplaint(string text)
    {
        var tokens = TextTools.Tokenize(text);
        // whole-word match for short words, prefix match otherwise ("complain" also catches "complaint")
        return tokens.Any(t => Keywords.Any(k => k.Length <= 3 ? t == k : t.StartsWith(k, StringComparison.Ordinal)));
    }
}

/// <summary>Baseline 2: multinomial Naive Bayes with add-one (Laplace) smoothing, written by hand.</summary>
public sealed class NaiveBayes
{
    private readonly Dictionary<string, int>[] _wordCounts = [[], []]; // [0] = not complaint, [1] = complaint
    private readonly int[] _totalWords = new int[2];
    private readonly int[] _docCounts = new int[2];
    private readonly HashSet<string> _vocabulary = [];

    public void Train(IEnumerable<Sample> samples)
    {
        foreach (var s in samples)
        {
            int c = s.IsComplaint ? 1 : 0;
            _docCounts[c]++;
            foreach (var token in TextTools.Tokenize(s.Text))
            {
                _wordCounts[c][token] = _wordCounts[c].GetValueOrDefault(token) + 1;
                _totalWords[c]++;
                _vocabulary.Add(token);
            }
        }
    }

    public bool IsComplaint(string text)
    {
        var tokens = TextTools.Tokenize(text);
        var logProb = new double[2];
        for (int c = 0; c < 2; c++)
        {
            // log P(class) + sum of log P(word | class); logs avoid multiplying many tiny numbers
            logProb[c] = Math.Log((double)_docCounts[c] / _docCounts.Sum());
            foreach (var token in tokens)
            {
                if (!_vocabulary.Contains(token)) continue; // word never seen in training: no information
                logProb[c] += Math.Log((_wordCounts[c].GetValueOrDefault(token) + 1.0) / (_totalWords[c] + _vocabulary.Count));
            }
        }
        return logProb[1] > logProb[0];
    }
}

/// <summary>Counts for a binary classifier where "complaint" is the positive class.</summary>
public sealed class Metrics
{
    public int TP, FP, FN, TN;

    public void Add(bool actual, bool predicted)
    {
        if (actual && predicted) TP++;
        else if (!actual && predicted) FP++;
        else if (actual && !predicted) FN++;
        else TN++;
    }

    public double Accuracy => (double)(TP + TN) / (TP + FP + FN + TN);
    public double Precision => TP + FP == 0 ? 0 : (double)TP / (TP + FP); // of the predicted complaints, how many are real
    public double Recall => TP + FN == 0 ? 0 : (double)TP / (TP + FN);    // of the real complaints, how many were found
    public double F1 => Precision + Recall == 0 ? 0 : 2 * Precision * Recall / (Precision + Recall);
}
