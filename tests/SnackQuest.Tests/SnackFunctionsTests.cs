using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SnackQuest.Functions;
using SnackQuest.Models;
using SnackQuest.Services;

namespace SnackQuest.Tests;

public class SnackFunctionsTests
{
    private static HttpRequest CreateRequest(string queryString = "")
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.QueryString = new QueryString(queryString);
        return context.Request;
    }

    [Fact]
    public void GetSnacks_Default_ReturnsOkWithAllNineAndCounts()
    {
        var functions = new SnackFunctions(new SnackService());

        var result = functions.GetSnacks(CreateRequest());

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<SnackListResponse>(ok.Value);
        Assert.Equal("all", payload.ActiveCategory);
        Assert.Equal(9, payload.Items.Count);
        Assert.Equal(new CategoryCounts(9, 3, 3, 3), payload.Counts);
    }

    [Theory]
    [InlineData("?category=savory", "savory")]
    [InlineData("?category=%20Sweet%20", "sweet")]
    [InlineData("?category=DRINKS", "drinks")]
    public void GetSnacks_FiltersByCategory_TrimmedCaseInsensitive(string query, string expected)
    {
        var functions = new SnackFunctions(new SnackService());

        var result = functions.GetSnacks(CreateRequest(query));

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<SnackListResponse>(ok.Value);
        Assert.Equal(expected, payload.ActiveCategory);
        Assert.Equal(3, payload.Items.Count);
        Assert.All(payload.Items, item => Assert.Equal(expected, item.Category));
    }

    [Fact]
    public void GetSnacks_InvalidCategory_Returns400WithError()
    {
        var functions = new SnackFunctions(new SnackService());

        var result = functions.GetSnacks(CreateRequest("?category=spicy"));

        var bad = Assert.IsType<BadRequestObjectResult>(result);
        var json = JsonSerializer.Serialize(bad.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using var doc = JsonDocument.Parse(json);
        Assert.False(string.IsNullOrWhiteSpace(doc.RootElement.GetProperty("error").GetString()));
    }

    [Fact]
    public void GetSurprise_PicksFromActiveCategory_AndAvoidsExcludeId()
    {
        var functions = new SnackFunctions(new SnackService(randomIndexProvider: _ => 0));

        var result = functions.GetSurprise(CreateRequest("?category=savory&excludeId=garlic-fries"));

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<SurpriseResponse>(ok.Value);
        Assert.Equal("savory", payload.ActiveCategory);
        Assert.Equal("savory", payload.Snack.Category);
        Assert.NotEqual("garlic-fries", payload.Snack.Id);
    }

    [Fact]
    public void GetSurprise_InvalidCategory_Returns400()
    {
        var functions = new SnackFunctions(new SnackService());

        var result = functions.GetSurprise(CreateRequest("?category=unknown"));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void GetHealth_ReturnsOkStatus()
    {
        var functions = new SnackFunctions(new SnackService());

        var result = functions.GetHealth(CreateRequest());

        var ok = Assert.IsType<OkObjectResult>(result);
        var json = JsonSerializer.Serialize(ok.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("ok", doc.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public void StaticWebAppConfig_DeclaresDotnetIsolated10Runtime()
    {
        var configPath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "SnackQuest", "wwwroot", "staticwebapp.config.json"));
        Assert.True(File.Exists(configPath), $"Expected staticwebapp.config.json at {configPath}");

        using var doc = JsonDocument.Parse(File.ReadAllText(configPath));
        Assert.Equal(
            "dotnet-isolated:10.0",
            doc.RootElement.GetProperty("platform").GetProperty("apiRuntime").GetString());
        Assert.Equal(
            "/index.html",
            doc.RootElement.GetProperty("navigationFallback").GetProperty("rewrite").GetString());
    }
}
