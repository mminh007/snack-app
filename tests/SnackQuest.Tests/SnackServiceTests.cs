using System.Collections.Immutable;
using SnackQuest.Data;
using SnackQuest.Models;
using SnackQuest.Services;

namespace SnackQuest.Tests;

public class SnackServiceTests
{
    [Fact]
    public void Catalog_HasNineImmutableItems_ThreePerCategory_WithUniqueIdsAndLocalPngUrls()
    {
        ImmutableArray<Snack> items = SnackCatalog.Items;

        Assert.Equal(9, items.Length);
        Assert.Equal(3, items.Count(s => s.Category == SnackCategory.Savory));
        Assert.Equal(3, items.Count(s => s.Category == SnackCategory.Sweet));
        Assert.Equal(3, items.Count(s => s.Category == SnackCategory.Drinks));

        var expectedIds = new[]
        {
            "garlic-fries",
            "cheese-nachos",
            "soft-pretzel",
            "choco-cookie",
            "strawberry-donut",
            "caramel-churros",
            "matcha-latte",
            "mango-smoothie",
            "bubble-tea"
        };

        var actualIds = items.Select(s => s.Id).ToArray();
        Assert.Equal(9, actualIds.Distinct(StringComparer.Ordinal).Count());
        foreach (var expectedId in expectedIds)
        {
            Assert.Contains(expectedId, actualIds);
        }

        foreach (var snack in items)
        {
            Assert.False(string.IsNullOrWhiteSpace(snack.Name));
            Assert.False(string.IsNullOrWhiteSpace(snack.Tagline));
            Assert.StartsWith("/images/", snack.ImageUrl, StringComparison.Ordinal);
            Assert.EndsWith(".png", snack.ImageUrl, StringComparison.Ordinal);
            Assert.Equal($"/images/{snack.Id}.png", snack.ImageUrl);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("all")]
    [InlineData(" ALL ")]
    public void GetSnacks_DefaultsToAll_AndReturnsAllNineWithCounts(string? rawCategory)
    {
        var service = new SnackService();

        var response = service.GetSnacks(rawCategory);

        Assert.Equal(SnackCategory.All, response.ActiveCategory);
        Assert.Equal(9, response.Items.Count);
        Assert.Equal(new CategoryCounts(9, 3, 3, 3), response.Counts);
    }

    [Theory]
    [InlineData("savory", "savory")]
    [InlineData(" Savory ", "savory")]
    [InlineData("SWEET", "sweet")]
    [InlineData("drinks", "drinks")]
    public void GetSnacks_FiltersByCategory_CaseInsensitiveAndTrimmed(string rawCategory, string expectedCategory)
    {
        var service = new SnackService();

        var response = service.GetSnacks(rawCategory);

        Assert.Equal(expectedCategory, response.ActiveCategory);
        Assert.Equal(3, response.Items.Count);
        Assert.All(response.Items, item => Assert.Equal(expectedCategory, item.Category));
        Assert.Equal(new CategoryCounts(9, 3, 3, 3), response.Counts);
    }

    [Fact]
    public void GetSnacks_ThrowsArgumentException_ForInvalidCategory()
    {
        var service = new SnackService();

        var ex = Assert.Throws<ArgumentException>(() => service.GetSnacks("spicy"));
        Assert.Contains("all, savory, sweet, drinks", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GetSurprise_PicksOnlyFromActiveCategory_AndAvoidsExcludeIdWhenPossible()
    {
        var service = new SnackService(randomIndexProvider: _ => 0);

        var response = service.GetSurprise("savory", excludeId: "garlic-fries");

        Assert.Equal(SnackCategory.Savory, response.ActiveCategory);
        Assert.Equal(SnackCategory.Savory, response.Snack.Category);
        Assert.NotEqual("garlic-fries", response.Snack.Id);
    }

    [Theory]
    [InlineData("garlic-fries")]
    [InlineData("does-not-exist")]
    public void GetSurprise_IgnoresUnknownOrCrossCategoryExcludeId(string excludeId)
    {
        var service = new SnackService(randomIndexProvider: _ => 0);

        var response = service.GetSurprise("sweet", excludeId);

        Assert.Equal(SnackCategory.Sweet, response.ActiveCategory);
        Assert.Equal(SnackCategory.Sweet, response.Snack.Category);
    }

    [Fact]
    public void GetSurprise_ReturnsOnlyItem_WhenPoolHasSingleMatchingItem()
    {
        var singleItem = ImmutableArray.Create(
            new Snack("solo-snack", "Solo Snack", SnackCategory.Savory, "Just one.", "/images/solo-snack.png"));
        var service = new SnackService(singleItem, randomIndexProvider: _ => 0);

        var response = service.GetSurprise("savory", excludeId: "solo-snack");

        Assert.Equal("solo-snack", response.Snack.Id);
    }
}
