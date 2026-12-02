using SortVisualizer.Api.Models;

namespace SortVisualizer.Api.Services;

public class CountingSortService
{
    private List<TraceStep> _steps = new();
    private int[] _arr = Array.Empty<int>();
    private int[] _ids = Array.Empty<int>();
    private int _min, _max;
    private int[] _counts = Array.Empty<int>();
    private int[] _output = Array.Empty<int>();
    private int[] _outputIds = Array.Empty<int>();
    private readonly HashSet<int> _sorted = new();
    private string _phase = "init";
    private int _activeCount = -1;
    private int _activeIdx = -1;

    public TraceResponse Run(int[] input)
    {
        if (input.Length < 2) throw new ArgumentException("Нужно минимум 2 элемента.");
        if (input.Length > 50) throw new ArgumentException("Максимум 50 элементов.");

        _min = input.Min();
        _max = input.Max();
        int range = _max - _min + 1;
        if (range > 100)
            throw new ArgumentException($"Диапазон значений слишком велик ({range}). Максимум 100.");

        var meta = CodeCatalog.Internal["counting"];
        _steps = new();
        _arr = (int[])input.Clone();
        _ids = Enumerable.Range(0, _arr.Length).ToArray();
        _counts = new int[range];
        _output = new int[_arr.Length];
        _outputIds = new int[_arr.Length];
        _sorted.Clear();
        _phase = "init";
        _activeCount = -1;
        _activeIdx = -1;

        Add("init",
            $"Исходный массив из {_arr.Length} элементов. Диапазон [{_min}; {_max}], размер счётчика: {range}.",
            4);

        // ── Фаза 1: подсчёт частот ──
        _phase = "count";
        for (int i = 0; i < _arr.Length; i++)
        {
            int v = _arr[i];
            int ci = v - _min;
            _counts[ci]++;
            _activeIdx = i;
            _activeCount = ci;
            Add("count",
                $"arr[{i}]={v} → counts[{ci}] (значение {v}). Теперь counts[{ci}]={_counts[ci]}.",
                9);
        }
        _activeIdx = -1;
        _activeCount = -1;
        Add("count-done", "Подсчёт частот завершён.", 9);

        // ── Фаза 2: накопленные суммы ──
        _phase = "cumulative";
        for (int i = 1; i < _counts.Length; i++)
        {
            _activeCount = i;
            int before = _counts[i];
            _counts[i] += _counts[i - 1];
            Add("cumulative",
                $"counts[{i}] ({before}) += counts[{i - 1}] ({_counts[i - 1]}) = {_counts[i]}. " +
                $"Значения ≤ {i + _min} занимают позиции [0..{_counts[i] - 1}].",
                13);
        }
        _activeCount = -1;
        Add("cumulative-done", "Накопленные суммы — правые границы позиций для каждого значения.", 13);

        // ── Фаза 3: расстановка с конца ──
        _phase = "reconstruct";
        for (int i = _arr.Length - 1; i >= 0; i--)
        {
            int v = _arr[i];
            int ci = v - _min;
            _counts[ci]--;
            int outIdx = _counts[ci];
            _output[outIdx] = v;
            _outputIds[outIdx] = _ids[i];
            _activeIdx = i;
            _activeCount = ci;
            _sorted.Add(outIdx);
            Add("place",
                $"arr[{i}]={v} → позиция {outIdx} (counts[{ci}] уменьшен до {_counts[ci]}).",
                20);
        }

        // ── Копирование обратно ──
        for (int i = 0; i < _arr.Length; i++)
        {
            _arr[i] = _output[i];
            _ids[i] = _outputIds[i];
            _sorted.Add(i);
        }
        _activeIdx = -1;
        _activeCount = -1;
        _phase = "done";

        Add("done", "Сортировка завершена. Массив отсортирован.", meta.DoneLine);

        return new TraceResponse
        {
            Steps = _steps,
            Code = meta.Code,
            AlgorithmTitle = meta.Title,
            Result = _arr
        };
    }

    private void Add(string action, string text, int line) =>
        _steps.Add(new TraceStep(_steps.Count + 1, action, text, line,
            new CountingState(
                "counting",
                (int[])_arr.Clone(),
                (int[])_ids.Clone(),
                _activeIdx >= 0 ? new[] { _activeIdx } : Array.Empty<int>(),
                _sorted.OrderBy(x => x).ToArray(),
                (int[])_counts.Clone(),
                _min, _max,
                _activeCount,
                (int[])_output.Clone(),
                (int[])_outputIds.Clone(),
                _phase
            )));
}