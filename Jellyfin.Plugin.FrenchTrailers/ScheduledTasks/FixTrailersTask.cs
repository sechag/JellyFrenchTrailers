using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.FrenchTrailers.Tmdb;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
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
    private const int MaxAttempts = 3;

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

        var kinds = new List<BaseItemKind>();
        if (config.IncludeMovies)
        {
            kinds.Add(BaseItemKind.Movie);
        }

        if (config.IncludeSeries)
        {
            kinds.Add(BaseItemKind.Series);
        }

        if (kinds.Count == 0)
        {
            _logger.LogWarning("Bandes-annonces VF : ni films ni séries sélectionnés, rien à faire.");
            return;
        }

        var lang = string.IsNullOrWhiteSpace(config.Language) ? "fr" : config.Language.Trim().ToLowerInvariant();
        var region = config.Region?.Trim().ToUpperInvariant();
        var apiKey = config.TmdbApiKey.Trim();

        var items = _libraryManager.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = kinds.ToArray(),
            Recursive = true
        });

        var client = _httpClientFactory.CreateClient();
        int done = 0, changed = 0, upToDate = 0, noVf = 0, noTmdb = 0, errors = 0;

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
                var video = await FindTrailerAsync(client, item is Movie, tmdbId, lang, region, apiKey, cancellationToken)
                    .ConfigureAwait(false);
                await Task.Delay(60, cancellationToken).ConfigureAwait(false);

                if (video?.Key is null)
                {
                    noVf++;
                    continue;
                }

                var key = video.Key;
                var current = item.RemoteTrailers ?? Array.Empty<MediaUrl>();
                var list = new List<MediaUrl>
                {
                    new MediaUrl
                    {
                        Url = TrailerSelector.YouTubeUrl(key),
                        Name = string.IsNullOrWhiteSpace(video.Name) ? "Bande-annonce" : video.Name
                    }
                };

                if (config.KeepOtherTrailers)
                {
                    list.AddRange(current.Where(t => !(t.Url ?? string.Empty).Contains(key, StringComparison.Ordinal)));
                }

                if (current.Select(t => t.Url).SequenceEqual(list.Select(t => t.Url), StringComparer.Ordinal))
                {
                    upToDate++;
                    continue;
                }

                changed++;
                if (config.DryRun)
                {
                    _logger.LogInformation("Bandes-annonces VF [simulation] : {Name} -> {Key} ({Region})", item.Name, key, video.Region);
                    continue;
                }

                item.RemoteTrailers = list;
                await item.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
                _logger.LogInformation("Bandes-annonces VF : {Name} -> {Key} ({Region})", item.Name, key, video.Region);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                _logger.LogError("Bandes-annonces VF : TMDB refuse la clé API (401). Vérifie-la dans Tableau de bord → Extensions. Arrêt.");
                errors++;
                break;
            }
            catch (Exception ex)
            {
                errors++;
                _logger.LogWarning(ex, "Bandes-annonces VF : erreur sur {Name}", item.Name);
            }
        }

        progress.Report(100);
        _logger.LogInformation(
            "Bandes-annonces VF terminé{Mode} : {Total} vus, {Changed} modifiés, {UpToDate} déjà à jour, {NoVf} sans VF sur TMDB, {NoTmdb} sans ID TMDB, {Errors} erreurs.",
            config.DryRun ? " (simulation)" : string.Empty,
            items.Count,
            changed,
            upToDate,
            noVf,
            noTmdb,
            errors);
    }

    private static async Task<TmdbVideo?> FindTrailerAsync(
        HttpClient client,
        bool isMovie,
        string tmdbId,
        string lang,
        string? region,
        string apiKey,
        CancellationToken ct)
    {
        // Un jeton v4 (« Read Access Token ») est un JWT ; sinon c'est une clé v3 passée en paramètre.
        var isBearer = apiKey.StartsWith("eyJ", StringComparison.Ordinal);
        var kind = isMovie ? "movie" : "tv";
        var lg = Uri.EscapeDataString(lang);
        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"https://api.themoviedb.org/3/{kind}/{Uri.EscapeDataString(tmdbId)}/videos?language={lg}&include_video_language={lg}");
        if (!isBearer)
        {
            url += "&api_key=" + Uri.EscapeDataString(apiKey);
        }

        for (var attempt = 1; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (isBearer)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            }

            using var response = await client.SendAsync(request, ct).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            // Limite de débit TMDB : on attend le délai indiqué puis on réessaie.
            if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt < MaxAttempts)
            {
                var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(2 * attempt);
                await Task.Delay(wait, ct).ConfigureAwait(false);
                continue;
            }

            response.EnsureSuccessStatusCode();
            var payload = await response.Content.ReadFromJsonAsync<TmdbVideos>(cancellationToken: ct).ConfigureAwait(false);
            return TrailerSelector.Pick(payload?.Results, lang, region);
        }
    }
}
