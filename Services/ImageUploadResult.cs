namespace hoteles.Services;

// resultado de guardar una imagen: o el nombre del archivo o un mensaje de error
public record ImageUploadResult(string? FileName = null, string? Error = null)
{
    public bool Succeeded => FileName != null;

    public static ImageUploadResult Success(string fileName) => new(fileName);

    public static ImageUploadResult Failure(string error) => new(Error: error);
}
