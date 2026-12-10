using System.Text.Json;

namespace Scrapper;

// Settings read from scraper.settings.json next to the executable. The file is not in
// source control: it holds the distributor's catalog API address, which is private.
// See scraper.settings.example.json for the expected shape.
public sealed class ScraperSettings
{
    public const string FileName = "scraper.settings.json";

    // Base address of the catalog API, ending in '/'.
    public string CatalogApiBaseUrl { get; set; } = "";

    // Multiplier applied to the list price to get the web price (1 = unchanged).
    public decimal WholesaleFactor { get; set; } = 1m;

    // --base-url on the command line overrides the file (handy for testing).
    public static ScraperSettings Load(string[] args)
    {
        var path = Path.Combine(AppContext.BaseDirectory, FileName);
        var settings = File.Exists(path)
            ? JsonSerializer.Deserialize<ScraperSettings>(File.ReadAllText(path),
                  new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip })
              ?? new ScraperSettings()
            : new ScraperSettings();

        var i = Array.FindIndex(args, a => a.Equals("--base-url", StringComparison.OrdinalIgnoreCase));
        if (i >= 0 && i + 1 < args.Length)
            settings.CatalogApiBaseUrl = args[i + 1];

        if (string.IsNullOrWhiteSpace(settings.CatalogApiBaseUrl))
            throw new InvalidOperationException(
                $"Missing CatalogApiBaseUrl: create {path} (see {Path.GetFileNameWithoutExtension(FileName)}.example.json) or pass --base-url.");

        if (!settings.CatalogApiBaseUrl.EndsWith('/'))
            settings.CatalogApiBaseUrl += "/";
        return settings;
    }
}
