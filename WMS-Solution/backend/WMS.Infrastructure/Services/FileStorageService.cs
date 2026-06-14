using Microsoft.Extensions.Configuration;
using WMS.Application.Interfaces;

namespace WMS.Infrastructure.Services;

/// <summary>
/// Filesystem-backed storage. Binary lives under /uploads/{company}/{entity}/{id}; the database
/// stores only metadata (see <c>Attachment</c>).
/// </summary>
public class FileStorageService : IFileStorageService
{
    private readonly string _root;

    public FileStorageService(IConfiguration config)
    {
        _root = config["Storage:Root"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
    }

    public async Task<(string storedPath, long size)> SaveAsync(string company, string entity, Guid entityId, string fileName, Stream content, CancellationToken ct = default)
    {
        var safeCompany = Sanitize(company);
        var safeEntity = Sanitize(entity);
        var dir = Path.Combine(_root, safeCompany, safeEntity, entityId.ToString());
        Directory.CreateDirectory(dir);

        var unique = $"{Guid.NewGuid():N}_{Sanitize(fileName)}";
        var fullPath = Path.Combine(dir, unique);

        await using var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
        await content.CopyToAsync(fs, ct);

        var relative = Path.GetRelativePath(_root, fullPath).Replace('\\', '/');
        return (relative, fs.Length);
    }

    public Task<Stream?> OpenReadAsync(string storedPath, CancellationToken ct = default)
    {
        var full = Path.Combine(_root, storedPath);
        if (!File.Exists(full)) return Task.FromResult<Stream?>(null);
        return Task.FromResult<Stream?>(new FileStream(full, FileMode.Open, FileAccess.Read));
    }

    public void Delete(string storedPath)
    {
        var full = Path.Combine(_root, storedPath);
        if (File.Exists(full)) File.Delete(full);
    }

    private static string Sanitize(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(value.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
    }
}
