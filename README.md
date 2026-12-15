# Bandes-annonces VF (plugin Jellyfin 12)

Tâche planifiée qui, pour chaque film et série ayant un ID TMDB, met la
bande-annonce YouTube française en premier dans la liste des bandes-annonces.

- Préfère la VF de France à la version québécoise (région réglable).
- Trailer plutôt que teaser, officielle plutôt que non officielle, puis la plus récente.
- Mode simulation pour vérifier le résultat dans les journaux avant d'écrire quoi que ce soit.

Compilé et testé (tests unitaires) par GitHub Actions ; non encore éprouvé sur un grand nombre de serveurs,
commence donc par le mode simulation.

## Installer

### Depuis le dépôt de plugins (recommandé, mises à jour automatiques)
1. Tableau de bord → Extensions → Dépôts → **+**, puis colle :

       https://github.com/sechag/JellyFrenchTrailers/releases/latest/download/manifest.json

2. Catalogue → **Bandes-annonces VF** → Installer, puis redémarre Jellyfin.

### À la main
1. Télécharge `FrenchTrailers_x.y.z.0.zip` depuis les [releases](https://github.com/sechag/JellyFrenchTrailers/releases).
2. Dézippe-le dans `plugins/FrenchTrailers_x.y.z.0/` du dossier de données de Jellyfin
   (sous Docker : `/config/plugins/`), puis redémarre Jellyfin.

## Configurer
1. Tableau de bord → Extensions → **Bandes-annonces VF** : saisis la clé API TMDB (v3)
   ou le jeton d'accès en lecture (v4), à créer sur <https://www.themoviedb.org/settings/api>.
2. Clique **Enregistrer et lancer la tâche maintenant** (le mode simulation est actif par défaut),
   lis les journaux, puis décoche la simulation et relance.
3. Ensuite, la tâche tourne seule chaque dimanche à 4 h (modifiable dans Tableau de bord → Tâches planifiées),
   ce qui rétablit la VF si une actualisation des métadonnées l'a remplacée.

## Développer
SDK .NET 10 requis :

    dotnet test tests/Jellyfin.Plugin.FrenchTrailers.Tests
    dotnet build Jellyfin.Plugin.FrenchTrailers/Jellyfin.Plugin.FrenchTrailers.csproj -c Release

La version se change uniquement dans `AssemblyVersion` du `.csproj`. Pour publier : ajoute la section
dans `CHANGELOG.md`, puis pousse un tag `vX.Y.Z` correspondant ; la CI crée la release avec le zip et `manifest.json`.
