using System.Diagnostics;
using System.Text.Json;
using Microsoft.Maui.Storage;

namespace FoodGuideApp.Services;

internal static class JsonFileCache
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static async Task<T?> LoadAsync<T>(string fileName) where T : class
    {
        try
        {
            var path = Path.Combine(FileSystem.AppDataDirectory, fileName);
            if (!File.Exists(path))
                return null;

            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete, bufferSize: 4096, useAsync: true);
            return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[CACHE LOAD] {fileName}: {ex.Message}");
            return null;
        }
    }

    public static async Task<bool> SaveAsync<T>(string fileName, T data)
    {
        string? tempPath = null;
        try
        {
            var directory = FileSystem.AppDataDirectory;
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, fileName);
            tempPath = $"{path}.{Guid.NewGuid():N}.tmp";

            await using (var stream = File.Create(tempPath, bufferSize: 4096, FileOptions.Asynchronous))
            {
                await JsonSerializer.SerializeAsync(stream, data, JsonOptions).ConfigureAwait(false);
            }

            // Readers can keep using the previous snapshot until the new file is complete.
            File.Move(tempPath, path, overwrite: true);
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[CACHE SAVE] {fileName}: {ex.Message}");
            try
            {
                if (tempPath is not null)
                    File.Delete(tempPath);
            }
            catch (Exception cleanupError)
            {
                Debug.WriteLine($"[CACHE CLEANUP] {fileName}: {cleanupError.Message}");
            }

            return false;
        }
    }
}
