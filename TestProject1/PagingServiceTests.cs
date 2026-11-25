using Xunit;

namespace DDKit.Tests;

public sealed class PagingServiceTests
{
    [Fact]
    public void Normalize_ClampsPageAndSizeAndCalculatesWindow()
    {
        var service = new PagingService(defaultPageSize: 4, maxPageSize: 12);

        Assert.Equal(new PageWindow(1, 4, 0, 4), service.Normalize(0, 0));
        Assert.Equal(new PageWindow(3, 12, 24, 12), service.Normalize(3, 30));
        Assert.Equal(new PageWindow(2, 3, 3, 3), service.Normalize(2, 30, maxPageSize: 3));
    }

    [Fact]
    public void Constructor_EnsuresPositiveDefaultAndMaximumAtLeastDefault()
    {
        var service = new PagingService(defaultPageSize: 0, maxPageSize: -1);

        Assert.Equal(new PageWindow(1, 1, 0, 1), service.Normalize(1, 1));
        Assert.Equal(new PageWindow(1, 1, 0, 1), service.Normalize(1, 10));
    }

    [Fact]
    public void Paginate_ReturnsRequestedItemsAndMetadata()
    {
        var service = new PagingService(defaultPageSize: 10, maxPageSize: 100);

        PagedResult<int> result = service.Paginate(Enumerable.Range(1, 25), pageNumber: 2, pageSize: 10);

        Assert.Equal(2, result.PageNumber);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(Enumerable.Range(11, 10), result.Items);
    }

    [Fact]
    public void Paginate_HandlesEmptySourceAndOutOfRangePage()
    {
        var service = new PagingService();

        PagedResult<int> empty = service.Paginate(Array.Empty<int>());
        PagedResult<int> outOfRange = service.Paginate(new[] { 1, 2 }, pageNumber: 5, pageSize: 1);

        Assert.Empty(empty.Items);
        Assert.Equal(0, empty.TotalCount);
        Assert.Equal(0, empty.TotalPages);
        Assert.Empty(outOfRange.Items);
        Assert.Equal(2, outOfRange.TotalCount);
        Assert.Equal(2, outOfRange.TotalPages);
    }

    [Fact]
    public void Paginate_ThrowsForNullSource()
    {
        Assert.Throws<ArgumentNullException>(() => new PagingService().Paginate<int>(null!));
    }
}
