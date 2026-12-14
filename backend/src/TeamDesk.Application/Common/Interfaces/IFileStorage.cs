namespace TeamDesk.Application.Common.Interfaces;

/// <summary>
/// Where uploaded files are kept. Today: a folder on disk (LocalFileStorage).
/// Tomorrow it could be AWS S3, without changing any service that uses it.
/// </summary>
public interface IFileStorage
{
    /// <returns>The path under which the file was saved.</returns>
    Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken);

    Task<Stream> OpenReadAsync(string path, CancellationToken cancellationToken);

    Task DeleteAsync(string path, CancellationToken cancellationToken);
}
