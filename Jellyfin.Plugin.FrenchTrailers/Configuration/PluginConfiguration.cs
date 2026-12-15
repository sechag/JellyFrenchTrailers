using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.FrenchTrailers.Configuration;

public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Clé API TMDB (v3).</summary>
    public string TmdbApiKey { get; set; } = string.Empty;

    /// <summary>Code ISO 639-1 de la langue voulue pour les bandes-annonces.</summary>
    public string Language { get; set; } = "fr";

    /// <summary>Garder les autres liens après la bande-annonce VF.</summary>
    public bool KeepOtherTrailers { get; set; } = true;

    /// <summary>Simulation : journalise ce qui serait changé sans rien écrire.</summary>
    public bool DryRun { get; set; } = true;
}
