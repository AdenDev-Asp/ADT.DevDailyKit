using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace DDKit.Tests;

public sealed class EnumServiceTests
{
    private readonly EnumService _service = new();

    [Fact]
    public void GetName_UsesDisplayNameOrMemberName()
    {
        Assert.Equal("Ready label", _service.GetName(SampleState.Ready));
        Assert.Equal("Closed", _service.GetName(SampleState.Closed));
    }

    [Fact]
    public void GetName_UsesLocalizedDisplayKeyThenFallsBackToMemberName()
    {
        var localizer = new Mock<IStringLocalizer>();
        localizer.Setup(value => value["Ready label"]).Returns(new LocalizedString("Ready label", "Ready localized"));
        localizer.Setup(value => value["Closed"]).Returns(new LocalizedString("Closed", "", resourceNotFound: true));

        Assert.Equal("Ready localized", _service.GetName(SampleState.Ready, localizer.Object));
        Assert.Equal("Closed", _service.GetName(SampleState.Closed, localizer.Object));
    }

    [Fact]
    public void GetValue_ReturnsUnderlyingInteger()
    {
        Assert.Equal(5, _service.GetValue(SampleState.Ready));
    }

    [Fact]
    public void GetOptions_ProvidesDisplayAndNumericValues_AndHonorsExclusions()
    {
        IReadOnlyList<EnumOption> options = _service.GetOptions<SampleState>(exclude: SampleState.Closed);

        var option = Assert.Single(options);
        Assert.Equal(5, option.Value);
        Assert.Equal(nameof(SampleState.Ready), option.Name);
        Assert.Equal("Ready label", option.DisplayName);
    }

    [Fact]
    public void GetList_ProducesSelectListItems_AndHonorsExclusions()
    {
        IEnumerable<SelectListItem> items = _service.GetList<SampleState>(exclude: SampleState.Ready);

        var item = Assert.Single(items);
        Assert.Equal("8", item.Value);
        Assert.Equal("Closed", item.Text);
    }

    public enum SampleState
    {
        [Display(Name = "Ready label")]
        Ready = 5,
        Closed = 8
    }
}
