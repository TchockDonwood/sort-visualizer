namespace SortVisualizer.Api.Services;

public record CodeMeta(string Key, string Title, string Code, int DoneLine);

public static class CodeCatalog
{
    // ---------------- ВНУТРЕННИЕ ----------------

    private const string SelectionCode = """
public static void SelectionSort(int[] arr)
{
    for (int i = 0; i < arr.Length - 1; i++)
    {
        int min = i;
        for (int j = i + 1; j < arr.Length; j++)
        {
            if (arr[j] < arr[min])
                min = j;
        }
        if (min != i)
            Swap(arr, i, min);
    }
}
""";

    private const string QuickCode = """
private static void QuickSort(int[] input, int start, int end)
{
    if (start >= end)
        return;

    int pivotIndex = Partition(input, start, end);

    QuickSort(input, start, pivotIndex);
    QuickSort(input, pivotIndex + 1, end);
}

private static int Partition(int[] input, int start, int end)
{
    int pivot = input[start + (end - start) / 2];

    int i = start - 1;
    int j = end + 1;

    while (true)
    {
        do { i++; } while (input[i] < pivot);

        do { j--; } while (input[j] > pivot);

        if (i >= j)
            return j;

        (input[i], input[j]) = (input[j], input[i]);
    }
}
""";

    private const string ShakerCode = """
public static void ShakerSort(int[] arr)
{
    int left = 0;
    int right = arr.Length - 1;
    while (left < right)
    {
        // Прямой проход: пузырьки вправо
        for (int i = left; i < right; i++)
        {
            if (arr[i] > arr[i + 1])
                Swap(arr, i, i + 1);
        }
        right--;

        // Обратный проход: пузырьки влево
        for (int j = right; j > left; j--)
        {
            if (arr[j - 1] > arr[j])
                Swap(arr, j - 1, j);
        }
        left++;
    }
}
""";

    private const string CountingCode = """
public static void CountingSort(int[] arr)
{
    int min = arr.Min();
    int max = arr.Max();
    int[] counts = new int[max - min + 1];

    // Фаза 1: подсчёт частот
    foreach (var x in arr)
        counts[x - min]++;

    // Фаза 2: накопленные суммы
    for (int i = 1; i < counts.Length; i++)
        counts[i] += counts[i - 1];

    // Фаза 3: расстановка (с конца — для стабильности)
    int[] output = new int[arr.Length];
    for (int i = arr.Length - 1; i >= 0; i--)
    {
        int value = arr[i];
        int idx = --counts[value - min];
        output[idx] = value;
    }

    Array.Copy(output, arr, arr.Length);
}
""";


    // ---------------- ВНЕШНИЕ ----------------
    // Обе схемы (прямое/естественное) имеют одинаковую разметку строк.

    private const string DirectCode = """
public static void DirectMerge(string fileA, string fileB, string fileC)
{
    int k = 1;
    int n = FileLength(fileA);

    while (k < n)
    {
        // Фаза 1: Распределение из A в B и C блоками по k
        Distribute(fileA, fileB, fileC, k);

        // Фаза 2: Слияние из B и C обратно в A
        Merge(fileB, fileC, fileA, k);

        k *= 2;
    }
}

static void Distribute(string source, string dest1, string dest2, int blockSize)
{
    using var reader = new StreamReader(source);
    using var w1 = new StreamWriter(dest1);
    using var w2 = new StreamWriter(dest2);
    
    int blockIndex = 0;
    while (!reader.EndOfStream)
    {
        for (int i = 0; i < blockSize && !reader.EndOfStream; i++)
        {
            var line = reader.ReadLine();
            if (blockIndex % 2 == 0) w1.WriteLine(line);
            else w2.WriteLine(line);
        }
        blockIndex++;
    }
}

static void Merge(string fileB, string fileC, string fileA, int blockSize)
{
    using var rb = new StreamReader(fileB);
    using var rc = new StreamReader(fileC);
    using var wa = new StreamWriter(fileA);
    
    // Упрощенная логика попарного слияния блоков
    while (!rb.EndOfStream || !rc.EndOfStream)
    {
        var blockB = ReadBlock(rb, blockSize);
        var blockC = ReadBlock(rc, blockSize);
        
        int i = 0, j = 0;
        while (i < blockB.Count && j < blockC.Count)
        {
            // Сравниваем ключи
            if (CompareKeys(blockB[i], blockC[j]) <= 0)
            {
                wa.WriteLine(blockB[i]); i++;
            }
            else
            {
                wa.WriteLine(blockC[j]); j++;
            }
        }
        while (i < blockB.Count) { wa.WriteLine(blockB[i]); i++; }
        while (j < blockC.Count) { wa.WriteLine(blockC[j]); j++; }
    }
}
""";

    private const string NaturalCode = """
public static void NaturalMerge(string fileA, string fileB, string fileC)
{
    while (true)
    {
        // 1. Чтение и распознавание серий в файле A
        var runs = FindRuns(fileA);
        if (runs.Count <= 1) break;

        // 2. Распределение серий по файлам B и C
        DistributeRuns(runs, fileB, fileC);

        // 3. Слияние серий из B и C обратно в A
        MergeRuns(fileB, fileC, fileA);
    }
}

static void MergeRuns(string fileB, string fileC, string fileA)
{
    while (HasMoreRuns())
    {
        var runB = ReadRun(fileB);
        var runC = ReadRun(fileC);
        int i = 0, j = 0;

        while (runB != null && runC != null && 
               i < runB.Length && j < runC.Length)
        {
            string keyB = runB[i];
            string keyC = runC[j];
            
            // Сравниваем ключи текущих элементов
            // в сериях B и C
            // ...
            
            if (CompareKeys(keyB, keyC) <= 0) 
            {
                WriteToA(runB[i]); i++;
            }
            else
            {
                WriteToA(runC[j]); j++;
            }
        }
        while (runB != null && i < runB.Length) WriteToA(runB[i++]);
        while (runC != null && j < runC.Length) WriteToA(runC[j++]);
    }
}
""";

    private const string MultiwayCode = """
public static void MultiwayMerge(string fileA, int k = 3)
{
    bool toB = true;
    var runs = FindRuns(fileA);

    while (runs.Count > 1)
    {
        var buckets = new List<int>[k];
        for (int i = 0; i < runs.Count; i++)
            buckets[i % k].Add(runs[i]);

        var nextRuns = new List<int>();
        for (int r = 0; r < maxBucketSize; r++)
        {
            var merged = MergeKWay(buckets, r);
            nextRuns.Add(merged);
        }
        
        runs = nextRuns;
        toB = !toB;
    }
}

static List<int> MergeKWay(List<int>[] buckets, int r)
{
    var result = new List<int>();
    var ptr = new int[buckets.Length];
    while (true)
    {
        int best = -1;
        for (int i = 0; i < buckets.Length; i++)
        {
            if (ptr[i] >= buckets[i].Count) continue;
            if (best < 0) { best = i; continue; }

            string keyA = Key(buckets[best][ptr[best]]);
            string keyB = Key(buckets[i][ptr[i]]);
            if (CompareKeys(keyA, keyB) <= 0) { best = i; }
        }
        if (best < 0) break;

        int minId = buckets[best][ptr[best]];
        result.Add(minId);
        ptr[best]++;
    }
    return result;
}
""";

    // ---------------- СЛОВА ----------------

    private const string WordQuickCode = """
public static void SortWords(string[] a)
{
    QuickSort(a, 0, a.Length - 1);
}

static void QuickSort(string[] a, int left, int right)
{
    if (left >= right) return;

    int pivotIndex = Partition(a, left, right);

    QuickSort(a, left, pivotIndex);
    QuickSort(a, pivotIndex + 1, right);
}

static int Partition(string[] a, int left, int right)
{
    string pivot = a[left + (right - left) / 2];

    int i = left - 1;
    int j = right + 1;

    while (true)
    {
        do { i++; } while (string.CompareOrdinal(a[i], pivot) < 0);

        do { j--; } while (string.CompareOrdinal(a[j], pivot) > 0);

        if (i >= j)
            return j;

        (a[i], a[j]) = (a[j], a[i]);
    }
}
""";

    private const string RadixCode = """
public static void RadixSort(string[] words, int depth = 0, int lo = 0, int hi = -1)
{
    if (hi < 0) hi = words.Length - 1;
    if (hi <= lo) return;
    var buckets = new SortedDictionary<char, List<string>>();
    for (int i = lo; i <= hi; i++)
    {
        char c = depth < words[i].Length ? words[i][depth] : '\0';
        if (!buckets.ContainsKey(c)) buckets[c] = new List<string>();
        buckets[c].Add(words[i]);
    }
    int k = lo;
    foreach (var key in buckets.Keys)
        foreach (var w in buckets[key]) words[k++] = w;
    int start = lo;
    foreach (var key in buckets.Keys)
    {
        int size = buckets[key].Count;
        if (key != '\0' && size > 1) RadixSort(words, depth + 1, start, start + size - 1);
        start += size;
    }
}
""";

    public static readonly Dictionary<string, CodeMeta> Internal = new()
    {
        ["selection"] = new("selection", "Сортировка выбором", SelectionCode, 14),
        ["quick"] = new("quick", "Быстрая сортировка", QuickCode, 9),
        ["shaker"] = new("shaker", "Шейкерная сортировка", ShakerCode, 23),
        ["counting"] = new("counting", "Сортировка подсчётом", CountingCode, 25),
    };

    public static readonly Dictionary<string, CodeMeta> External = new()
    {
        ["direct"] = new("direct", "Прямое слияние", DirectCode, 15),
        ["natural"] = new("natural", "Естественное слияние", NaturalCode, 15),
        ["multiway"] = new("multiway", "Многопутевое слияние (k=3)", MultiwayCode, 47),
    };

    public static readonly Dictionary<string, CodeMeta> Words = new()
    {
        ["quick"] = new("quick", "Быстрая сортировка слов", WordQuickCode, 8),
        ["radix"] = new("radix", "Поразрядная (ABC) сортировка", RadixCode, 22),
    };
}