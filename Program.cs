using System.Net;
using System.Text.RegularExpressions;
using Scrapper;
using Scrapper.Models;

// Usage: Scrapper.exe [outputFolder] [--no-images] [--no-csv] [--base-url <url>]
// Without a folder it writes the CSV, catalogo.json (and the images folder) to the current folder.
// The shop app runs it with --no-csv: it only needs catalogo.json and the images.
// The app parses the stage lines ("Fetching items...") and the "  n/total" lines to show
// progress, so keep them in sync with DistributorService.
Console.OutputEncoding = System.Text.Encoding.UTF8;

var noImages = args.Contains("--no-images", StringComparer.OrdinalIgnoreCase);
var noCsv = args.Contains("--no-csv", StringComparer.OrdinalIgnoreCase);
var output = args.Where((a, i) => !a.StartsWith("--") && (i == 0 || !args[i - 1].Equals("--base-url", StringComparison.OrdinalIgnoreCase)))
    .FirstOrDefault() ?? Directory.GetCurrentDirectory();
Directory.CreateDirectory(output);

try
{
    var settings = ScraperSettings.Load(args);
    using var client = new CatalogApiClient(settings.CatalogApiBaseUrl);

    Console.WriteLine("Fetching items...");
    var items = await client.GetItemsAsync();
    Console.WriteLine($"{items.Count} items.");

    // The description (TEXTOS) only comes in the detail call: one call per item,
    // a few at a time so the server is not hammered.
    Console.WriteLine("Fetching details...");
    var texts = new Dictionary<string, string>();
    using var throttle = new SemaphoreSlim(4);
    var done = 0;

    await Task.WhenAll(items.Select(async a =>
    {
        await throttle.WaitAsync();
        try
        {
            var detail = await client.GetDetailAsync(a.ItemId);
            lock (texts) texts[a.ItemId] = detail?.Text ?? "";
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"  Detail {a.ItemId}: {ex.Message}");
        }
        finally
        {
            throttle.Release();
            var n = Interlocked.Increment(ref done);
            if (n % 20 == 0 || n == items.Count)
                Console.WriteLine($"  {n}/{items.Count}");
        }
    }));

    var products = items
        .Select(a => new Product(
            ItemId: a.ItemId,
            Code: Regex.Replace(a.Subtitle, @"^\s*Cod\.\s*", "", RegexOptions.IgnoreCase).Trim(),
            Name: Clean(a.Title),
            Category: Clean(a.Category),
            Description: Clean(texts.GetValueOrDefault(a.ItemId)),
            ListPrice: a.BasePrice,
            WebPrice: Product.WebPriceFor(a.BasePrice, settings.WholesaleFactor),
            InStock: a.Stock.Equals("S", StringComparison.OrdinalIgnoreCase),
            PhotoId: a.PhotoId,
            ImageUrl: a.ShowImage == "S" ? client.ImageUrl(a.PhotoId) : "",
            Alert: Clean(a.Alert),
            PriceText: Clean(a.PriceText),
            CategoryIds: a.CategoryIds.Trim(',')))
        .OrderBy(p => p.Code)
        .ToList();

    if (!noImages)
    {
        Console.WriteLine("Downloading images...");
        var files = await ImageDownloader.DownloadAsync(client, products, output);
        products = products
            .Select(p => p with { ImageFile = files.GetValueOrDefault(p.ItemId, "") })
            .ToList();
    }

    var generatedAt = DateTime.Now;
    if (!noCsv)
    {
        var csv = Path.Combine(output, $"productos-{generatedAt:yyyyMMdd-HHmmss}.csv");
        CsvExporter.Export(csv, products);
        Console.WriteLine(csv);
    }

    var json = JsonExporter.Export(output, products, generatedAt);
    Console.WriteLine(json);
    Console.WriteLine($"Done: {products.Count} products, {products.Count(p => p.InStock)} in stock.");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}

// Strips the HTML the server sends (<br>, entities) and leaves the text on one line.
static string Clean(string? s)
{
    if (string.IsNullOrWhiteSpace(s)) return "";
    s = Regex.Replace(s, @"<br\s*/?>", " | ", RegexOptions.IgnoreCase);
    s = Regex.Replace(s, "<[^>]+>", "");
    s = WebUtility.HtmlDecode(s);
    return Regex.Replace(s, @"\s+", " ").Trim();
}
