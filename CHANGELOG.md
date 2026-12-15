# Changelog

## [0.0.2]

- Corrige la compilation (référence manquante à `Movie`) : la 0.0.1 ne compilait pas.
- Préférence de région : la VF de France (FR) passe avant la version québécoise (CA), réglable.
- Accepte aussi le jeton d'accès en lecture TMDB (v4) ; la clé n'apparaît plus dans l'URL dans ce cas.
- Arrêt immédiat avec un message clair si TMDB refuse la clé (401).
- Gestion de la limite de débit TMDB (429) : attente puis nouvel essai.
- Choix des films et/ou des séries à traiter.
- Le titre de la bande-annonce reprend celui de TMDB.
- Les éléments déjà à jour ne sont plus réécrits (y compris quand « garder les autres » est décoché).
- Bouton « Enregistrer et lancer la tâche maintenant » dans la configuration.
- Dépôt de plugins Jellyfin : installation et mises à jour depuis le catalogue.
- Tests unitaires de la sélection des bandes-annonces, exécutés par la CI.

## [0.0.1]

- Première version : tâche planifiée qui place la bande-annonce VF TMDB en premier.
