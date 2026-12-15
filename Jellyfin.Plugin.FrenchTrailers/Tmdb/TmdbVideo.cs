using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.FrenchTrailers.Tmdb;

internal sealed class TmdbVideos
{
    [JsonPropertyName("results")]
    public List<TmdbVideo>? Results { get; set; }
}

internal sealed class TmdbVideo
{
    [JsonPropertyName("key")]
    public string? Key { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("site")]
    public string? Site { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("iso_639_1")]
    public string? Language { get; set; }

    [JsonPropertyName("iso_3166_1")]
    public string? Region { get; set; }

    [JsonPropertyName("official")]
    public bool Official { get; set; }

    [JsonPropertyName("published_at")]
    public string? PublishedAt { get; set; }
}
