using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Scrapper.Models;

namespace Scrapper;

// Exports the catalog to JSON (catalogo.json, fixed name) for the shop app to import.
// It includes the generation time, which the app shows as "last sync".
// The file name and the JSON keys stay in Spanish: they are the contract with the
// installed app, which can re-import a file written by an older version.
public static class JsonExporter
{
    public const string FileName = "catalogo.json";

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string Export(string output, IEnumerable<Product> products, DateTime generatedAt)
    {
        var catalog = new CatalogFile(generatedAt, products.Select(p => new CatalogFileItem(
            p.ItemId, p.Code, p.Name, p.Category, p.Description, p.ListPrice, p.WebPrice, p.InStock,
            // Relative to the output folder, always with '/'.
            p.ImageFile.Replace('\\', '/'),
            p.Alert, p.PriceText)).ToList());

        // Written to a temp file and swapped at the end: if something fails halfway,
        // the previous catalog stays intact.
        var path = Path.Combine(output, FileName);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(catalog, Options), new UTF8Encoding(false));
        File.Move(tmp, path, overwrite: true);
        return path;
    }

    private sealed record CatalogFile(
        [property: JsonPropertyName("generado")] DateTime GeneratedAt,
        [property: JsonPropertyName("productos")] List<CatalogFileItem> Products);

    private sealed record CatalogFileItem(
        [property: JsonPropertyName("itemId")] string ItemId,
        [property: JsonPropertyName("codigo")] string Code,
        [property: JsonPropertyName("nombre")] string Name,
        [property: JsonPropertyName("categoria")] string Category,
        [property: JsonPropertyName("descripcion")] string Description,
        [property: JsonPropertyName("precio")] decimal? ListPrice,
        [property: JsonPropertyName("precioWeb")] decimal? WebPrice,
        [property: JsonPropertyName("conStock")] bool InStock,
        [property: JsonPropertyName("imagenArchivo")] string ImageFile,
        [property: JsonPropertyName("alerta")] string Alert,
        [property: JsonPropertyName("precioTexto")] string PriceText);
}
