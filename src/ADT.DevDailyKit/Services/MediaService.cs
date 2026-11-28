using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace DDKit;

/// <summary>Stores and deletes files within the host application's web root.</summary>
public interface IMediaService
{
    /// <summary>Saves an uploaded image in a web-root-relative folder and optionally removes its previous path.</summary>
    /// <param name="folderPath">The destination folder relative to <c>wwwroot</c>.</param>
    /// <param name="newImageFile">The uploaded image to save.</param>
    /// <param name="oldImagePath">An optional previous web-root-relative path, such as <c>/images/old.png</c>.</param>
    /// <param name="cancellationToken">A token used to cancel the copy operation.</param>
    /// <returns>The new image path as a web-root-relative URL.</returns>
    Task<string> SaveImageAsync(
        string folderPath,
        IFormFile? newImageFile,
        string? oldImagePath = null,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes an image stored under the host application's web root.</summary>
    /// <param name="imageFullPath">The web-root-relative path, such as <c>/images/example.png</c>.</param>
    /// <param name="cancellationToken">A token used to cancel the delete operation.</param>
    /// <returns><see langword="true"/> if a file was deleted; otherwise <see langword="false"/> if it did not exist.</returns>
    Task<bool> DeleteImageAsync(string imageFullPath, CancellationToken cancellationToken = default);
}

/// <summary>Default implementation of <see cref="IMediaService"/> using the application's web root.</summary>
public sealed class MediaService : IMediaService
{
    private readonly string? _webRootPath;

    /// <summary>Initializes a new instance of the <see cref="MediaService"/> class.</summary>
    /// <param name="environment">The hosting environment that provides the web root path, when available.</param>
    public MediaService(IWebHostEnvironment? environment = null)
    {
        if (!string.IsNullOrWhiteSpace(environment?.WebRootPath))
            _webRootPath = Path.GetFullPath(environment.WebRootPath);
    }

    /// <inheritdoc />
    public async Task<string> SaveImageAsync(
        string folderPath,
        IFormFile? newImageFile,
        string? oldImagePath = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folderPath);
        ArgumentNullException.ThrowIfNull(newImageFile);
        if (newImageFile.Length <= 0)
            throw new ArgumentException("The uploaded image is empty.", nameof(newImageFile));
        if (!string.IsNullOrWhiteSpace(oldImagePath))
            _ = GetWebRootPath(oldImagePath);

        string webRootPath = _webRootPath ?? throw new InvalidOperationException("Media operations require a configured ASP.NET Core web root.");
        string destinationFolder = GetWebRootPath(folderPath);
        Directory.CreateDirectory(destinationFolder);

        string fileName = $"{Guid.NewGuid():N}_{Path.GetFileName(newImageFile.FileName)}";
        string destinationPath = GetWebRootPath(Path.Combine(folderPath, fileName));

        try
        {
            await using (var stream = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await newImageFile.CopyToAsync(stream, cancellationToken).ConfigureAwait(false);
            }
        }
        catch
        {
            if (File.Exists(destinationPath))
                File.Delete(destinationPath);
            throw;
        }

        if (!string.IsNullOrWhiteSpace(oldImagePath))
            await DeleteImageAsync(oldImagePath, cancellationToken).ConfigureAwait(false);

        string relativePath = Path.GetRelativePath(webRootPath, destinationPath)
            .Replace(Path.DirectorySeparatorChar, '/');
        return $"/{relativePath}";
    }

    /// <inheritdoc />
    public Task<bool> DeleteImageAsync(string imageFullPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imageFullPath);
        cancellationToken.ThrowIfCancellationRequested();

        string fullPath = GetWebRootPath(imageFullPath);
        if (!File.Exists(fullPath))
            return Task.FromResult(false);

        File.Delete(fullPath);
        return Task.FromResult(true);
    }

    private string GetWebRootPath(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        if (_webRootPath is null)
            throw new InvalidOperationException("Media operations require a configured ASP.NET Core web root.");
        string normalizedPath = relativePath.TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string fullPath = Path.GetFullPath(Path.Combine(_webRootPath, normalizedPath));
        string relativeToRoot = Path.GetRelativePath(_webRootPath, fullPath);

        if (Path.IsPathRooted(relativeToRoot) ||
            relativeToRoot.Equals("..", StringComparison.Ordinal) ||
            relativeToRoot.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
            relativeToRoot.StartsWith($"..{Path.AltDirectorySeparatorChar}", StringComparison.Ordinal))
        {
            throw new ArgumentException("The path must remain within the application's web root.", nameof(relativePath));
        }

        return fullPath;
    }
}
