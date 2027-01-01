using Economist.Documents;

namespace Economist.Data.Tests;

public sealed class PageRequestTests
{
    [Fact]
    public void From_WithoutParameters_PreservesUnpagedMode()
    {
        var request = PageRequest.From(null, null);

        Assert.False(request.IsPaged);
        Assert.Equal(1, request.Page);
        Assert.Equal([1, 2, 3], request.Apply(new[] { 1, 2, 3 }.AsQueryable()).ToArray());
        var page = request.ToPageInfo(3);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(1, page.TotalPages);
        Assert.False(page.HasNextPage);
    }

    [Fact]
    public void From_WithPageSize_ReturnsRequestedSliceAndNavigation()
    {
        var request = PageRequest.From(2, 2);

        Assert.True(request.IsPaged);
        Assert.Equal([3, 4], request.Apply(new[] { 1, 2, 3, 4, 5 }.AsQueryable()).ToArray());
        var page = request.ToPageInfo(5);
        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(3, page.TotalPages);
        Assert.True(page.HasPreviousPage);
        Assert.True(page.HasNextPage);
    }

    [Theory]
    [InlineData(0, 50)]
    [InlineData(1, 0)]
    [InlineData(1, 201)]
    public void From_RejectsInvalidPageParameters(int page, int pageSize)
    {
        Assert.Throws<ArgumentException>(() => PageRequest.From(page, pageSize));
    }
}
