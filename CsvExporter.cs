using System.Globalization;
using System.Text;
using Scrapper.Models;

namespace Scrapper;

// Exports to CSV using the system culture's list separator and decimal mark, so Excel
// opens it in columns with a double click (in es-AR: ';' and ','). The headers are in
// Spanish because the file is meant to be read by people.
public static class CsvExporter
{
    public static void Export(string path, IEnumerable<Product> products)
    {
        var culture = CultureInfo.CurrentCulture;
        var sep = culture.TextInfo.ListSeparator;

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(sep,
            "ItemId", "Codigo", "Nombre", "Categoria", "Descripcion", "Precio", "precio-web", "Stock",
            "FotoId", "ImagenUrl", "ImagenArchivo", "Alerta", "PrecioTexto", "Categorias"));

        foreach (var p in products)
        {
            sb.AppendLine(string.Join(sep,
                Field(p.ItemId, sep),
                Field(p.Code, sep),
                Field(p.Name, sep),
                Field(p.Category, sep),
                Field(p.Description, sep),
                Field(p.ListPrice?.ToString("0.##", culture), sep),
                Field(p.WebPrice?.ToString("0.##", culture), sep),
                p.InStock ? "S" : "N",
                Field(p.PhotoId, sep),
                Field(p.ImageUrl, sep),
                Field(p.ImageFile, sep),
                Field(p.Alert, sep),
                Field(p.PriceText, sep),
                Field(p.CategoryIds, sep)));
        }

        // UTF-8 with BOM so Excel keeps accents and Ñ.
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }

    // Quotes a field when it contains the separator, quotes or line breaks.
    private static string Field(string? s, string sep)
    {
        s ??= string.Empty;
        if (s.Contains(sep) || s.Contains('"') || s.Contains('\n') || s.Contains('\r'))
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }
}
