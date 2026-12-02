using System.Collections.Concurrent;

namespace SortVisualizer.Api.Services;

public class StoredFile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "data.csv";
    public string[] Columns { get; set; } = System.Array.Empty<string>();
    public List<string[]> Rows { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ExternalFileStore : IHostedService, IDisposable
{
    private readonly ConcurrentDictionary<string, StoredFile> _files = new();
    private readonly ConcurrentDictionary<string, string[][]> _sorted = new();
    private Timer? _timer;

    public TimeSpan Ttl { get; } = TimeSpan.FromMinutes(30);

    public Task StartAsync(CancellationToken ct)
    {
        _timer = new Timer(_ => Cleanup(), null, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));
        return Task.CompletedTask;
    }
    public Task StopAsync(CancellationToken ct) { _timer?.Dispose(); return Task.CompletedTask; }
    public void Dispose() => _timer?.Dispose();

    private void Cleanup()
    {
        var now = DateTime.UtcNow;
        foreach (var kv in _files)
        {
            if (now - kv.Value.CreatedAt <= Ttl) continue;
            _files.TryRemove(kv.Key, out _);
            _sorted.TryRemove(kv.Key, out _);
        }
    }

    public StoredFile Get(string id) => _files.GetValueOrDefault(id)
        ?? throw new ArgumentException("Файл не найден или срок хранения истёк.");
    public void SetSorted(string id, string[][] rows) => _sorted[id] = rows;
    public string[][]? GetSorted(string id) => _sorted.GetValueOrDefault(id);

    // ---------- генерация ----------
    public StoredFile Generate(int rows, int cols)
    {
        rows = Math.Clamp(rows, 2, 100);
        cols = Math.Clamp(cols, 1, 6);

        var allColumns = new[] { "id", "Имя", "Возраст", "Город", "Балл", "Отдел" };
        var columns = allColumns.Take(cols).ToArray();
        var names = new[] { "Анна", "Борис", "Виктор", "Галина", "Дмитрий", "Елена", "Игорь", "Ксения", "Леонид", "Мария" };
        var cities = new[] { "Москва", "Казань", "Омск", "Пермь", "Сочи", "Тула", "Уфа" };
        var rnd = new Random();
        var list = new List<string[]>();

        for (int i = 0; i < rows; i++)
        {
            var r = new string[cols];
            for (int c = 0; c < cols; c++)
            {
                r[c] = columns[c] switch
                {
                    "id" => (i + 1).ToString(),
                    "Имя" => names[rnd.Next(names.Length)],
                    "Возраст" => rnd.Next(18, 70).ToString(),
                    "Город" => cities[rnd.Next(cities.Length)],
                    "Балл" => rnd.Next(1, 100).ToString(),
                    "Отдел" => rnd.Next(1, 6).ToString(),
                    _ => rnd.Next(1, 100).ToString()
                };
            }
            list.Add(r);
        }

        var file = new StoredFile { Name = "generated.csv", Columns = columns, Rows = list };
        _files[file.Id] = file;
        return file;
    }

    // ---------- парсинг ----------
    public StoredFile FromText(string name, string content)
    {
        content = content.TrimStart('\uFEFF');
        var lines = content.Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0) throw new ArgumentException("Файл пуст.");

        char sep = DetectSeparator(lines[0]);
        var cells = lines.Select(l => l.Split(sep).Select(x => x.Trim()).ToArray()).ToList();

        var first = cells[0];
        bool hasHeader = first.All(c => !int.TryParse(c, out _));

        var columns = hasHeader
            ? first
            : Enumerable.Range(1, first.Length).Select(i => $"Колонка {i}").ToArray();

        var body = (hasHeader ? cells.Skip(1) : cells).ToList();
        if (body.Count == 0) throw new ArgumentException("В файле нет строк данных.");

        int width = columns.Length;
        foreach (var row in body)
        {
            if (row.Length == width) continue;
            var fixedRow = new string[width];
            for (int i = 0; i < width; i++)
                fixedRow[i] = i < row.Length ? row[i] : "";
            for (int i = 0; i < row.Length && i < width; i++) fixedRow[i] = row[i];
            body[body.IndexOf(row)] = fixedRow;
        }

        var file = new StoredFile { Name = name, Columns = columns, Rows = body };
        _files[file.Id] = file;
        return file;
    }

    private static char DetectSeparator(string line)
    {
        if (line.Count(c => c == ';') >= line.Count(c => c == ','))
            return line.Contains(';') ? ';' : (line.Contains('\t') ? '\t' : ',');
        return ',';
    }

    public string ToCsv(StoredFile file, string[][]? data = null)
    {
        var rows = data ?? file.Rows.ToArray();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(string.Join(';', file.Columns));
        foreach (var r in rows) sb.AppendLine(string.Join(';', r));
        return sb.ToString();
    }
}