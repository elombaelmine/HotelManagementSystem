using Microsoft.AspNetCore.Components.Forms;

namespace OnlineHotelBooking.Web.Services;

/// <summary>Keeps uploaded photos in the App_Data/uploads folder. The database only stores their address.</summary>
public class PhotoStorage(IWebHostEnvironment environment)
{
    public const long MaxBytes = 5 * 1024 * 1024;

    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png"];

    public static string GetFolder(IWebHostEnvironment environment) =>
        Path.Combine(environment.ContentRootPath, "App_Data", "uploads");

    /// <summary>The reason a file is refused, or null when it is fine.</summary>
    public static string? Check(IBrowserFile file)
    {
        if (!AllowedExtensions.Contains(Path.GetExtension(file.Name).ToLowerInvariant()))
        {
            return $"{file.Name} is not a JPG or PNG image.";
        }

        return file.Size > MaxBytes ? $"{file.Name} is larger than 5 MB." : null;
    }

    /// <summary>Saves the photo and returns the address to show it.</summary>
    public async Task<string> SaveAsync(IBrowserFile file)
    {
        var folder = GetFolder(environment);
        Directory.CreateDirectory(folder);

        // A new random name: two photos can never replace each other.
        var fileName = Guid.NewGuid() + Path.GetExtension(file.Name).ToLowerInvariant();

        await using var source = file.OpenReadStream(MaxBytes);
        await using var target = File.Create(Path.Combine(folder, fileName));
        await source.CopyToAsync(target);

        return $"/uploads/{fileName}";
    }
}
