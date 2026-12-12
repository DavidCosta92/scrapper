namespace Scrapper.Models;

// A normalized product, ready to export.
public sealed record Product(
    string ItemId,
    string Code,
    string Name,
    string Category,
    string Description,
    decimal? ListPrice,
    decimal? WebPrice,
    bool InStock,
    string PhotoId,
    string ImageUrl,
    string Alert,
    string PriceText,
    string CategoryIds,
    string ImageFile = "")
{
    // List price multiplied by the wholesale factor, rounded to cents.
    public static decimal? WebPriceFor(decimal? listPrice, decimal wholesaleFactor) =>
        listPrice is null ? null : Math.Round(listPrice.Value * wholesaleFactor, 2);
}
