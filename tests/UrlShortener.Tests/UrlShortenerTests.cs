using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using UrlShortener;
using Xunit;

namespace UrlShortener.Tests;

public class UrlStoreTests
{
    [Fact]
    public void Add_creates_six_character_code_and_Visit_counts_clicks()
    {
        var store = new UrlStore();

        var link = store.Add("https://example.com/");
        store.Visit(link.Code);
        store.Visit(link.Code);

        Assert.Equal(6, link.Code.Length);
        Assert.Equal(2, store.Find(link.Code)!.Clicks);
    }

    [Fact]
    public void Find_returns_null_for_unknown_code()
    {
        Assert.Null(new UrlStore().Find("nope00"));
    }
}

public class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Health_returns_ok()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Metrics_returns_ok()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/metrics");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Shorten_then_redirect_works()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var created = await client.PostAsJsonAsync("/shorten", new { url = "https://example.com/hello" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var body = await created.Content.ReadFromJsonAsync<CreatedResponse>();
        var redirect = await client.GetAsync($"/{body!.Code}");

        Assert.Equal(HttpStatusCode.Redirect, redirect.StatusCode);
        Assert.Equal("https://example.com/hello", redirect.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Shorten_rejects_invalid_url()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/shorten", new { url = "not a url" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private record CreatedResponse(string Code, string ShortUrl, string Url);
}
