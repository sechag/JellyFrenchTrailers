using Jellyfin.Plugin.FrenchTrailers.Tmdb;

namespace Jellyfin.Plugin.FrenchTrailers.Tests;

public class TrailerSelectorTests
{
    private static TmdbVideo Video(
        string key,
        string type = "Trailer",
        string lang = "fr",
        string region = "FR",
        string site = "YouTube",
        bool official = true,
        string publishedAt = "2024-01-01T00:00:00.000Z")
        => new()
        {
            Key = key,
            Type = type,
            Language = lang,
            Region = region,
            Site = site,
            Official = official,
            PublishedAt = publishedAt
        };

    [Fact]
    public void ReturnsNull_WhenNoVideos()
    {
        Assert.Null(TrailerSelector.Pick(null, "fr", "FR"));
        Assert.Null(TrailerSelector.Pick(Array.Empty<TmdbVideo>(), "fr", "FR"));
    }

    [Fact]
    public void IgnoresOtherLanguagesSitesTypesAndEmptyKeys()
    {
        var videos = new[]
        {
            Video("en", lang: "en"),
            Video("vimeo", site: "Vimeo"),
            Video("clip", type: "Clip"),
            Video(string.Empty)
        };

        Assert.Null(TrailerSelector.Pick(videos, "fr", "FR"));
    }

    [Fact]
    public void PrefersRequestedRegion()
    {
        var videos = new[] { Video("quebec", region: "CA"), Video("france", region: "FR", official: false) };

        Assert.Equal("france", TrailerSelector.Pick(videos, "fr", "FR")?.Key);
    }

    [Fact]
    public void IgnoresRegion_WhenEmpty()
    {
        var videos = new[] { Video("quebec", region: "CA"), Video("france", region: "FR", official: false) };

        Assert.Equal("quebec", TrailerSelector.Pick(videos, "fr", string.Empty)?.Key);
    }

    [Fact]
    public void PrefersTrailerOverTeaser()
    {
        var videos = new[] { Video("teaser", type: "Teaser"), Video("trailer") };

        Assert.Equal("trailer", TrailerSelector.Pick(videos, "fr", "FR")?.Key);
    }

    [Fact]
    public void FallsBackToTeaser()
    {
        var videos = new[] { Video("teaser", type: "Teaser"), Video("en", lang: "en") };

        Assert.Equal("teaser", TrailerSelector.Pick(videos, "fr", "FR")?.Key);
    }

    [Fact]
    public void PrefersOfficialThenMostRecent()
    {
        var videos = new[]
        {
            Video("old", publishedAt: "2020-01-01T00:00:00.000Z"),
            Video("fan", official: false, publishedAt: "2025-01-01T00:00:00.000Z"),
            Video("new", publishedAt: "2023-01-01T00:00:00.000Z")
        };

        Assert.Equal("new", TrailerSelector.Pick(videos, "fr", "FR")?.Key);
    }

    [Fact]
    public void LanguageAndRegionAreCaseInsensitive()
    {
        var videos = new[] { Video("a", lang: "FR", region: "fr") };

        Assert.Equal("a", TrailerSelector.Pick(videos, "fr", "FR")?.Key);
    }
}
