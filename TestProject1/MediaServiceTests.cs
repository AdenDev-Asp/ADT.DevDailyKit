using System.Text;
using DDKit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;

namespace DDKit.Tests;

public sealed class MediaServiceTests
{
    [WindowsOnlyFact]
    public async Task SaveImageAsync_CreatesUniqueWebPath_AndDeletesOldImageAfterSaving()
    {
        string webRoot = Path.Combine(Path.GetTempPath(), $"ddkit_media_{Guid.NewGuid():N}");
        string oldFolder = Path.Combine(webRoot, "uploads");
        Directory.CreateDirectory(oldFolder);
        string oldPath = Path.Combine(oldFolder, "old.png");
        await File.WriteAllTextAsync(oldPath, "old image");
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(host => host.WebRootPath).Returns(webRoot);
        var service = new MediaService(environment.Object);
        byte[] content = Encoding.UTF8.GetBytes("sample image data");
        using var contentStream = new MemoryStream(content);
        var upload = new FormFile(contentStream, 0, content.Length, "image", "photo.png");

        try
        {
            string savedPath = await service.SaveImageAsync("uploads", upload, "/uploads/old.png");
            string fullPath = Path.Combine(webRoot, savedPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

            Assert.StartsWith("/uploads/", savedPath);
            Assert.EndsWith("_photo.png", savedPath);
            Assert.True(File.Exists(fullPath));
            Assert.Equal(content, await File.ReadAllBytesAsync(fullPath));
            Assert.False(File.Exists(oldPath));
            Assert.True(await service.DeleteImageAsync(savedPath));
            Assert.False(await service.DeleteImageAsync(savedPath));
        }
        finally
        {
            Directory.Delete(webRoot, recursive: true);
        }
    }

    [WindowsOnlyFact]
    public async Task MediaService_RejectsPathsOutsideWebRoot()
    {
        string webRoot = Path.Combine(Path.GetTempPath(), $"ddkit_media_{Guid.NewGuid():N}");
        Directory.CreateDirectory(webRoot);
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(host => host.WebRootPath).Returns(webRoot);
        var service = new MediaService(environment.Object);
        byte[] content = Encoding.UTF8.GetBytes("sample image data");
        using var contentStream = new MemoryStream(content);
        var upload = new FormFile(contentStream, 0, content.Length, "image", "photo.png");

        try
        {
            await Assert.ThrowsAsync<ArgumentException>(() => service.SaveImageAsync("..\\outside", upload));
            await Assert.ThrowsAsync<ArgumentException>(() => service.SaveImageAsync("uploads", upload, "..\\outside.txt"));
            await Assert.ThrowsAsync<ArgumentException>(() => service.DeleteImageAsync("..\\outside.txt"));
            Assert.Empty(Directory.GetFiles(webRoot, "*", SearchOption.AllDirectories));
        }
        finally
        {
            Directory.Delete(webRoot, recursive: true);
        }
    }
}
