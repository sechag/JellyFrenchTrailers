# Bandes-annonces VF (plugin Jellyfin 12)

Tâche planifiée qui, pour chaque film et série ayant un ID TMDB, met la
bande-annonce YouTube française en premier dans la liste des bandes-annonces.

**Non compilé ni testé** : écrit sans SDK .NET, contre l'API de Jellyfin 12.

## Compiler

### Avec GitHub Actions (sans installer .NET)
1. Crée un dépôt GitHub (privé suffit) et pousse ce dossier.
2. Onglet **Actions** → le workflow « Build plugin » → télécharge l'artefact `FrenchTrailers`.
3. En cas d'erreur de compilation, copie le message : il indique la ligne à corriger.

### En local
SDK .NET 10 requis :

    dotnet build Jellyfin.Plugin.FrenchTrailers/Jellyfin.Plugin.FrenchTrailers.csproj -c Release

## Installer
1. Dézippe `FrenchTrailers_0.0.1.0.zip` dans le dossier `plugins/FrenchTrailers_0.0.1.0/` de Jellyfin
   (sous Docker : `/config/plugins/`).
2. Redémarre Jellyfin.
3. Tableau de bord → Extensions → **Bandes-annonces VF** : saisis la clé TMDB.
4. Lance la tâche **Bandes-annonces VF** (Tableau de bord → Tâches planifiées) en mode simulation,
   lis les journaux, puis décoche la simulation et relance.

## Si NuGet ne trouve pas `Jellyfin.Controller 12.0.0`
Cherche la version existante sur nuget.org (paquet `Jellyfin.Controller`, branche 12.x) et
mets-la dans le `.csproj`.
