using System.Text;
using Microsoft.EntityFrameworkCore;
using SortVisualizer.Api.Data;
using SortVisualizer.Api.Models;
using SortVisualizer.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

builder.Services.AddSingleton<ExternalFileStore>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<ExternalFileStore>());

var app = builder.Build();
app.UseCors();

// Инициализация БД (при недоступности PostgreSQL работаем без него — код берётся из CodeCatalog)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        await db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(db);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "PostgreSQL недоступен — каталог алгоритмов берётся из памяти");
    }
}

// ---------- ВНУТРЕННИЕ ----------
app.MapPost("/api/internal-sort/trace", (InternalSortRequest req) =>
{
    try
    {
        var result = req.Algorithm.ToLowerInvariant() switch
        {
            "counting" => new CountingSortService().Run(req.Array),
            "shaker" => new ShakerSortService().Run(req.Array),
            _ => new InternalSortService().Run(req.Algorithm, req.Array)
        };
        return Results.Ok(result);
    }
    catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
});

// ---------- ВНЕШНИЕ ----------
app.MapPost("/api/external-sort/generate", (GenerateRequest req, ExternalFileStore store) =>
{
    var file = store.Generate(req.Rows, req.Columns);
    return Results.Ok(new
    {
        fileId = file.Id,
        fileName = file.Name,
        columns = file.Columns,
        preview = file.Rows.Take(10)
    });
});

app.MapPost("/api/external-sort/upload", async (HttpRequest request, ExternalFileStore store) =>
{
    var form = await request.ReadFormAsync();
    var uploaded = form.Files.GetFile("file");
    if (uploaded is null) return Results.BadRequest(new { error = "Файл не передан." });

    using var reader = new StreamReader(uploaded.OpenReadStream());
    var content = await reader.ReadToEndAsync();
    try
    {
        var file = store.FromText(uploaded.FileName, content);
        return Results.Ok(new
        {
            fileId = file.Id,
            fileName = file.Name,
            columns = file.Columns,
            preview = file.Rows.Take(10)
        });
    }
    catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
});

app.MapPost("/api/external-sort/trace",
    (ExternalSortRequest req, ExternalFileStore store) =>
    {
        try
        {
            var file = store.Get(req.FileId);
            var resp = new ExternalSortService().Run(req.Algorithm, file, req.KeyIndex);
            if (resp.Result is string[][] rows) store.SetSorted(req.FileId, rows);
            return Results.Ok(resp);
        }
        catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
    });

app.MapGet("/api/external-sort/download/{fileId}", (string fileId, ExternalFileStore store) =>
{
    try
    {
        var file = store.Get(fileId);
        var sorted = store.GetSorted(fileId);
        var csv = store.ToCsv(file, sorted);

        using var ms = new MemoryStream();
        using (var writer = new StreamWriter(ms, new System.Text.UTF8Encoding(true)))
        {
            writer.Write(csv);
        }

        return Results.File(ms.ToArray(), "text/csv; charset=utf-8", $"sorted_{file.Name}");
    }
    catch (ArgumentException) { return Results.NotFound(); }
});

// ---------- СЛОВА ----------
app.MapPost("/api/word-sort/trace", (WordSortRequest req) =>
{
    try { return Results.Ok(new WordSortService().Run(req.Algorithm, req.Text)); }
    catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
});

// ---------- СЛУЖЕБНОЕ ----------
app.MapGet("/api/algorithms", async (AppDbContext db) =>
{
    try { return Results.Ok(await db.Algorithms.ToListAsync()); }
    catch
    {
        return Results.Ok(CodeCatalog.Internal.Select(kv =>
                new { key = kv.Key, category = "internal", title = kv.Value.Title, code = kv.Value.Code })
            .Concat(CodeCatalog.External.Select(kv =>
                new { key = kv.Key, category = "external", title = kv.Value.Title, code = kv.Value.Code }))
            .Concat(CodeCatalog.Words.Select(kv =>
                new { key = kv.Key, category = "words", title = kv.Value.Title, code = kv.Value.Code })));
    }
});

app.Run("http://localhost:5000");