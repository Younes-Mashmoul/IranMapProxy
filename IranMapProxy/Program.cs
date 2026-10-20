using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

var builder = WebApplication.CreateBuilder(args);

// ✅ اضافه کردن سرویس‌های مورد نیاز
builder.Services.AddHttpClient();

var app = builder.Build();

// ✅ فعال‌سازی Static Files (برای سرو کردن فایل‌های wwwroot)
app.UseStaticFiles();

// ✅ صفحه اصلی - نمایش map.html از wwwroot
app.MapGet("/", async context =>
{
    try
    {
        // ✅ تغییر مسیر به wwwroot
        var htmlPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "map.html");

        if (!File.Exists(htmlPath))
        {
            context.Response.StatusCode = 404;
            await context.Response.WriteAsync($"Error: map.html not found at {htmlPath}!");
            return;
        }

        context.Response.ContentType = "text/html; charset=utf-8";
        var html = await File.ReadAllTextAsync(htmlPath);
        await context.Response.WriteAsync(html);
    }
    catch (Exception ex)
    {
        context.Response.StatusCode = 500;
        await context.Response.WriteAsync($"Error loading map: {ex.Message}");
    }
});

// ✅ Endpoint تایل‌ها با On-Demand Caching
app.MapGet("/tile/{z}/{x}/{y}", async (int z, int x, int y, IHttpClientFactory httpClientFactory) =>
{
    try
    {
        // محدودیت زوم برای جلوگیری از درخواست‌های نامعتبر
        if (z < 0 || z > 18 || x < 0 || y < 0)
        {
            return Results.BadRequest("Invalid tile coordinates");
        }

        // مسیر کش تایل روی دیسک
        var cachePath = Path.Combine("TileCache", z.ToString(), x.ToString(), $"{y}.png");

        // ✅ اگر تایل در کش موجود است، برگردان
        if (File.Exists(cachePath))
        {
            var cachedData = await File.ReadAllBytesAsync(cachePath);
            return Results.File(cachedData, "image/png");
        }

        // ✅ اگر تایل در کش نیست، از OSM دانلود کن
        var httpClient = httpClientFactory.CreateClient();
        httpClient.Timeout = TimeSpan.FromSeconds(10);
        httpClient.DefaultRequestHeaders.Add("User-Agent", "IranOfflineMap/1.0 (Educational Project)");

        // انتخاب تصادفی سرور OSM (a, b, c) برای Load Balancing
        var servers = new[] { "a", "b", "c" };
        var random = new Random();
        var server = servers[random.Next(servers.Length)];

        // تلاش برای دانلود با 3 بار Retry
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                var url = $"https://{server}.tile.openstreetmap.org/{z}/{x}/{y}.png";
                var response = await httpClient.GetAsync(url);

                var contentType = response.Content.Headers.ContentType?.MediaType;
                if (response.IsSuccessStatusCode && contentType != null && contentType.StartsWith("image/"))
                {
                    var tileData = await response.Content.ReadAsByteArrayAsync();

                    // ذخیره تایل در کش
                    var directory = Path.GetDirectoryName(cachePath);
                    if (!string.IsNullOrEmpty(directory))
                    {
                        Directory.CreateDirectory(directory);
                        await File.WriteAllBytesAsync(cachePath, tileData);
                    }

                    return Results.File(tileData, "image/png");
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    // تایل وجود ندارد (مثلاً خارج از محدوده)
                    return Results.NotFound();
                }
            }
            catch (TaskCanceledException)
            {
                // Timeout - تلاش مجدد
                if (attempt == 2) throw;
                await Task.Delay(500);
            }
            catch (HttpRequestException)
            {
                // خطای شبکه - تلاش مجدد
                if (attempt == 2) throw;
                await Task.Delay(1000);
            }
        }

        return Results.Problem("Failed to download tile after 3 attempts");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Error loading tile {z}/{x}/{y}: {ex.Message}");

        // برگرداندن یک تایل خالی شفاف به جای خطا
        var emptyTile = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="
        );
        return Results.File(emptyTile, "image/png");
    }
});

// ✅ API برای پاک کردن کش (مفید برای تست)
app.MapDelete("/api/clear-cache", async context =>
{
    try
    {
        var cachePath = Path.Combine(Directory.GetCurrentDirectory(), "TileCache");

        if (Directory.Exists(cachePath))
        {
            Directory.Delete(cachePath, true);
            await context.Response.WriteAsJsonAsync(new
            {
                success = true,
                message = "Cache cleared successfully"
            });
        }
        else
        {
            await context.Response.WriteAsJsonAsync(new
            {
                success = true,
                message = "Cache directory does not exist"
            });
        }
    }
    catch (Exception ex)
    {
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync(new
        {
            success = false,
            message = ex.Message
        });
    }
});

// ✅ API برای نمایش آمار کش
app.MapGet("/api/cache-stats", async context =>
{
    try
    {
        var cachePath = Path.Combine(Directory.GetCurrentDirectory(), "TileCache");

        if (!Directory.Exists(cachePath))
        {
            await context.Response.WriteAsJsonAsync(new
            {
                totalTiles = 0,
                totalSizeMB = 0.0,
                message = "Cache is empty"
            });
            return;
        }

        var files = Directory.GetFiles(cachePath, "*.png", SearchOption.AllDirectories);
        var totalSize = files.Sum(f => new FileInfo(f).Length);

        await context.Response.WriteAsJsonAsync(new
        {
            totalTiles = files.Length,
            totalSizeMB = Math.Round(totalSize / (1024.0 * 1024.0), 2),
            cachePath = cachePath
        });
    }
    catch (Exception ex)
    {
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync(new
        {
            error = ex.Message
        });
    }
});

// ✅ Health Check Endpoint
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    timestamp = DateTime.UtcNow,
    service = "Iran Offline Map"
}));

// ✅ نمایش اطلاعات راه‌اندازی
Console.WriteLine("╔════════════════════════════════════════════╗");
Console.WriteLine("║   🗺️  Iran Offline Map Server Started    ║");
Console.WriteLine("╠════════════════════════════════════════════╣");
Console.WriteLine("║  📍 Main Page:    http://localhost:5000    ║");
Console.WriteLine("║  🧪 Health Check: http://localhost:5000/health");
Console.WriteLine("║  📊 Cache Stats:  http://localhost:5000/api/cache-stats");
Console.WriteLine("║  🗑️  Clear Cache:  DELETE /api/clear-cache ║");
Console.WriteLine("╠════════════════════════════════════════════╣");
Console.WriteLine("║  Press Ctrl+C to stop the server          ║");
Console.WriteLine("╚════════════════════════════════════════════╝");
Console.WriteLine();

app.Run();
