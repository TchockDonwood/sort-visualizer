using SortVisualizer.Api.Models;
using System.Text.RegularExpressions;

namespace SortVisualizer.Api.Services;

public class WordSortService
{
    private List<TraceStep> _steps = new();
    private string[] _words = System.Array.Empty<string>();
    private int[] _ids = System.Array.Empty<int>();
    private Pointer[] _pointers = Array.Empty<Pointer>();

    public TraceResponse Run(string algorithm, string text)
    {
        var key = algorithm.ToLowerInvariant();
        var meta = CodeCatalog.Words.GetValueOrDefault(key)
                   ?? throw new ArgumentException($"Неизвестный алгоритм: {algorithm}");

        var raw = Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{N}]+")
                       .Select(m => m.Value).ToList();
        if (raw.Count == 0) throw new ArgumentException("В тексте не найдено ни одного слова.");
        if (raw.Count > 60) raw = raw.Take(60).ToList();

        _steps = new();
        _words = raw.ToArray();
        _ids = Enumerable.Range(0, _words.Length).ToArray();

        Add("init", $"Текст разбит на {_words.Length} слов(а).", 1);

        if (key == "quick") QuickSort(0, _words.Length - 1);
        else if (key == "radix") RadixSort(0, 0, _words.Length - 1);
        else throw new ArgumentException($"Неизвестный алгоритм: {algorithm}");

        Add("done", "Слова отсортированы в лексикографическом порядке.", meta.DoneLine);

        var stats = _words.GroupBy(w => w)
                          .Select(g => new WordStat(g.Key, g.Count()))
                          .OrderByDescending(s => s.Count)
                          .ThenBy(s => s.Word, StringComparer.CurrentCulture)
                          .ToList();

        return new TraceResponse { Steps = _steps, Code = meta.Code, AlgorithmTitle = meta.Title, Result = stats };
    }

    private void QuickSort(int left, int right)
    {
        if (left >= right) return;

        int pivotIndex = Partition(left, right);

        QuickSort(left, pivotIndex);
        QuickSort(pivotIndex + 1, right);
    }

    private int Partition(int left, int right)
    {
        int mid = left + (right - left) / 2;
        string pivot = _words[mid];

        // Указатель pivot
        _pointers = new[] { new Pointer("pivot", mid) };
        Add("pivot", $"Опорное слово: «{pivot}».", 18, mid);

        int i = left - 1;
        int j = right + 1;

        while (true)
        {
            do
            {
                i++;
                // Показываем i, pivot и j (если j еще в пределах массива)
                _pointers = new[] {
                    new Pointer("i", i),
                    new Pointer("j", Math.Clamp(j, 0, _words.Length - 1)),
                    new Pointer("pivot", mid)
                };
                Add("compare", $"Сравниваем «{_words[i]}» и pivot «{pivot}».", 25, i, mid);
            } while (string.CompareOrdinal(_words[i], pivot) < 0);

            do
            {
                j--;
                _pointers = new[] {
                    new Pointer("i", Math.Clamp(i, 0, _words.Length - 1)),
                    new Pointer("j", j),
                    new Pointer("pivot", mid)
                };
                Add("compare", $"Сравниваем «{_words[j]}» и pivot «{pivot}».", 27, j, mid);
            } while (string.CompareOrdinal(_words[j], pivot) > 0);

            if (i >= j)
            {
                _pointers = Array.Empty<Pointer>(); // Убираем указатели
                Add("return", $"i={i} ≥ j={j} → Partition возвращает j={j}.", 29);
                return j;
            }

            _pointers = new[] {
                new Pointer("i", i),
                new Pointer("j", j),
                new Pointer("pivot", mid)
            };
            Add("swap", $"Обмен: «{_words[i]}» ↔ «{_words[j]}».", 32, i, j);
            Swap(i, j);
            Add("swap", "После обмена.", 32, i, j);
        }
    }

    private void RadixSort(int depth, int lo, int hi)
    {
        if (hi <= lo) return;

        var buckets = new SortedDictionary<char, List<int>>();
        for (int i = lo; i <= hi; i++)
        {
            char c = depth < _words[i].Length ? _words[i][depth] : '\0';
            if (!buckets.TryGetValue(c, out var list)) buckets[c] = list = new List<int>();

            // ИСПОЛЬЗУЕМ ИНДЕКС (i), как и раньше! Иначе сломается алгоритм.
            list.Add(i);

            // А для визуализации (snapshot) передаем уникальные ID слов:
            var snapshot = buckets
                .Select(kv => new WordBucket(kv.Key, kv.Value.Select(idx => _ids[idx]).ToArray()))
                .ToArray();

            Add("distribute",
                $"«{_words[i]}» → корзина '{c}' (символ №{depth + 1}).",
                9, new[] { i }, depth, c, snapshot, "distribute");
        }

        var order = new List<int>();
        foreach (var kv in buckets) order.AddRange(kv.Value);

        var newWords = new string[order.Count];
        var newIds = new int[order.Count];
        for (int i = 0; i < order.Count; i++)
        {
            // Теперь order содержит ИНДЕКСЫ, а значит _words[order[i]] найдет правильное слово
            newWords[i] = _words[order[i]];
            newIds[i] = _ids[order[i]];
        }
        for (int i = 0; i < order.Count; i++)
        {
            _words[lo + i] = newWords[i];
            _ids[lo + i] = newIds[i];
        }

        Add("collect",
            "Собираем корзины в порядке букв обратно в массив.",
            16,
            Enumerable.Range(lo, order.Count).ToArray(),
            depth, null, null, "collect");

        int start = lo;
        foreach (var kv in buckets)
        {
            if (kv.Key != '\0' && kv.Value.Count > 1)
                RadixSort(depth + 1, start, start + kv.Value.Count - 1);
            start += kv.Value.Count;
        }
    }

    private void Swap(int a, int b)
    {
        (_words[a], _words[b]) = (_words[b], _words[a]);
        (_ids[a], _ids[b]) = (_ids[b], _ids[a]);
    }

    private void Add(string action, string text, int line, params int[] hl) =>
        _steps.Add(new TraceStep(_steps.Count + 1, action, text, line,
            new WordState("words", (string[])_words.Clone(), (int[])_ids.Clone(), hl, Pointers: _pointers)));

    private void Add(string action, string text, int line, int[] hl,
                 int depth = 0, char? curChar = null,
                 WordBucket[]? buckets = null, string? phase = null) =>
    _steps.Add(new TraceStep(_steps.Count + 1, action, text, line,
        new WordState("words",
            (string[])_words.Clone(),
            (int[])_ids.Clone(),
            hl, depth, curChar, buckets, phase)));
}