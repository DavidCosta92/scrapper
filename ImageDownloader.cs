using Scrapper.Models;

namespace Scrapper;

// Downloads the images to <output>/imagenes/<Code>.<ext>. The folder is the same on every
// run and every run downloads all images again, overwriting the previous ones.
public static class ImageDownloader
{
    // Folder name kept in Spanish: the installed app already stores images there.
    public const string Folder = "imagenes";

    // Returns, by ItemId, the path (relative to the output folder) of each image saved to disk.
    public static async Task<Dictionary<string, string>> DownloadAsync(
        CatalogApiClient client, IReadOnlyList<Product> products, string output)
    {
        var dir = Path.Combine(output, Folder);
        Directory.CreateDirectory(dir);

        var files = new Dictionary<string, string>();
        using var throttle = new SemaphoreSlim(4);
        int downloaded = 0, failed = 0, done = 0;
        var withPhoto = products.Where(p => p.PhotoId != "").ToList();

        await Task.WhenAll(withPhoto.Select(async p =>
        {
            await throttle.WaitAsync();
            try
            {
                var name = FileNameFor(p.Code);
                var (data, extension) = await client.GetImageAsync(p.PhotoId);
                var path = Path.Combine(dir, name + extension);

                // If it was saved before with another extension, delete it so there are no duplicates.
                foreach (var other in CatalogApiClient.ImageExtensions.Where(e => e != extension))
                    File.Delete(Path.Combine(dir, name + other));

                await File.WriteAllBytesAsync(path, data);
                Interlocked.Increment(ref downloaded);

                lock (files) files[p.ItemId] = Path.Combine(Folder, Path.GetFileName(path));
            }
            catch (Exception ex)
            {
                Interlocked.Increment(ref failed);
                Console.Error.WriteLine($"  Image {p.Code} ({p.PhotoId}): {ex.Message}");
            }
            finally
            {
                throttle.Release();
                var n = Interlocked.Increment(ref done);
                if (n % 50 == 0 || n == withPhoto.Count)
                    Console.WriteLine($"  {n}/{withPhoto.Count}");
            }
        }));

        Console.WriteLine($"Images: {downloaded} downloaded, {failed} failed.");
        return files;
    }

    // The product code as a file name, without invalid characters.
    private static string FileNameFor(string code)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(code.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
    }
}
