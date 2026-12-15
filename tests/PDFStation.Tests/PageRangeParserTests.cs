using PDFStation.Core.Pdf;
using Xunit;

namespace PDFStation.Tests;

public class PageRangeParserTests
{
    [Fact]
    public void ParsesMixedRangesInOrder()
    {
        var pages = PageRangeParser.Parse("1-3,5,8-", 10);
        Assert.Equal(new[] { 0, 1, 2, 4, 7, 8, 9 }, pages);
    }

    [Fact]
    public void OpenStartRangeMeansFirstPage()
    {
        Assert.Equal(new[] { 0, 1 }, PageRangeParser.Parse("-2", 5));
    }

    [Theory]
    [InlineData("")]
    [InlineData("11")]
    [InlineData("0")]
    [InlineData("3-1")]
    [InlineData("1-2-3")]
    [InlineData("abc")]
    public void RejectsInvalidInput(string text)
    {
        Assert.Throws<FormatException>(() => PageRangeParser.Parse(text, 10));
    }

    [Fact]
    public void ParseGroupsSplitsOnSemicolon()
    {
        var groups = PageRangeParser.ParseGroups("1-2;3", 5);
        Assert.Equal(2, groups.Count);
        Assert.Equal(new[] { 0, 1 }, groups[0]);
        Assert.Equal(new[] { 2 }, groups[1]);
    }

    [Fact]
    public void EmptyGroupsMeansOnePagePerFile()
    {
        var groups = PageRangeParser.ParseGroups("", 3);
        Assert.Equal(3, groups.Count);
        Assert.Equal(new[] { 2 }, groups[2]);
    }

    [Fact]
    public void ParsePositionsAllowsZeroAndRejectsOutOfRange()
    {
        Assert.Equal(new[] { 0, 2, 5 }, PageRangeParser.ParsePositions("0, 2,5", 5));
        Assert.Throws<FormatException>(() => PageRangeParser.ParsePositions("6", 5));
        Assert.Throws<FormatException>(() => PageRangeParser.ParsePositions("-1", 5));
    }
}
