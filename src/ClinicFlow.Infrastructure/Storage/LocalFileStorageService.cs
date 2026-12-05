using ClinicFlow.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace ClinicFlow.Infrastructure.Storage;

public sealed class LocalFileStorageService(IConfiguration configuration) : IFileStorageService
{
    private readonly string _root = configuration["Storage:LocalRoot"] ?? Path.Combine(AppContext.BaseDirectory, "storage", "imaging");

    public async Task<string> SaveAsync(Guid clinicId, Guid patientId, string fileName, Stream content, CancellationToken ct = default)
    {
        var safeFileName = Path.GetFileName(fileName);
        var uniqueName = $"{Guid.CreateVersion7()}_{safeFileName}";
        var relativeKey = Path.Combine(clinicId.ToString("N"), patientId.ToString("N"), uniqueName);
        var fullPath = Path.Combine(_root, relativeKey);

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await using var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(fs, ct);

        return relativeKey.Replace('\\', '/');
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct = default)
    {
        var sanitized = storageKey.Replace("..", string.Empty).TrimStart('/');
        var fullPath = Path.GetFullPath(Path.Combine(_root, sanitized));
        if (!fullPath.StartsWith(Path.GetFullPath(_root), StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
            return Task.FromResult<Stream?>(null);

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult<Stream?>(stream);
    }
}
