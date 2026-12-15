using PDFStation.Core.Pdf;
using Xunit;

namespace PDFStation.Tests;

public class PageOrderParserTests
{
    [Fact]
    public void ParsesFullPermutationAsZeroBasedIndexes()
    {
        Assert.Equal(new[] { 2, 0, 1 }, PageOrderParser.Parse("3,1,2", 3));
    }

    [Fact]
    public void ExpandsRangesInGivenOrder()
    {
        Assert.Equal(new[] { 0, 1, 3, 2 }, PageOrderParser.Parse("1-2,4,3", 4));
    }

    [Theory]
    [InlineData("1,2")]          // falta una página
    [InlineData("1,1,2")]        // repetida
    [InlineData("1,2,4")]        // fuera de rango
    [InlineData("")]             // vacío
    [InlineData("3-1,2")]        // rango invertido
    public void RejectsInvalidOrders(string text)
    {
        Assert.ThrowsAny<ArgumentException>(() => PageOrderParser.Parse(text, 3));
    }
}
