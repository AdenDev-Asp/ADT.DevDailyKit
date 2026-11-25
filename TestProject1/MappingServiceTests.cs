using Xunit;

namespace DDKit.Tests;

public sealed class MappingServiceTests
{
    private readonly MappingService _service = new();

    [Fact]
    public void Map_CreatesDestinationAndConvertsMatchingProperties()
    {
        var source = new MappingSource { Id = 9, Name = "Ada", State = "Ready", Unmapped = "ignored" };

        MappingDestination result = _service.Map<MappingSource, MappingDestination>(source);

        Assert.Equal(9, result.Id);
        Assert.Equal("Ada", result.Name);
        Assert.Equal(MappingState.Ready, result.State);
        Assert.Equal("ignored", result.Unmapped);
        Assert.Null(result.Other);
    }

    [Fact]
    public void Map_IntoExistingDestination_MapsNullPropertiesAndLeavesNonNullableValueAsIs()
    {
        var source = new MappingSource { Name = null, OptionalCount = null, State = null };
        var destination = new MappingDestination { Name = "Existing", OptionalCount = 5, Id = 12, State = MappingState.Closed, Other = "keep" };

        MappingDestination result = _service.Map<MappingSource, MappingDestination>(source, destination);

        Assert.Same(destination, result);
        Assert.Null(result.Name);
        Assert.Null(result.OptionalCount);
        Assert.Equal(MappingState.Closed, result.State);
        Assert.Equal("keep", result.Other);
        Assert.Equal(0, result.Id);
    }

    [Fact]
    public void Map_CopiesNullValuesIntoNullableAndReferenceProperties()
    {
        var source = new MappingSource { Name = null, OptionalCount = null };
        var destination = new MappingDestination { Name = "Existing", OptionalCount = 5 };

        _service.Map<MappingSource, MappingDestination>(source, destination);

        Assert.Null(destination.Name);
        Assert.Null(destination.OptionalCount);
    }

    [Fact]
    public void Map_NullSourceLeavesProvidedDestinationUnchanged()
    {
        MappingSource? source = null;
        var destination = new MappingDestination { Id = 3, Name = "unchanged" };

        MappingDestination result = _service.Map<MappingSource?, MappingDestination>(source, destination);

        Assert.Same(destination, result);
        Assert.Equal(3, result.Id);
        Assert.Equal("unchanged", result.Name);
    }

    [Fact]
    public void Map_ThrowsForNullDestination()
    {
        Assert.Throws<ArgumentNullException>(() => _service.Map<MappingSource, MappingDestination>(new MappingSource(), null!));
    }

    [Fact]
    public void MapList_MapsEveryItemAndReturnsEmptyListForEmptySource()
    {
        var result = _service.MapList<MappingSource, MappingDestination>(new[]
        {
            new MappingSource { Id = 1, State = "Ready" },
            new MappingSource { Id = 2, State = "Closed" }
        });

        Assert.Collection(result,
            first => { Assert.Equal(1, first.Id); Assert.Equal(MappingState.Ready, first.State); },
            second => { Assert.Equal(2, second.Id); Assert.Equal(MappingState.Closed, second.State); });
        Assert.Empty(_service.MapList<MappingSource, MappingDestination>(Array.Empty<MappingSource>()));
    }

    [Fact]
    public void MapList_ThrowsForNullSource()
    {
        Assert.Throws<ArgumentNullException>(() => _service.MapList<MappingSource, MappingDestination>(null!));
    }

    public sealed class MappingSource
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? State { get; set; }
        public int? OptionalCount { get; set; }
        public string? Unmapped { get; set; }
    }

    public sealed class MappingDestination
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public MappingState State { get; set; }
        public int? OptionalCount { get; set; }
        public string? Other { get; set; }
        public string? Unmapped { get; set; }
    }

    public enum MappingState
    {
        Ready,
        Closed
    }
}
