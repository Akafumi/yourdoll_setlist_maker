using SetlistMaker.Api.Dtos;
using SetlistMaker.Api.Services;
using Xunit;

namespace SetlistMaker.Tests;

public sealed class SetlistDomainHelperTests
{
    [Theory]
    [InlineData("4:06", "04:06")]
    [InlineData("04:06", "04:06")]
    [InlineData("00:44", "00:44")]
    [InlineData("12:59", "12:59")]
    public void TryNormalizeTimeText_ValidInputs_NormalizesCorrectly(string input, string expected)
    {
        var ok = SetlistDomainHelper.TryNormalizeTimeText(input, out var normalized, out var error);

        Assert.True(ok);
        Assert.Equal(expected, normalized);
        Assert.Equal(string.Empty, error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("04:60")]
    [InlineData("abc")]
    [InlineData("4")]
    public void TryNormalizeTimeText_InvalidInputs_ReturnsFalse(string input)
    {
        var ok = SetlistDomainHelper.TryNormalizeTimeText(input, out _, out var error);

        Assert.False(ok);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void BuildSetlistItems_AssignsSequentialNumbersAndDefaultTriggers()
    {
        var requests = new[]
        {
            new SetlistItemRequest(10, "SE", "00:44", "", "", "影ナレあり", "バチバチ系"),
            new SetlistItemRequest(10, "SE", "00:44", "2", null, "", ""),
            new SetlistItemRequest(999, "限定曲", "03:30", "3", "板付", "返し大きめ", "白")
        };

        var validIds = new HashSet<int> { 10 };
        var result = SetlistDomainHelper.BuildSetlistItems(requests, validIds);

        Assert.Equal(3, result.Count);
        Assert.Equal(1, result[0].SortOrder);
        Assert.Equal("音先", result[0].TriggerType);
        Assert.Equal("1", result[0].Track);
        Assert.Equal(10, result[0].SongId);

        Assert.Equal(2, result[1].SortOrder);
        Assert.Equal("連続", result[1].TriggerType);
        Assert.Equal("2", result[1].Track);
        Assert.Equal(10, result[1].SongId);

        Assert.Equal(3, result[2].SortOrder);
        Assert.Equal("板付", result[2].TriggerType);
        Assert.Null(result[2].SongId);
    }
}
