using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.FrenchTrailers.Configuration;

public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Clé API TMDB (v3) ou jeton d'accès en lecture (v4).</summary>
    public string TmdbApiKey { get; set; } = string.Empty;

    /// <summary>Code ISO 639-1 de la langue voulue pour les bandes-annonces.</summary>
    public string Language { get; set; } = "fr";

    /// <summary>Code ISO 3166-1 de la région préférée (FR plutôt que CA pour la VF). Vide : aucune préférence.</summary>
    public string Region { get; set; } = "FR";

    /// <summary>Traiter les films.</summary>
    public bool IncludeMovies { get; set; } = true;

    /// <summary>Traiter les séries.</summary>
    public bool IncludeSeries { get; set; } = true;

    /// <summary>Garder les autres liens après la bande-annonce VF.</summary>
    public bool KeepOtherTrailers { get; set; } = true;

    /// <summary>Simulation : journalise ce qui serait changé sans rien écrire.</summary>
    public bool DryRun { get; set; } = true;
}
