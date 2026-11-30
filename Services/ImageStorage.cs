namespace hoteles.Services;

// Guarda las imágenes en wwwroot/uploads. En la base de datos solo se guarda el nombre del archivo.
public class ImageStorage
{
    private readonly string webRootPath;
    private readonly long maxFileSizeBytes;
    private readonly ILogger<ImageStorage> logger;

    public ImageStorage(IWebHostEnvironment environment, IConfiguration configuration, ILogger<ImageStorage> logger)
    {
        webRootPath = environment.WebRootPath;
        maxFileSizeBytes = configuration.GetValue<long>("FileUploads:MaxFileSizeBytes", 5 * 1024 * 1024);
        this.logger = logger;
    }

    // valida la imagen y la guarda con un nombre nuevo: nunca se usa el nombre que envía el navegador
    public ImageUploadResult Save(IFormFile file, ImageFolder folder)
    {
        if (file.Length == 0)
        {
            return ImageUploadResult.Failure("El archivo está vacío.");
        }

        if (file.Length > maxFileSizeBytes)
        {
            return ImageUploadResult.Failure($"La imagen no puede superar {maxFileSizeBytes / 1024 / 1024} MB.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".gif" or ".webp"))
        {
            return ImageUploadResult.Failure("Solo se permiten imágenes JPG, PNG, GIF o WEBP.");
        }

        if (!HasImageSignature(file, extension))
        {
            return ImageUploadResult.Failure("El contenido del archivo no parece una imagen válida.");
        }

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var directory = GetDirectory(folder);
        var path = Path.Combine(directory, fileName);

        try
        {
            Directory.CreateDirectory(directory);
            using var output = new FileStream(path, FileMode.CreateNew);
            file.CopyTo(output);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogError(exception, "No se pudo guardar la imagen {Path}", path);
            Delete(fileName, folder); // por si quedó a medias
            return ImageUploadResult.Failure("No se pudo guardar la imagen. Inténtalo de nuevo.");
        }

        return ImageUploadResult.Success(fileName);
    }

    public void Delete(string? fileName, ImageFolder folder)
    {
        if (!IsSafeFileName(fileName))
        {
            return;
        }

        var path = Path.Combine(GetDirectory(folder), fileName!);
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // un archivo que sobra no debe romper la petición
            logger.LogWarning(exception, "No se pudo borrar la imagen {Path}", path);
        }
    }

    // dirección web de la imagen, o null si no hay
    public string? GetUrl(string? fileName, ImageFolder folder)
    {
        if (!IsSafeFileName(fileName))
        {
            return null;
        }

        return $"/uploads/{FolderName(folder)}/{fileName}";
    }

    private string GetDirectory(ImageFolder folder) => Path.Combine(webRootPath, "uploads", FolderName(folder));

    private static string FolderName(ImageFolder folder) => folder.ToString().ToLowerInvariant();

    // un nombre sin carpetas: así no se puede salir de wwwroot/uploads
    private static bool IsSafeFileName(string? fileName) =>
        !string.IsNullOrWhiteSpace(fileName) && Path.GetFileName(fileName) == fileName;

    // comprueba los primeros bytes: cambiar la extensión de un archivo no lo convierte en imagen
    private static bool HasImageSignature(IFormFile file, string extension)
    {
        var header = new byte[12];
        using var input = file.OpenReadStream();
        var length = input.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
        var bytes = header.AsSpan(0, length);

        return extension switch
        {
            ".jpg" or ".jpeg" => bytes.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }),
            ".png" => bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".gif" => bytes.StartsWith("GIF87a"u8) || bytes.StartsWith("GIF89a"u8),
            ".webp" => length == 12 && bytes.StartsWith("RIFF"u8) && bytes[8..].SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}
