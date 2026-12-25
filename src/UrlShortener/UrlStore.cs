using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace UrlShortener;

/// <summary>A shortened link and its click counter.</summary>
public sealed class ShortLink
{
    public required string Code { get; init; }
    public required string Url { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public long Clicks;
}

/// <summary>Simple in-memory storage (no database needed for this project).</summary>
public sealed class UrlStore
{
    private const string Alphabet = "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private readonly ConcurrentDictionary<string, ShortLink> _links = new();
    public int Count => _links.Count;

    public ShortLink Add(string url)
    {
        while (true)
        {
            var link = new ShortLink { Code = NewCode(), Url = url };
            if (_links.TryAdd(link.Code, link))
                return link;
        }
    }

    public ShortLink? Find(string code) =>
        _links.TryGetValue(code, out var link) ? link : null;

    public ShortLink? Visit(string code)
    {
        var link = Find(code);
        if (link is not null)
            Interlocked.Increment(ref link.Clicks);
        return link;
    }

    private static string NewCode() =>
        string.Create(6, 0, static (span, _) =>
        {
            for (var i = 0; i < span.Length; i++)
                span[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        });
}
