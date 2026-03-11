using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Fix PostgreSQL timestamp handling
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// PostgreSQL — reads from environment variable or appsettings
var connStr = Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Port=5432;Database=verifyshot;Username=postgres;Password=postgres";

builder.Services.AddDbContext<AppDb>(o => o.UseNpgsql(connStr));
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    try
    {
        // Create tables if they don't exist
        db.Database.EnsureCreated();
        // Test connection
        var count = db.Evidence.Count();
        Console.WriteLine($"  Database OK. {count} evidence records.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  Database error: {ex.Message}");
        Console.WriteLine("  Trying to recreate tables...");
        db.Database.EnsureDeleted();
        db.Database.EnsureCreated();
        Console.WriteLine("  Database recreated.");
    }
}

app.UseCors();
app.UseStaticFiles();

// POST /api/evidence/photo
app.MapPost("/api/evidence/photo", async (HttpRequest request, AppDb db) =>
{
    var form = await request.ReadFormAsync();
    var file = form.Files.GetFile("file");
    if (file == null || file.Length == 0)
        return Results.BadRequest(new { error = "No file provided" });

    var storageDir = Path.Combine(app.Environment.ContentRootPath, "Storage");
    Directory.CreateDirectory(storageDir);
    var fileId = Guid.NewGuid();
    var ext = Path.GetExtension(file.FileName) ?? ".jpg";
    var fileName = fileId.ToString() + ext;
    var filePath = Path.Combine(storageDir, fileName);

    using (var stream = new FileStream(filePath, FileMode.Create))
        await file.CopyToAsync(stream);

    string sha256;
    using (var stream = new FileStream(filePath, FileMode.Open))
    {
        var hash = await SHA256.Create().ComputeHashAsync(stream);
        sha256 = BitConverter.ToString(hash).Replace("-", "").ToLower();
    }

    var captureMethod = form.ContainsKey("capture_method") ? form["capture_method"].ToString() : "live_web_capture";
    double? geoLat = double.TryParse(form["geo_lat"], out var lat) ? lat : null;
    double? geoLon = double.TryParse(form["geo_lon"], out var lon) ? lon : null;
    double? geoAcc = double.TryParse(form["geo_accuracy"], out var acc) ? acc : null;

    var now = DateTime.UtcNow;

    object? geoObj = null;
    if (geoLat.HasValue && geoLon.HasValue)
        geoObj = new { lat = geoLat.Value, lon = geoLon.Value, accuracy = geoAcc };

    var cert = new
    {
        version = "1.0",
        evidence_id = fileId.ToString(),
        sha256 = sha256,
        created_at_utc = now.ToString("o"),
        type = "photo",
        capture_method = captureMethod,
        file_size_bytes = file.Length,
        geo = geoObj
    };

    var evidence = new Evidence
    {
        Id = fileId,
        Type = "photo",
        CreatedAtUtc = now,
        Sha256 = sha256,
        FilePath = fileName,
        CertificateJson = JsonSerializer.Serialize(cert),
        CaptureMethod = captureMethod,
        GeoLat = geoLat,
        GeoLon = geoLon,
        GeoAccuracy = geoAcc,
        FileSizeBytes = file.Length,
        UserAgent = request.Headers.UserAgent.ToString()
    };
    db.Evidence.Add(evidence);
    await db.SaveChangesAsync();

    var baseUrl = request.Scheme + "://" + request.Host;
    return Results.Ok(new
    {
        id = fileId,
        sha256 = sha256,
        created_at_utc = now.ToString("o"),
        verify_url = baseUrl + "/verify/" + fileId,
        certificate = cert
    });
});

// GET /api/evidence/{id}
app.MapGet("/api/evidence/{id}", async (string id, AppDb db) =>
{
    if (!Guid.TryParse(id, out var guid))
        return Results.BadRequest(new { error = "Invalid ID" });
    var e = await db.Evidence.FindAsync(guid);
    if (e == null) return Results.NotFound(new { error = "Not found" });
    return Results.Ok(new
    {
        id = e.Id,
        type = e.Type,
        sha256 = e.Sha256,
        created_at_utc = e.CreatedAtUtc.ToString("o"),
        capture_method = e.CaptureMethod,
        file_size_bytes = e.FileSizeBytes
    });
});

// POST /api/evidence/{id}/verify
app.MapPost("/api/evidence/{id}/verify", async (string id, HttpRequest request, AppDb db) =>
{
    if (!Guid.TryParse(id, out var guid))
        return Results.BadRequest(new { error = "Invalid ID" });
    var form = await request.ReadFormAsync();
    var file = form.Files.GetFile("file");
    if (file == null) return Results.BadRequest(new { error = "No file" });

    var e = await db.Evidence.FindAsync(guid);
    if (e == null) return Results.NotFound(new { error = "Not found" });

    string computed;
    using (var stream = file.OpenReadStream())
    {
        var hash = await SHA256.Create().ComputeHashAsync(stream);
        computed = BitConverter.ToString(hash).Replace("-", "").ToLower();
    }

    var match = computed == e.Sha256;
    return Results.Ok(new
    {
        match = match,
        status = match ? "MATCH - ORIGINAL" : "MISMATCH - MODIFIED",
        computed_hash = computed,
        original_hash = e.Sha256
    });
});

// GET /api/evidence
app.MapGet("/api/evidence", async (AppDb db) =>
{
    var items = await db.Evidence
        .OrderByDescending(e => e.CreatedAtUtc)
        .Take(50)
        .Select(e => new { id = e.Id, type = e.Type, sha256 = e.Sha256, created_at_utc = e.CreatedAtUtc, capture_method = e.CaptureMethod, file_size_bytes = e.FileSizeBytes })
        .ToListAsync();
    return Results.Ok(new { count = items.Count, items = items });
});

// GET /api/evidence/{id}/photo
app.MapGet("/api/evidence/{id}/photo", async (string id, AppDb db) =>
{
    if (!Guid.TryParse(id, out var guid))
        return Results.BadRequest(new { error = "Invalid ID" });
    var e = await db.Evidence.FindAsync(guid);
    if (e == null) return Results.NotFound(new { error = "Not found" });
    var filePath = Path.Combine(app.Environment.ContentRootPath, "Storage", e.FilePath);
    if (!File.Exists(filePath)) return Results.NotFound(new { error = "File not found" });
    var ext = Path.GetExtension(filePath).ToLower();
    var contentType = ext switch { ".png" => "image/png", ".webp" => "image/webp", _ => "image/jpeg" };
    return Results.File(filePath, contentType);
});

app.MapFallbackToFile("index.html");

var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
Console.WriteLine("===========================================");
Console.WriteLine($"  VerifyShot API running on port {port}");
Console.WriteLine("  Database: PostgreSQL");
Console.WriteLine($"  Open: http://localhost:{port}");
Console.WriteLine("===========================================");

app.Run($"http://0.0.0.0:{port}");


// === Database ===

public class Evidence
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Type { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string Sha256 { get; set; } = "";
    public string FilePath { get; set; } = "";
    public string? CertificateJson { get; set; }
    public string CaptureMethod { get; set; } = "";
    public double? GeoLat { get; set; }
    public double? GeoLon { get; set; }
    public double? GeoAccuracy { get; set; }
    public long FileSizeBytes { get; set; }
    public string? UserAgent { get; set; }
}

public class AppDb : DbContext
{
    public AppDb(DbContextOptions<AppDb> options) : base(options) { }
    public DbSet<Evidence> Evidence => Set<Evidence>();
}
