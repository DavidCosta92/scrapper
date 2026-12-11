using System.Text.Json.Serialization;

namespace Scrapper.Models;

// A row exactly as the catalog API returns it from swexecute.php?sql=articulos (paged list).
public sealed class CatalogItem
{
    [JsonPropertyName("ITEMID")] public string ItemId { get; set; } = "";
    [JsonPropertyName("CATEGOS")] public string CategoryIds { get; set; } = "";
    [JsonPropertyName("CATTXT")] public string Category { get; set; } = "";
    [JsonPropertyName("TITULO")] public string Title { get; set; } = "";
    [JsonPropertyName("SUBTIT")] public string Subtitle { get; set; } = "";
    [JsonPropertyName("FOTOID")] public string PhotoId { get; set; } = "";
    [JsonPropertyName("PRBASE")] public decimal? BasePrice { get; set; }
    [JsonPropertyName("STOCK")] public string Stock { get; set; } = "";
    [JsonPropertyName("ALERTA")] public string Alert { get; set; } = "";
    [JsonPropertyName("PRETXT")] public string PriceText { get; set; } = "";
    [JsonPropertyName("SUBPRE")] public string SubPrice { get; set; } = "";
    [JsonPropertyName("VERIMG")] public string ShowImage { get; set; } = "";
}

// A row from swexecute.php?sql=articulo_ficha. The only thing it adds to the list row is TEXTOS.
public sealed class CatalogItemDetail
{
    [JsonPropertyName("ITEMID")] public string ItemId { get; set; } = "";
    [JsonPropertyName("TEXTOS")] public string? Text { get; set; }
}
