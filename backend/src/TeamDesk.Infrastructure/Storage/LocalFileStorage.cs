using Microsoft.Extensions.Options;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Common.Interfaces;

namespace TeamDesk.Infrastructure.Storage;

public class StorageOptions
{
    public const string SectionName = "Storage";

    public string RootPath { get; set; } = "uploads";
}

/// <summary>Saves files in a folder, grouped by month: uploads/2026/12/&lt;guid&gt;.png</summary>
public class LocalFileStorage(IOptions<StorageOptions> options, IClock clock) : IFileStorage
{
    private readonly string _root = Path.GetFullPath(options.Value.RootPath);

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var relativePath = Path.Combine(now.Year.ToString(), now.Month.ToString("00"), $"{Guid.NewGuid():N}{extension}");
        var fullPath = ToFullPath(relativePath);

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await using var file = File.Create(fullPath);
        await content.CopyToAsync(file, cancellationToken);

        return relativePath.Replace('\\', '/');
    }

    public Task<Stream> OpenReadAsync(string path, CancellationToken cancellationToken)
    {
        var fullPath = ToFullPath(path);
        if (!File.Exists(fullPath))
        {
            throw new NotFoundException("File not found.");
        }

        return Task.FromResult<Stream>(File.OpenRead(fullPath));
    }

    public Task DeleteAsync(string path, CancellationToken cancellationToken)
    {
        var fullPath = ToFullPath(path);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    // Extra safety: a path can never point outside the uploads folder.
    private string ToFullPath(string relativePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, relativePath));
        if (!fullPath.StartsWith(_root, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Invalid file path.");
        }

        return fullPath;
    }
}
