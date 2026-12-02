using SortVisualizer.Api.Models;

namespace SortVisualizer.Api.Services;

public class ShakerSortService
{
    private List<TraceStep> _steps = new();
    private int[] _arr = Array.Empty<int>();
    private int[] _ids = Array.Empty<int>();
    private readonly HashSet<int> _sorted = new();
    private Pointer[] _pointers = Array.Empty<Pointer>();
    private int[]? _activeRange = null;

    public TraceResponse Run(int[] input)
    {
        if (input.Length < 2) throw new ArgumentException("Нужно минимум 2 элемента.");
        if (input.Length > 50) throw new ArgumentException("Максимум 50 элементов.");

        var meta = CodeCatalog.Internal["shaker"];
        _steps = new();
        _arr = (int[])input.Clone();
        _ids = Enumerable.Range(0, _arr.Length).ToArray();
        _sorted.Clear();
        _activeRange = new[] { 0, _arr.Length - 1 };

        Add("init", $"Исходный массив из {_arr.Length} элементов.", 1);

        int left = 0;
        int right = _arr.Length - 1;

        while (left < right)
        {
            // ── прямой проход ──
            _pointers = new[] { new Pointer("L", left), new Pointer("R", right) };
            Add("pass-fwd", $"Прямой проход: L={left}, R={right}.", 5);

            for (int i = left; i < right; i++)
            {
                _pointers = new[]
                {
                    new Pointer("L", left),
                    new Pointer("R", right),
                    new Pointer("i", i),
                };
                Add("compare",
                    $"Сравниваем arr[{i}]={_arr[i]} и arr[{i + 1}]={_arr[i + 1]}.",
                    10, i, i + 1);

                if (_arr[i] > _arr[i + 1])
                {
                    Add("swap", $"arr[{i}] > arr[{i + 1}] → меняем местами.", 11, i, i + 1);
                    Swap(i, i + 1);
                    Add("swap", $"После обмена: arr[{i}]={_arr[i]}, arr[{i + 1}]={_arr[i + 1]}.", 11, i, i + 1);
                }
            }

            _sorted.Add(right);
            right--;
            _activeRange = new[] { left, Math.Max(left, right) };
            _pointers = new[] { new Pointer("L", left), new Pointer("R", right) };
            Add("sorted",
                $"arr[{right + 1}]={_arr[right + 1]} занял окончательную позицию (правый конец).",
                13);

            if (left >= right) break;

            // ── обратный проход ──
            _pointers = new[] { new Pointer("L", left), new Pointer("R", right) };
            Add("pass-bwd", $"Обратный проход: L={left}, R={right}.", 16);

            for (int j = right; j > left; j--)
            {
                _pointers = new[]
                {
                    new Pointer("L", left),
                    new Pointer("R", right),
                    new Pointer("j", j),
                };
                Add("compare",
                    $"Сравниваем arr[{j - 1}]={_arr[j - 1]} и arr[{j}]={_arr[j]}.",
                    18, j - 1, j);

                if (_arr[j - 1] > _arr[j])
                {
                    Add("swap", $"arr[{j - 1}] > arr[{j}] → меняем местами.", 19, j - 1, j);
                    Swap(j - 1, j);
                    Add("swap", $"После обмена: arr[{j - 1}]={_arr[j - 1]}, arr[{j}]={_arr[j]}.", 19, j - 1, j);
                }
            }

            _sorted.Add(left);
            left++;
            _activeRange = left <= right ? new[] { left, right } : null;
            _pointers = new[] { new Pointer("L", left), new Pointer("R", right) };
            Add("sorted",
                $"arr[{left - 1}]={_arr[left - 1]} занял окончательную позицию (левый конец).",
                21);
        }

        for (int i = 0; i < _arr.Length; i++) _sorted.Add(i);
        _pointers = Array.Empty<Pointer>();
        _activeRange = null;
        Add("done", "Сортировка завершена.", meta.DoneLine);

        return new TraceResponse
        {
            Steps = _steps,
            Code = meta.Code,
            AlgorithmTitle = meta.Title,
            Result = _arr
        };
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
                Array.Empty<RecursionFrame>()
            )));
}