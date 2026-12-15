namespace Jellyfin.Plugin.FrenchTrailers.Tmdb;

/// <summary>Choisit la meilleure bande-annonce YouTube parmi les vidéos TMDB.</summary>
internal static class TrailerSelector
{
    /// <summary>
    /// Ordre de préférence : région voulue (ex. FR plutôt que CA), Trailer plutôt que Teaser,
    /// vidéo officielle, puis la plus récente.
    /// </summary>
    public static TmdbVideo? Pick(IEnumerable<TmdbVideo>? videos, string lang, string? region)
    {
        if (videos is null)
        {
            return null;
        }

        return videos
            .Where(v => v.Site == "YouTube"
                        && string.Equals(v.Language, lang, StringComparison.OrdinalIgnoreCase)
                        && (v.Type == "Trailer" || v.Type == "Teaser")
                        && !string.IsNullOrWhiteSpace(v.Key))
            .OrderByDescending(v => !string.IsNullOrEmpty(region)
                                    && string.Equals(v.Region, region, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(v => v.Type == "Trailer")
            .ThenByDescending(v => v.Official)
            .ThenByDescending(v => v.PublishedAt ?? string.Empty, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    public static string YouTubeUrl(string key) => "https://www.youtube.com/watch?v=" + key;
}
