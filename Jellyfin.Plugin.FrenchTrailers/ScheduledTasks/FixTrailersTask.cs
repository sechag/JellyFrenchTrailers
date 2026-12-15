using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.FrenchTrailers.ScheduledTasks;

/// <summary>
/// Pour chaque film et série ayant un ID TMDB, place la bande-annonce YouTube
/// dans la langue choisie en premier dans la liste des bandes-annonces.
/// </summary>
public class FixTrailersTask : IScheduledTask
{
    private readonly ILibraryManager _libraryManager;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<FixTrailersTask> _logger;

    public FixTrailersTask(
        ILibraryManager libraryManager,
        IHttpClientFactory httpClientFactory,
        ILogger<FixTrailersTask> logger)
    {
        _libraryManager = libraryManager;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public string Name => "Bandes-annonces VF";

    public string Key => "FrenchTrailersFix";

    public string Description => "Met la bande-annonce française (TMDB) en premier sur les films et séries.";

    public string Category => "Bandes-annonces";

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        // Chaque dimanche à 04:00, après la mise à jour de la bibliothèque.
        yield return new TaskTriggerInfo
        {
            Type = TaskTriggerInfoType.WeeklyTrigger,
            DayOfWeek = DayOfWeek.Sunday,
            TimeOfDayTicks = TimeSpan.FromHours(4).Ticks
        };
    }

    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        var config = Plugin.Instance?.Configuration;
        if (config is null || string.IsNullOrWhiteSpace(config.TmdbApiKey))
        {
            _logger.LogWarning("Bandes-annonces VF : clé API TMDB non renseignée (Tableau de bord → Extensions).");
            return;
        }

        var lang = string.IsNullOrWhiteSpace(config.Language) ? "fr" : config.Language.Trim().ToLowerInvariant();
        var items = _libraryManager.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = new[] { BaseItemKind.Movie, BaseItemKind.Series },
            Recursive = true
        });

        var client = _httpClientFactory.CreateClient();
        int done = 0, changed = 0, noVf = 0, noTmdb = 0, errors = 0;

        foreach (var item in items)
        {
            cancellationToken.ThrowIfCancellationRequested();
            done++;
            progress.Report(100.0 * done / Math.Max(items.Count, 1));

            var tmdbId = item.GetProviderId(MetadataProvider.Tmdb);
            if (string.IsNullOrEmpty(tmdbId))
            {
                noTmdb++;
                continue;
            }

            try
            {
                var key = await FindTrailerKeyAsync(client, item is Movie, tmdbId, lang, config.TmdbApiKey, cancellationToken)
                    .ConfigureAwait(false);
                await Task.Delay(60, cancellationToken).ConfigureAwait(false);

                if (key is null)
                {
                    noVf++;
                    continue;
                }

                var current = item.RemoteTrailers ?? Array.Empty<MediaUrl>();
                if (current.Count > 0 && (current[0].Url ?? string.Empty).Contains(key, StringComparison.Ordinal))
                {
                    continue;
                }

                var list = new List<MediaUrl>
                {
                    new MediaUrl { Url = "https://www.youtube.com/watch?v=" + key, Name = "Bande-annonce (VF)" }
                };

                if (config.KeepOtherTrailers)
                {
                    list.AddRange(current.Where(t => !(t.Url ?? string.Empty).Contains(key, StringComparison.Ordinal)));
                }

                changed++;
                if (config.DryRun)
                {
                    _logger.LogInformation("Bandes-annonces VF [simulation] : {Name} -> {Key}", item.Name, key);
                    continue;
                }

                item.RemoteTrailers = list;
                await item.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
                _logger.LogInformation("Bandes-annonces VF : {Name} -> {Key}", item.Name, key);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                errors++;
                _logger.LogWarning(ex, "Bandes-annonces VF : erreur sur {Name}", item.Name);
            }
        }

        _logger.LogInformation(
            "Bandes-annonces VF terminé{Mode} : {Total} vus, {Changed} modifiés, {NoVf} sans VF sur TMDB, {NoTmdb} sans ID TMDB, {Errors} erreurs.",
            config.DryRun ? " (simulation)" : string.Empty,
            items.Count,
            changed,
            noVf,
            noTmdb,
            errors);
    }

    private static async Task<string?> FindTrailerKeyAsync(
        HttpClient client,
        bool isMovie,
        string tmdbId,
        string lang,
        string apiKey,
        CancellationToken ct)
    {
        var kind = isMovie ? "movie" : "tv";
        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"https://api.themoviedb.org/3/{kind}/{Uri.EscapeDataString(tmdbId)}/videos?api_key={Uri.EscapeDataString(apiKey)}&language={lang}&include_video_language={lang}");

        using var response = await client.GetAsync(url, ct).ConfigureAwait(false);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<TmdbVideos>(cancellationToken: ct).ConfigureAwait(false);

        return payload?.Results?
            .Where(v => v.Site == "YouTube"
                        && string.Equals(v.Language, lang, StringComparison.OrdinalIgnoreCase)
                        && (v.Type == "Trailer" || v.Type == "Teaser")
                        && !string.IsNullOrEmpty(v.Key))
            .OrderByDescending(v => v.Type == "Trailer")
            .ThenByDescending(v => v.Official)
            .ThenByDescending(v => v.PublishedAt ?? string.Empty, StringComparer.Ordinal)
            .Select(v => v.Key)
            .FirstOrDefault();
    }

    private sealed class TmdbVideos
    {
        [JsonPropertyName("results")]
        public List<TmdbVideo>? Results { get; set; }
    }

    private sealed class TmdbVideo
    {
        [JsonPropertyName("key")]
        public string? Key { get; set; }

        [JsonPropertyName("site")]
        public string? Site { get; set; }

        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("iso_639_1")]
        public string? Language { get; set; }

        [JsonPropertyName("official")]
        public bool Official { get; set; }

        [JsonPropertyName("published_at")]
        public string? PublishedAt { get; set; }
    }
}
