namespace BookingApiServer.Services;

public class ImageStorageService(IConfiguration config, ILogger<ImageStorageService> logger)
{
    public string StoragePath
    {
        get
        {
            var path = config["Storage:ImagesPath"] ?? Path.Combine("uploads", "images");
            return Path.IsPathRooted(path) ? path : Path.Combine(Directory.GetCurrentDirectory(), path);
        }
    }

    public async Task<string> SaveAsync(IFormFile file)
    {
        Directory.CreateDirectory(StoragePath);

        var ext      = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(StoragePath, fileName);

        await using var stream = File.Create(fullPath);
        await file.CopyToAsync(stream);

        logger.LogInformation("Image saved: {FileName}", fileName);
        return fileName;
    }

    public bool Exists(string fileName) =>
        File.Exists(Path.Combine(StoragePath, fileName));

    public void Delete(string fileName)
    {
        var fullPath = Path.Combine(StoragePath, fileName);
        if (!File.Exists(fullPath)) return;
        File.Delete(fullPath);
        logger.LogInformation("Image deleted: {FileName}", fileName);
    }
}