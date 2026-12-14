# SkyIsLimit — désert modulaire

Projet Unity **6000.6.7f1**, URP 2D. Le projet actif est limité au désert et à ses outils.

1. Ouvrir le projet dans Unity.
2. **Tools → RPG → Ouvrir le désert**.
3. Cliquer sur **Play**. ZQSD/WASD, flèches ou stick gauche pour marcher ; Échap/Start pour la pause.

**Éditer le niveau** ouvre le prefab du désert. Les menus **Objets**, **Vent**, **Sprites** et **Vérifications** regroupent les outils utiles.

Le [guide Unity](GUIDE-UNITY.md) détaille Tilemaps, collisions, prefabs, vent et assemblage du vaisseau.

- Scène : `Assets/_Game/Scenes/DesertModulaire.unity`.
- Niveau : `Assets/_Game/Prefabs/Levels/Asterion.prefab`.

Vaisseau, créatures et entrée de grotte sont conservés comme éléments du terrain de test. Voyages, quête et combats sont archivés dans `Archives/`, hors du dossier importé par Unity. Les objectifs futurs du jeu restent dans `Contexts/`.
