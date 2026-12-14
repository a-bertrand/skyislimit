# SkyIsLimit — désert modulaire uniquement

## Périmètre

Le 1er novembre 2026, Anthony a choisi **« Garder seulement le désert modulaire et ses outils »**. Station, grotte intérieure, quête, combats et prototypes sont archivés hors Unity. Ne pas les réintroduire sans demande. `Contexts/` conserve les intentions du jeu à long terme, pas une obligation de reconstruire ces systèmes maintenant.

Archive complète avant nettoyage : `Archives/avant-nettoyage-desert-20261101-164109.zip` (Assets et meta, Packages, ProjectSettings, Contexts, documentation). Rapports : `Logs/v2-cleanup-*`.

Le 2 novembre 2026, Anthony a demandé un nouvel intérieur de grotte sableux et un aller-retour avec son désert édité. Les scènes `Desert.unity` et `Desert - Grotte.unity` constituent désormais ce parcours, avec `Desert` en premier dans la Scene List. Les anciens systèmes archivés restent soumis au périmètre ci-dessus.

## Règles

- Répondre en français, avec des indications concrètes pour un développeur web débutant dans Unity.
- Ne jamais éditer à la main le YAML des .unity, .prefab, .meta, .asset ou ProjectSettings. Utiliser Editor/AssetDatabase/PrefabUtility.
- Déplacer, renommer et supprimer les assets via AssetDatabase pour conserver leurs GUID.
- Conserver les éditions utilisateur, collisions personnalisées, échelles et overrides de scène.
- Aucun générateur ne reconstruit le décor en Play. Ne pas régénérer le niveau pour corriger un objet.
- LDtk est retiré. Ne pas le réintroduire.
- Ne pas supprimer Library, Packages ou ProjectSettings pour nettoyer le projet.
- a chaque modification fait un commit.

## Accès

Unity 6000.6.7f1, URP 2D, nouveau Input System. Documentation : README.md et GUIDE-UNITY.md.

- **Tools → RPG → Passages** ouvre les scènes `Desert` et `Desert - Grotte` séparément et vérifie les téléportations.
- **Tools → RPG → Ouvrir le désert** ouvre la démonstration historique `Assets/_Game/Scenes/DesertModulaire.unity`.
- **Éditer le niveau** : `Assets/_Game/Prefabs/Levels/Asterion.prefab`.
- Démonstration des arbres : `Assets/_Game/Scenes/Tests/ArbresVent.unity`, hors build.

## Architecture

- `DesertPlayground` initialise le joueur dans le niveau déjà placé et gère la pause Échap/Start. Aucun monde, mission ou combat n'est chargé.
- `WorldLevel` conserve limites, identité, joueur, caméra et départ. `WorldEntity` identifie les objets ; les marqueurs ne déclenchent plus d'interactions de mission.
- `PlayerMovement` utilise Rigidbody2D ; `CharacterAnimator` anime le joueur. `SandboxPatrol` reste le nom technique de la patrouille des créatures.
- `ScenePortal` charge une destination en Single et positionne son joueur sur un `SceneSpawnPoint` nommé. Chaque zone possède son joueur, sa caméra et sa Global Light 2D. `ScenePortalEditor` installe les deux passages via les API Editor. `ScenePortalChecks` teste deux allers-retours en marchant dans les triggers. Rapport dans `Logs/scene-portal-checks.txt`.
- `ModularDesert` référence les trois Tilemaps. `DesertTrailTile` raccorde le chemin. `ModularObstacle` identifie les décors.
- Kit dans Art/DesertModular et Prefabs/DesertModular. Terrain 28 × 22 unités ; PixelPerfect 640 × 360, 32 PPU, Point, sans post-traitement.
- Trois variantes héritent d'Arbre-Xeno.prefab et de sa collision personnalisée. `TreeWind` anime le feuillage par shader, sans modifier les Transform ni les colliders.
- `TreeWindProfile` est partagé par arbres, `DesertWindEffects` et `FootstepTrail`. Les traces sont temporaires, les décors persistants.
- Falaises : SortingGroup sur l'enfant Point de tri · emprise au sol. `CliffSortingEditor` fournit le recalage contextuel.
- `SpriteAssembly` et son inspector assemblent le PNG Multiple du vaisseau. Sprites persistants, texture partagée et pivot commun : enfants à position zéro et scale un. Régler le Scale sur Navette. SortingGroup des morceaux avec sortAtRoot.
- Conserver les sous-assets persistants, notamment Art/Assemblages et Art/DesertModular/PlacedSprites.asset. Vérifier les références avant suppression.
- Des images restent dans Art/StationV2 et Art/PlanetV2 parce que le désert utilise le vaisseau et les créatures. Un ancien nom de dossier ne suffit pas à prouver qu'un asset est inutilisé.

## Outils

`DesertEditor` centralise chemins et menus. Assets/Editor contient Inspectors, Importers, Checks et Automation. Les anciens programmes d'installation sont archivés.

`DesertProjectChecks` valide scènes, prefabs et références. `DesertModularChecks`, `DesertWeatherChecks`, `TreeWindChecks` et `SpriteAssemblyChecks` testent le rendu et le jeu réels. Rapports dans Logs et output.

Le pont `DesertAutomation` lit `Logs/desert-command.txt` : refresh, status, open, validate, terrain-test, weather-test, trees-test, sprites-checks, sprites-test, stop. Attendre consommation et compilation avant une nouvelle commande. Réponse dans Logs/desert-automation.txt ; les tests Play ont leur rapport propre.
