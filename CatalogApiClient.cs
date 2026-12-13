using System.Text.Json;
using Scrapper.Models;

namespace Scrapper;

// Client for the distributor's public catalog JSON API. It makes the same calls as the
// shop's web front end, without logging in. The base address comes from ScraperSettings.
public sealed class CatalogApiClient : IDisposable
{
    // Every extension GetImageAsync can return.
    public static readonly string[] ImageExtensions = [".jpg", ".png", ".webp", ".gif"];

    private readonly HttpClient _http;
    private readonly string _baseUrl;

    public CatalogApiClient(string baseUrl)
    {
        _baseUrl = baseUrl;
        _http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(60) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Scrapper/1.0");
    }

    // Fetches the whole catalog, paging with rows/skip until a short page comes back.
    public async Task<List<CatalogItem>> GetItemsAsync(int rows = 100, CancellationToken ct = default)
    {
        var all = new List<CatalogItem>();
        var seen = new HashSet<string>();

        for (var skip = 0; ; skip += rows)
        {
            var page = await PostAsync<CatalogItem>("articulos", new()
            {
                ["txtbuscar"] = "",
                ["catego"] = "",
                ["chkcatego"] = "",
                ["orden"] = "",
                ["ver"] = "",
                ["nocache"] = "",
                ["rows"] = rows.ToString(),
                ["skip"] = skip.ToString(),
            }, ct);

            // If the server ignores skip and repeats rows, stop instead of looping forever.
            var added = page.Where(a => seen.Add(a.ItemId)).ToList();
            all.AddRange(added);
            Console.WriteLine($"  skip={skip}: {page.Count} rows ({added.Count} new)");

            if (page.Count < rows || added.Count == 0)
                return all;
        }
    }

    public async Task<CatalogItemDetail?> GetDetailAsync(string itemId, CancellationToken ct = default)
    {
        var rows = await PostAsync<CatalogItemDetail>("articulo_ficha", new() { ["itemid"] = itemId }, ct);
        return rows.FirstOrDefault();
    }

    // Full-size image URL; with auto=N the server resizes it to N px.
    public string ImageUrl(string photoId, int? auto = null) =>
        string.IsNullOrEmpty(photoId)
            ? ""
            : $"{_baseUrl}imagen.php?fotoid={Uri.EscapeDataString(photoId)}" + (auto is null ? "" : $"&auto={auto}");

    // Downloads the original image; returns the bytes and an extension based on the Content-Type.
    public async Task<(byte[] Data, string Extension)> GetImageAsync(string photoId, CancellationToken ct = default)
    {
        using var resp = await _http.GetAsync(ImageUrl(photoId), ct);
        resp.EnsureSuccessStatusCode();

        var extension = resp.Content.Headers.ContentType?.MediaType switch
        {
            "image/png" => ".png",
            "image/webp" => ".webp",
            "image/gif" => ".gif",
            _ => ".jpg",
        };
        return (await resp.Content.ReadAsByteArrayAsync(ct), extension);
    }

    private async Task<List<T>> PostAsync<T>(string query, Dictionary<string, string> form, CancellationToken ct)
    {
        using var resp = await _http.PostAsync($"swexecute.php?sql={query}", new FormUrlEncodedContent(form), ct);
        resp.EnsureSuccessStatusCode();

        var body = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(body);

        // A successful call returns an array; anything else is a server error.
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException($"Unexpected response from '{query}': {Truncate(body, 300)}");

        return doc.RootElement.Deserialize<List<T>>() ?? [];
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max] + "...";

    public void Dispose() => _http.Dispose();
}
