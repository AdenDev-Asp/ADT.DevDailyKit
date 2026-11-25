using System.Text.Json;
using Xunit;

namespace DDKit.Tests;

public sealed class JsonServiceTests
{
    private readonly JsonService _service = new();

    [Fact]
    public void SerializeAndDeserialize_RoundTripCaseInsensitively()
    {
        var json = _service.Serialize(new JsonItem { Id = 13, Name = "Ada" });

        JsonItem? result = _service.Deserialize<JsonItem>(json);

        Assert.NotNull(result);
        Assert.Equal(13, result.Id);
        Assert.Equal("Ada", result.Name);
        Assert.Equal("{\"id\":13,\"name\":\"Ada\"}", _service.Serialize(new JsonItem { Id = 13, Name = "Ada" }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Deserialize_ReturnsDefaultForBlankJson(string json)
    {
        Assert.Null(_service.Deserialize<JsonItem>(json));
    }

    [Fact]
    public void Deserialize_ThrowsForInvalidJson()
    {
        Assert.Throws<JsonException>(() => _service.Deserialize<JsonItem>("{"));
    }

    [Fact]
    public void DeserializeList_ReturnsValuesOrEmptyListForBlankAndJsonNull()
    {
        List<JsonItem> items = _service.DeserializeList<JsonItem>("[{\"id\":1,\"name\":\"Grace\"}]");

        var item = Assert.Single(items);
        Assert.Equal(1, item.Id);
        Assert.Equal("Grace", item.Name);
        Assert.Empty(_service.DeserializeList<JsonItem>(" "));
        Assert.Empty(_service.DeserializeList<JsonItem>("null"));
    }

    [Fact]
    public void DeserializeList_ThrowsForInvalidJson()
    {
        Assert.Throws<JsonException>(() => _service.DeserializeList<JsonItem>("["));
    }

    public sealed class JsonItem
    {
        public int Id { get; set; }
        public string? Name { get; set; }
    }
}
