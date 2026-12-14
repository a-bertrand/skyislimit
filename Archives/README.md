# Archives locales

`avant-migration-unity-*.zip` contient les sources, cartes et scènes sauvegardées avant le retrait de LDtk. Les cartes de travail et sauvegardes du dossier `ldtk-maps` y sont également conservées. Ces archives ne sont pas chargées par Unity et sont exclues de Git.

`avant-nettoyage-desert-20261101-164109.zip` conserve le projet avant sa réduction au **désert modulaire uniquement** : Assets avec leurs fichiers meta, Packages, ProjectSettings, Contexts et documentation. Les anciens guides et résultats de prototype sont également rangés dans `NettoyageV2/`.

Pour restaurer l'ancienne version, extraire cette archive dans un **autre dossier de projet**, puis l'ouvrir avec Unity 6000.6.7f1. Éviter de la fusionner directement avec le projet actif : elle réintroduirait les systèmes et scènes retirés.

Le niveau actif est désormais `Assets/_Game/Prefabs/Levels/Asterion.prefab`. Voir [GUIDE-UNITY.md](../GUIDE-UNITY.md).
