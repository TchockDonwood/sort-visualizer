using SortVisualizer.Api.Models;

namespace SortVisualizer.Api.Services;

public class ExternalSortService
{
    private List<TraceStep> _steps = new();
    private string[][] _rows = System.Array.Empty<string[]>();
    private string[] _columns = System.Array.Empty<string>();
    private int _key;
    private List<DiskFile> _disk = new();
    private List<MemoryBuffer> _mem = new();
    private List<int> _out = new();
    private List<int[]> outRuns = new();

    public TraceResponse Run(string algorithm, StoredFile file, int keyIndex)
    {
        var key = algorithm.ToLowerInvariant();
        var meta = CodeCatalog.External.GetValueOrDefault(key)
                   ?? throw new ArgumentException($"Неизвестный алгоритм: {algorithm}");

        _steps = new();
        _rows = file.Rows.ToArray();
        _columns = file.Columns;
        _key = Math.Clamp(keyIndex, 0, Math.Max(0, _columns.Length - 1));
        _disk = new(); _mem = new(); _out = new();

        var all = Enumerable.Range(0, _rows.Length).ToArray();
        _disk.Add(new DiskFile(file.Name, all));
        Add("init", $"Файл «{file.Name}»: {_rows.Length} строк, {_columns.Length} колонок. Ключ сортировки: «{_columns[_key]}».", 1);

        int[] sorted = key switch
        {
            "direct" => DirectMerge(all),
            "natural" => NaturalMerge(all),
            "multiway" => Multiway(all),
            _ => throw new ArgumentException($"Неизвестный алгоритм: {algorithm}")
        };

        _disk = new();
        _mem = new();
        _out = sorted.ToList();
        Add("done", "Все сегменты слиты. Отсортированный файл готов к скачиванию.", meta.DoneLine);

        var resultRows = sorted.Select(i => _rows[i]).ToArray();
        return new TraceResponse
        {
            Steps = _steps,
            Code = meta.Code,
            AlgorithmTitle = meta.Title,
            Result = resultRows
        };
    }

    // ---------- ПРЯМОЕ СЛИЯНИЕ ----------
    private int[] DirectMerge(int[] all)
    {
        var fileA = all.ToList();
        var fileB = new List<int>();
        var fileC = new List<int>();
        int n = all.Length;
        int k = 1;
        int pass = 1;

        while (k < n)
        {
            // ── ФАЗА 1: Распределение ──
            fileB.Clear();
            fileC.Clear();
            for (int i = 0; i < fileA.Count; i += k)
            {
                var chunk = fileA.Skip(i).Take(k).ToList();
                if ((i / k) % 2 == 0) fileB.AddRange(chunk);
                else fileC.AddRange(chunk);
            }

            _disk = new List<DiskFile>
            {
                new DiskFile("Файл A (входной)", fileA.ToArray()),
                new DiskFile("Файл B (блоки 1, 3...)", fileB.ToArray()),
                new DiskFile("Файл C (блоки 2, 4...)", fileC.ToArray())
            };
            _mem = new List<MemoryBuffer>();
            _out = new List<int>();

            // Строка 9: Distribute(fileA, fileB, fileC, k);
            Add("distribute", $"Проход {pass}: Распределение блоков по {k} эл. из A в B и C.", 9);

            // ── ФАЗА 2: Слияние ──
            fileA.Clear();
            int bIdx = 0, cIdx = 0;
            bool hasMoreB = bIdx < fileB.Count;
            bool hasMoreC = cIdx < fileC.Count;

            while (hasMoreB || hasMoreC)
            {
                var chunkB = hasMoreB ? fileB.Skip(bIdx).Take(k).ToList() : new List<int>();
                var chunkC = hasMoreC ? fileC.Skip(cIdx).Take(k).ToList() : new List<int>();

                _mem = new List<MemoryBuffer>
                {
                    new MemoryBuffer("Из B", chunkB.ToArray()),
                    new MemoryBuffer("Из C", chunkC.ToArray())
                };

                var mergedChunk = new List<int>();
                int i = 0, j = 0;

                while (i < chunkB.Count && j < chunkC.Count)
                {
                    string keyB = Key(chunkB[i]);
                    string keyC = Key(chunkC[j]);

                    if (CompareKeys(keyB, keyC) <= 0)
                    {
                        mergedChunk.Add(chunkB[i]); _out.Add(chunkB[i]);
                        // Строка 53. Передаем chunkB[i] и chunkC[j] для подсветки!
                        Add("compare", $"Сравниваем «{keyB}» (B) и «{keyC}» (C). Из B идёт первым.", 53, chunkB[i], chunkC[j]);
                        i++;
                    }
                    else
                    {
                        mergedChunk.Add(chunkC[j]); _out.Add(chunkC[j]);
                        // Строка 53. Передаем chunkB[i] и chunkC[j] для подсветки!
                        Add("compare", $"Сравниваем «{keyB}» (B) и «{keyC}» (C). Из C идёт первым.", 53, chunkB[i], chunkC[j]);
                        j++;
                    }
                }
                // Строка 62. Подсвечиваем остаток из B
                while (i < chunkB.Count) { mergedChunk.Add(chunkB[i]); _out.Add(chunkB[i]); Add("write", "Дописываем остаток из B.", 62, chunkB[i]); i++; }
                // Строка 63. Подсвечиваем остаток из C
                while (j < chunkC.Count) { mergedChunk.Add(chunkC[j]); _out.Add(chunkC[j]); Add("write", "Дописываем остаток из C.", 63, chunkC[j]); j++; }

                fileA.AddRange(mergedChunk);
                bIdx += k;
                cIdx += k;
                hasMoreB = bIdx < fileB.Count;
                hasMoreC = cIdx < fileC.Count;

                _disk = new List<DiskFile>
                {
                    new DiskFile($"Файл A (результат)", fileA.ToArray()),
                    new DiskFile("Файл B (остаток)", fileB.Skip(bIdx).ToArray()),
                    new DiskFile("Файл C (остаток)", fileC.Skip(cIdx).ToArray())
                };
            }

            _disk = new List<DiskFile>
            {
                new DiskFile($"Файл A (проход {pass})", fileA.ToArray()),
                new DiskFile("Файл B (пуст)", Array.Empty<int>()),
                new DiskFile("Файл C (пуст)", Array.Empty<int>())
            };
            _mem = new List<MemoryBuffer>();

            // Строка 14: k *= 2;
            Add("pass", $"Проход {pass} завершён. Блоки по {k} слиты в файл A.", 14);
            k *= 2;
            pass++;
        }

        return fileA.ToArray();
    }

    // ---------- ЕСТЕСТВЕННОЕ СЛИЯНИЕ ----------
    private int[] NaturalMerge(int[] all)
    {
        var fileA = all.ToList();
        int pass = 1;
        var outRuns = new List<int[]>();

        while (true)
        {
            var runs = new List<int[]>();
            var cur = new List<int> { fileA[0] };
            for (int i = 1; i < fileA.Count; i++)
            {
                if (CompareKeys(Key(fileA[i]), Key(fileA[i - 1])) >= 0) cur.Add(fileA[i]);
                else { runs.Add(cur.ToArray()); cur = new List<int> { fileA[i] }; }
            }
            runs.Add(cur.ToArray());

            if (runs.Count <= 1) break;

            _disk = new List<DiskFile> { new DiskFile("Файл A (входной)", fileA.ToArray(), runs.ToArray(), Enumerable.Range(0, runs.Count).ToArray()) };
            _mem = new List<MemoryBuffer>();
            _out = new List<int>();
            outRuns.Clear();
            Add("split", $"Файл A разбит на {runs.Count} серий.", 4);

            // Сохраняем оригинальные индексы серий
            var indexedRuns = runs.Select((r, i) => new { Run = r, Index = i }).ToList();
            var bRuns = indexedRuns.Where(x => x.Index % 2 == 0).ToList();
            var cRuns = indexedRuns.Where(x => x.Index % 2 == 1).ToList();

            var fileB = bRuns.SelectMany(x => x.Run).ToList();
            var fileC = cRuns.SelectMany(x => x.Run).ToList();

            _disk = new List<DiskFile>
            {
                new DiskFile("Файл A (входной)", fileA.ToArray(), runs.ToArray(), Enumerable.Range(0, runs.Count).ToArray()),
                new DiskFile("Файл B", fileB.ToArray(), bRuns.Select(x => x.Run).ToArray(), bRuns.Select(x => x.Index).ToArray()),
                new DiskFile("Файл C", fileC.ToArray(), cRuns.Select(x => x.Run).ToArray(), cRuns.Select(x => x.Index).ToArray())
            };
            Add("distribute", $"Распределение {runs.Count} серий из A в B и C.", 9);

            fileA.Clear();
            int bIdx = 0, cIdx = 0;
            int maxRuns = Math.Max(bRuns.Count, cRuns.Count);

            for (int r = 0; r < maxRuns; r++)
            {
                var runB = r < bRuns.Count ? bRuns[r].Run : null;
                var runC = r < cRuns.Count ? cRuns[r].Run : null;
                var idxB = r < bRuns.Count ? bRuns[r].Index : -1;
                var idxC = r < cRuns.Count ? cRuns[r].Index : -1;

                _mem = new List<MemoryBuffer>();
                if (runB != null) _mem.Add(new MemoryBuffer($"Серия {idxB + 1} (B)", runB, new[] { runB }, new[] { idxB }));
                if (runC != null) _mem.Add(new MemoryBuffer($"Серия {idxC + 1} (C)", runC, new[] { runC }, new[] { idxC }));

                var merged = new List<int>();
                int i = 0, j = 0;

                while (runB != null && runC != null && i < runB.Length && j < runC.Length)
                {
                    string keyB = Key(runB[i]);
                    string keyC = Key(runC[j]);

                    if (CompareKeys(keyB, keyC) <= 0)
                    {
                        merged.Add(runB[i]); _out.Add(runB[i]);
                        Add("compare", $"Сравниваем «{keyB}» (B) и «{keyC}» (C). Из B идёт первым.", 35, runB[i], runC[j]);
                        i++;
                    }
                    else
                    {
                        merged.Add(runC[j]); _out.Add(runC[j]);
                        Add("compare", $"Сравниваем «{keyB}» (B) и «{keyC}» (C). Из C идёт первым.", 35, runB[i], runC[j]);
                        j++;
                    }
                }

                if (runB != null)
                    while (i < runB.Length) { merged.Add(runB[i]); _out.Add(runB[i]); Add("write", "Остаток серии из B.", 44, runB[i]); i++; }
                if (runC != null)
                    while (j < runC.Length) { merged.Add(runC[j]); _out.Add(runC[j]); Add("write", "Остаток серии из C.", 45, runC[j]); j++; }

                fileA.AddRange(merged);
                outRuns.Add(merged.ToArray());

                bIdx += runB?.Length ?? 0;
                cIdx += runC?.Length ?? 0;

                _disk = new List<DiskFile>
                {
                    new DiskFile("Файл A (результат)", fileA.ToArray(), outRuns.ToArray(), Enumerable.Range(0, outRuns.Count).ToArray()),
                    new DiskFile("Файл B (остаток)", fileB.Skip(bIdx).ToArray(), bRuns.Skip(r + 1).Select(x => x.Run).ToArray(), bRuns.Skip(r + 1).Select(x => x.Index).ToArray()),
                    new DiskFile("Файл C (остаток)", fileC.Skip(cIdx).ToArray(), cRuns.Skip(r + 1).Select(x => x.Run).ToArray(), cRuns.Skip(r + 1).Select(x => x.Index).ToArray())
                };
            }

            _disk = new List<DiskFile> { new DiskFile($"Файл A (проход {pass})", fileA.ToArray(), runs.ToArray(), Enumerable.Range(0, runs.Count).ToArray()) };
            _mem = new List<MemoryBuffer>();
            Add("pass", $"Проход {pass} завершён.", 13);
            pass++;
        }
        return fileA.ToArray();
    }

    // ---------- МНОГОПУТЕВОЕ СЛИЯНИЕ ----------
    private int[] Multiway(int[] all)
    {
        int K = 3;
        var runs = new List<int[]>();
        var cur = new List<int> { all[0] };
        for (int i = 1; i < all.Length; i++)
        {
            if (CompareKeys(Key(all[i]), Key(all[i - 1])) >= 0) cur.Add(all[i]);
            else { runs.Add(cur.ToArray()); cur = new List<int> { all[i] }; }
        }
        runs.Add(cur.ToArray());

        _disk = new List<DiskFile> { new DiskFile("Файл A (входной)", all, runs.ToArray(), Enumerable.Range(0, runs.Count).ToArray()) };
        Add("split", $"Файл A разбит на {runs.Count} естественных серий.", 4);

        int pass = 1;
        bool toB = true;
        var outRuns = new List<int[]>();

        while (runs.Count > 1)
        {
            string prefix = toB ? "B" : "C";
            var buckets = new List<(int Index, int[] Run)>[K];
            for (int i = 0; i < K; i++) buckets[i] = new List<(int, int[])>();

            for (int i = 0; i < runs.Count; i++)
                buckets[i % K].Add((i, runs[i]));

            var diskFiles = new List<DiskFile> { new DiskFile("Файл A (входной)", all, runs.ToArray(), Enumerable.Range(0, runs.Count).ToArray()) };
            for (int i = 0; i < K; i++)
            {
                if (buckets[i].Count > 0)
                {
                    var flat = buckets[i].SelectMany(x => x.Run).ToArray();
                    diskFiles.Add(new DiskFile($"{prefix}{i + 1}", flat, buckets[i].Select(x => x.Run).ToArray(), buckets[i].Select(x => x.Index).ToArray()));
                }
            }

            _disk = diskFiles;
            _mem = new List<MemoryBuffer>();
            _out = new List<int>();
            outRuns.Clear();
            Add("distribute", $"Распределение {runs.Count} серий по файлам {prefix}1..{prefix}{K}.", 10);

            var nextRuns = new List<int[]>();
            int maxBucketSize = buckets.Max(b => b.Count);

            for (int r = 0; r < maxBucketSize; r++)
            {
                var runsToMerge = new List<int[]>();
                var indicesToMerge = new List<int>();
                for (int i = 0; i < K; i++)
                {
                    if (r < buckets[i].Count)
                    {
                        runsToMerge.Add(buckets[i][r].Run);
                        indicesToMerge.Add(buckets[i][r].Index);
                    }
                }

                if (runsToMerge.Count == 0) continue;

                _mem = runsToMerge.Select((x, i) => new MemoryBuffer($"Серия {indicesToMerge[i] + 1}", x, new[] { x }, new[] { indicesToMerge[i] })).ToList();

                var merged = MergeKWay(runsToMerge);
                nextRuns.Add(merged);
                outRuns.Add(merged);

                var remainingFiles = new List<DiskFile> { new DiskFile("Файл A (результат)", outRuns.SelectMany(x => x).ToArray(), outRuns.ToArray(), Enumerable.Range(0, outRuns.Count).ToArray()) };
                for (int i = 0; i < K; i++)
                {
                    if (buckets[i].Count > r + 1)
                    {
                        var rem = buckets[i].Skip(r + 1).SelectMany(x => x.Run).ToArray();
                        remainingFiles.Add(new DiskFile($"{prefix}{i + 1} (остаток)", rem, buckets[i].Skip(r + 1).Select(x => x.Run).ToArray(), buckets[i].Skip(r + 1).Select(x => x.Index).ToArray()));
                    }
                }
                _disk = remainingFiles;
            }

            runs = nextRuns;
            toB = !toB;
            _disk = new List<DiskFile> { new DiskFile($"Новые серии", runs.SelectMany(x => x).ToArray(), runs.ToArray(), Enumerable.Range(0, runs.Count).ToArray()) };
            _mem = new List<MemoryBuffer>();

            Add("pass", $"Проход {pass} завершён. Осталось серий: {runs.Count}.", 19);
            pass++;
        }
        return runs[0];
    }

    private int[] MergeKWay(List<int[]> runs)
    {
        var ptr = new int[runs.Count];
        var result = new List<int>();

        while (true)
        {
            int best = -1;
            for (int i = 0; i < runs.Count; i++)
            {
                if (ptr[i] >= runs[i].Length) continue;
                if (best < 0) { best = i; continue; }

                // Строка 38: if (CompareKeys(keyA, keyB) <= 0)
                Add("compare", $"Сравниваем «{Key(runs[best][ptr[best]])}» (Буфер {best + 1}) и «{Key(runs[i][ptr[i]])}» (Буфер {i + 1}).", 38,
                    runs[best][ptr[best]], runs[i][ptr[i]]);

                if (CompareKeys(Key(runs[i][ptr[i]]), Key(runs[best][ptr[best]])) < 0)
                    best = i;
            }
            if (best < 0) break;

            int id = runs[best][ptr[best]];
            ptr[best]++;
            result.Add(id);
            _out.Add(id);
            // Строка 43: result.Add(minId);
            Add("write", $"Минимальный ключ «{Key(id)}» из буфера {best + 1} → в выходной файл.", 43, id);
        }

        return result.ToArray();
    }

    // ---------- утилиты ----------
    private string Key(int id) => _rows[id][_key];

    private static int CompareKeys(string a, string b)
    {
        if (int.TryParse(a, out var ia) && int.TryParse(b, out var ib)) return ia.CompareTo(ib);
        return string.Compare(a, b, StringComparison.CurrentCulture);
    }

    private sealed class StringKeyComparer : IComparer<string>
    {
        public static readonly StringKeyComparer Instance = new();
        public int Compare(string? a, string? b) => CompareKeys(a ?? "", b ?? "");
    }

    private void Add(string action, string text, int line, params int[] hl) =>
        _steps.Add(new TraceStep(_steps.Count + 1, action, text, line,
            new ExternalState("external", _columns, _key, _rows,
                              _disk.ToArray(), _mem.ToArray(), _out.ToArray(), hl,
                              outRuns.ToArray())));
}