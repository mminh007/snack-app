using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SnackQuest.Tests;

public class SnacksApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _client;

    public SnacksApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetSnacks_Default_ReturnsAllNineWithCounts()
    {
        var response = await _client.GetAsync("/api/snacks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;

        Assert.Equal("all", root.GetProperty("activeCategory").GetString());
        var counts = root.GetProperty("counts");
        Assert.Equal(9, counts.GetProperty("all").GetInt32());
        Assert.Equal(3, counts.GetProperty("savory").GetInt32());
        Assert.Equal(3, counts.GetProperty("sweet").GetInt32());
        Assert.Equal(3, counts.GetProperty("drinks").GetInt32());
        Assert.Equal(9, root.GetProperty("items").GetArrayLength());
    }

    [Theory]
    [InlineData("savory", "savory", 3)]
    [InlineData("%20Sweet%20", "sweet", 3)]
    [InlineData("DRINKS", "drinks", 3)]
    [InlineData("", "all", 9)]
    public async Task GetSnacks_CategoryFilter_HandlesValidCaseAndWhitespace(
        string queryCategory,
        string expectedCategory,
        int expectedCount)
    {
        var response = await _client.GetAsync($"/api/snacks?category={queryCategory}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        Assert.Equal(expectedCategory, root.GetProperty("activeCategory").GetString());
        Assert.Equal(expectedCount, root.GetProperty("items").GetArrayLength());

        if (expectedCategory != "all")
        {
            foreach (var item in root.GetProperty("items").EnumerateArray())
            {
                Assert.Equal(expectedCategory, item.GetProperty("category").GetString());
            }
        }
    }

    [Fact]
    public async Task GetSnacks_InvalidCategory_Returns400WithErrorJson()
    {
        var response = await _client.GetAsync("/api/snacks?category=spicy");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var error = doc.RootElement.GetProperty("error").GetString();
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public async Task GetSurprise_ReturnsItemFromActiveCategory_AndAvoidsExcludeId()
    {
        var response = await _client.GetAsync("/api/snacks/surprise?category=savory&excludeId=garlic-fries");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        Assert.Equal("savory", root.GetProperty("activeCategory").GetString());
        var snack = root.GetProperty("snack");
        Assert.Equal("savory", snack.GetProperty("category").GetString());
        Assert.NotEqual("garlic-fries", snack.GetProperty("id").GetString());
    }

    [Fact]
    public async Task GetSurprise_UnknownExcludeId_Returns200ValidSnack()
    {
        var response = await _client.GetAsync("/api/snacks/surprise?category=sweet&excludeId=nonexistent");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var snack = doc.RootElement.GetProperty("snack");
        Assert.Equal("sweet", snack.GetProperty("category").GetString());
    }

    [Fact]
    public async Task GetSurprise_InvalidCategory_Returns400()
    {
        var response = await _client.GetAsync("/api/snacks/surprise?category=invalid");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task NonGetMethods_AreRejectedWith405()
    {
        var postSnacks = await _client.PostAsJsonAsync("/api/snacks", new { });
        var deleteSurprise = await _client.DeleteAsync("/api/snacks/surprise");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, postSnacks.StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, deleteSurprise.StatusCode);
    }

    [Fact]
    public async Task GetHealth_ReturnsOkStatus()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("ok", doc.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task AllCatalogImages_Return200Png_WithNonEmptyBody()
    {
        var listResponse = await _client.GetAsync("/api/snacks");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        using var doc = JsonDocument.Parse(await listResponse.Content.ReadAsStringAsync());
        var items = doc.RootElement.GetProperty("items");
        Assert.Equal(9, items.GetArrayLength());

        foreach (var item in items.EnumerateArray())
        {
            var imageUrl = item.GetProperty("imageUrl").GetString();
            Assert.False(string.IsNullOrWhiteSpace(imageUrl));

            var imgResponse = await _client.GetAsync(imageUrl);
            Assert.Equal(HttpStatusCode.OK, imgResponse.StatusCode);
            Assert.Equal("image/png", imgResponse.Content.Headers.ContentType?.MediaType);

            var bytes = await imgResponse.Content.ReadAsByteArrayAsync();
            Assert.True(bytes.Length > 1000, $"Expected non-empty PNG for {imageUrl}, got {bytes.Length} bytes.");
        }
    }

    [Fact]
    public async Task LocalJQueryAsset_Returns200JavaScript()
    {
        var response = await _client.GetAsync("/lib/jquery/jquery-3.7.1.min.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("jQuery", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RootIndexPage_ServesHtmlWithFiltersAndSurpriseButton()
    {
        var response = await _client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Snack Quest", html, StringComparison.Ordinal);
        Assert.Contains("data-category=\"all\"", html, StringComparison.Ordinal);
        Assert.Contains("data-category=\"savory\"", html, StringComparison.Ordinal);
        Assert.Contains("data-category=\"sweet\"", html, StringComparison.Ordinal);
        Assert.Contains("data-category=\"drinks\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"surprise-btn\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"clear-surprise-btn\"", html, StringComparison.Ordinal);
        Assert.Contains("/lib/jquery/jquery-3.7.1.min.js", html, StringComparison.Ordinal);
        Assert.Contains("/js/app.js", html, StringComparison.Ordinal);
    }
}
