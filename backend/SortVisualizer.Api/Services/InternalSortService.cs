using SortVisualizer.Api.Models;

namespace SortVisualizer.Api.Services;

public class InternalSortService
{
    private List<TraceStep> _steps = new();
    private int[] _arr = System.Array.Empty<int>();
    private int[] _ids = System.Array.Empty<int>();
    private readonly HashSet<int> _sorted = new();

    private Pointer[] _pointers = System.Array.Empty<Pointer>();
    private int[]? _activeRange = null;

    // для quick
    private int _nextNodeId = 0;
    private List<TreeNode> _tree = new();
    private int _activeNodeId = -1;

    public TraceResponse Run(string algorithm, int[] input)
    {
        if (input.Length < 2) throw new ArgumentException("Нужно минимум 2 элемента.");
        if (input.Length > 50) throw new ArgumentException("Максимум 50 элементов.");

        var key = algorithm.ToLowerInvariant();
        var meta = CodeCatalog.Internal.GetValueOrDefault(key)
                   ?? throw new ArgumentException($"Неизвестный алгоритм: {algorithm}");

        _steps = new();
        _arr = (int[])input.Clone();
        _ids = Enumerable.Range(0, _arr.Length).ToArray();
        _sorted.Clear();
        _pointers = System.Array.Empty<Pointer>();
        _activeRange = null;
        _nextNodeId = 0;
        _tree = new();
        _activeNodeId = -1;

        Add("init", $"Исходный массив из {_arr.Length} элементов.", 1);

        if (key == "selection") SelectionSort();
        else if (key == "quick") QuickSort(0, _arr.Length - 1, -1, 0);
        else throw new ArgumentException($"Неизвестный алгоритм: {algorithm}");

        _pointers = System.Array.Empty<Pointer>();
        _activeRange = null;
        _activeNodeId = -1;

        for (int i = 0; i < _arr.Length; i++) _sorted.Add(i);
        Add("done", "Сортировка завершена. Массив упорядочен по возрастанию.", 3);

        return new TraceResponse { Steps = _steps, Code = meta.Code, AlgorithmTitle = meta.Title, Result = _arr };
    }

    // =========================== SELECTION SORT ===========================
    private void SelectionSort()
    {
        for (int i = 0; i < _arr.Length - 1; i++)
        {
            int min = i;
            _activeRange = new[] { i, _arr.Length - 1 };
            _pointers = new[] { new Pointer("i", i), new Pointer("min", min) };
            Add("scan", $"Ищем минимум в неотсортированной части, начиная с индекса {i}.", 3, i);

            for (int j = i + 1; j < _arr.Length; j++)
            {
                _pointers = new[] { new Pointer("i", i), new Pointer("j", j), new Pointer("min", min) };
                Add("compare", $"Сравниваем arr[{j}]={_arr[j]} и arr[{min}]={_arr[min]}.", 8, j, min);

                if (_arr[j] < _arr[min])
                {
                    min = j;
                    _pointers = new[] { new Pointer("i", i), new Pointer("j", j), new Pointer("min", min) };
                    Add("mark", $"Новый минимум: arr[{min}]={_arr[min]}.", 9, min);
                }
            }

            _pointers = new[] { new Pointer("i", i), new Pointer("min", min) };
            if (min != i)
            {
                Add("swap", $"Обмен: arr[{i}]={_arr[i]} ↔ arr[{min}]={_arr[min]}.", 12, i, min);
                Swap(i, min);
                Add("swap", $"После обмена arr[{i}]={_arr[i]}.", 12, i, min);
            }

            _sorted.Add(i);
            _pointers = new[] { new Pointer("i", i) };
            Add("sorted", $"arr[{i}]={_arr[i]} занял окончательную позицию.", 12, i);
        }

        _sorted.Add(_arr.Length - 1);
        _pointers = System.Array.Empty<Pointer>();
        _activeRange = null;
    }

    // =========================== QUICK SORT ===========================
    private void QuickSort(int start, int end, int parentId, int depth, int? existingId = null)
    {
        int myId;
        if (existingId.HasValue)
        {
            myId = existingId.Value;
            var idx = _tree.FindIndex(t => t.Id == myId);
            if (idx >= 0) _tree[idx] = _tree[idx] with { State = "active" };
        }
        else
        {
            myId = _nextNodeId++;
            _tree.Add(new TreeNode(myId, start, end, depth, parentId, "active"));
        }

        var prevActive = _activeNodeId;
        _activeNodeId = myId;

        // ── базовый случай ──
        if (start >= end)
        {
            if (start == end) _sorted.Add(start);
            Add("base-case",
                $"Базовый случай: подмассив [{start}..{end}] длины {end - start + 1}. Возврат.",
                3, start == end ? new[] { start } : System.Array.Empty<int>());
            MarkDone(myId);
            _activeNodeId = prevActive;
            return;
        }

        _activeRange = new[] { start, end };
        Add("entry",
            $"Вход в подмассив [{start}..{end}], длина {end - start + 1}.",
            6, Enumerable.Range(start, end - start + 1).ToArray());

        // ── partition ──
        int pivotIndex = Partition(start, end);

        // ── создаём двух pending-детей ──
        var leftId = _nextNodeId++;
        _tree.Add(new TreeNode(leftId, start, pivotIndex, depth + 1, myId, "pending"));
        var rightId = _nextNodeId++;
        _tree.Add(new TreeNode(rightId, pivotIndex + 1, end, depth + 1, myId, "pending"));

        Add("split",
            $"Partition вернул j = {pivotIndex}. Рекурсия: [{start}..{pivotIndex}] и [{pivotIndex + 1}..{end}].",
            8, System.Array.Empty<int>());

        QuickSort(start, pivotIndex, myId, depth + 1, leftId);
        QuickSort(pivotIndex + 1, end, myId, depth + 1, rightId);

        MarkDone(myId);
        _activeNodeId = prevActive;
    }

    private int Partition(int start, int end)
    {
        int mid = start + (end - start) / 2;
        int pivot = _arr[mid];

        _pointers = new[] { new Pointer("pivot", mid) };
        Add("pivot", $"pivot = arr[{mid}] = {pivot}.", 14, mid);

        int i = start - 1;
        int j = end + 1;

        while (true)
        {
            // ── i вперёд ──
            do
            {
                i++;
                if (_arr[i] < pivot)
                {
                    _pointers = new[]
                    {
                        new Pointer("i", i),
                        new Pointer("j", j),
                        new Pointer("pivot", mid),
                    };
                    Add("i-advance",
                        $"i → {i}: arr[{i}]={_arr[i]} < pivot={pivot}, продолжаем.",
                        21, i);
                }
            } while (_arr[i] < pivot);

            _pointers = new[]
            {
                new Pointer("i", i),
                new Pointer("j", j),
                new Pointer("pivot", mid),
            };
            Add("i-stop", $"i → {i}: arr[{i}]={_arr[i]} ≥ pivot={pivot}, стоп.", 21, i);

            // ── j назад ──
            do
            {
                j--;
                if (_arr[j] > pivot)
                {
                    _pointers = new[]
                    {
                        new Pointer("i", i),
                        new Pointer("j", j),
                        new Pointer("pivot", mid),
                    };
                    Add("j-advance",
                        $"j → {j}: arr[{j}]={_arr[j]} > pivot={pivot}, продолжаем.",
                        23, j);
                }
            } while (_arr[j] > pivot);

            _pointers = new[]
            {
                new Pointer("i", i),
                new Pointer("j", j),
                new Pointer("pivot", mid),
            };
            Add("j-stop", $"j → {j}: arr[{j}]={_arr[j]} ≤ pivot={pivot}, стоп.", 23, j);

            if (i >= j)
            {
                _pointers = System.Array.Empty<Pointer>();
                Add("return", $"i={i} ≥ j={j} → Partition возвращает j={j}.", 25);
                return j;
            }

            Add("swap", $"Обмен arr[{i}]={_arr[i]} ↔ arr[{j}]={_arr[j]}.", 28, i, j);
            Swap(i, j);
            Add("swap", $"После обмена: arr[{i}]={_arr[i]}, arr[{j}]={_arr[j]}.", 28, i, j);
        }
    }

    private void MarkDone(int id)
    {
        var idx = _tree.FindIndex(t => t.Id == id);
        if (idx >= 0) _tree[idx] = _tree[idx] with { State = "done" };
    }

    private void Swap(int a, int b)
    {
        (_arr[a], _arr[b]) = (_arr[b], _arr[a]);
        (_ids[a], _ids[b]) = (_ids[b], _ids[a]);
    }

    private void Add(string action, string text, int line, params int[] hl) =>
        _steps.Add(new TraceStep(_steps.Count + 1, action, text, line,
            new InternalState(
                "internal",
                (int[])_arr.Clone(),
                (int[])_ids.Clone(),
                hl,
                _sorted.OrderBy(x => x).ToArray(),
                _pointers.ToArray(),
                _activeRange,
                System.Array.Empty<RecursionFrame>(),
                _tree.ToArray(),
                _activeNodeId
            )));
}