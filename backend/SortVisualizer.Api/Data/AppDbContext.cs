using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SortVisualizer.Api.Services;

namespace SortVisualizer.Api.Data;

public class AlgorithmEntity
{
    [Key] public string Key { get; set; } = "";
    public string Category { get; set; } = "";
    public string Title { get; set; } = "";
    public string Code { get; set; } = "";
}

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> o) : base(o) { }
    public DbSet<AlgorithmEntity> Algorithms => Set<AlgorithmEntity>();
}

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Algorithms.AnyAsync()) return;

        foreach (var (k, m) in CodeCatalog.Internal)
            db.Algorithms.Add(new() { Key = k, Category = "internal", Title = m.Title, Code = m.Code });
        foreach (var (k, m) in CodeCatalog.External)
            db.Algorithms.Add(new() { Key = k, Category = "external", Title = m.Title, Code = m.Code });
        foreach (var (k, m) in CodeCatalog.Words)
            db.Algorithms.Add(new() { Key = k, Category = "words", Title = m.Title, Code = m.Code });

        await db.SaveChangesAsync();
    }
}