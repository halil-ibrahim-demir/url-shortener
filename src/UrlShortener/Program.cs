using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using UrlShortener;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);


var studentId = builder.Configuration["STUDENT_ID"] ?? "unknown";
var maxLinks = builder.Configuration.GetValue("MAX_LINKS", 1000);


builder.Host.UseSerilog((context, logger) => logger
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("App", "url-shortener")
    .Enrich.WithProperty("StudentId", studentId)
    .WriteTo.Console(new RenderedCompactJsonFormatter()));

builder.Services.AddSingleton<UrlStore>();

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseHttpMetrics();


app.MapGet("/health", () => Results.Ok(new { status = "healthy", time = DateTimeOffset.UtcNow }));


app.MapPost("/shorten", (ShortenRequest request, UrlStore store, HttpContext http, ILogger<Program> log) =>
{
    if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) ||
        (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
    {
        log.LogWarning("Rejected invalid URL {Url}", request.Url);
        return Results.BadRequest(new { error = "url must be an absolute http or https address" });
    }

    if (store.Count >= maxLinks)
    {
        log.LogError("Link store is full ({Count} links)", store.Count);
        return Results.StatusCode(503);
    }
    var link = store.Add(uri.ToString());
    log.LogInformation("Created short link {Code} for {Url}", link.Code, link.Url);

    var shortUrl = $"{http.Request.Scheme}://{http.Request.Host}/{link.Code}";
    return Results.Created($"/stats/{link.Code}", new { code = link.Code, shortUrl, url = link.Url });
});


app.MapGet("/stats/{code}", (string code, UrlStore store, ILogger<Program> log) =>
{
    var link = store.Find(code);
    if (link is null)
    {
        log.LogWarning("Stats requested for unknown code {Code}", code);
        return Results.NotFound(new { error = "unknown code" });
    }

    return Results.Ok(new { code = link.Code, url = link.Url, clicks = Interlocked.Read(ref link.Clicks), createdAt = link.CreatedAt });
});


app.MapGet("/{code}", (string code, UrlStore store, ILogger<Program> log) =>
{
    var link = store.Visit(code);
    if (link is null)
    {
        log.LogWarning("Redirect requested for unknown code {Code}", code);
        return Results.NotFound(new { error = "unknown code" });
    }

    log.LogInformation("Redirecting {Code} to {Url}", link.Code, link.Url);
    return Results.Redirect(link.Url);
});

app.MapMetrics();
app.Run();

public record ShortenRequest(string? Url);

public partial class Program;
