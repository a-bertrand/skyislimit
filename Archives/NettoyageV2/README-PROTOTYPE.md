# SkyIsLimit — bac à sable Unity

Les mondes **Nacre** et **Atelier** sont conservés sous forme de prefabs Unity dans `Assets/_Game/Worlds/`. Le flux LDtk a été retiré le 1er novembre 2026.

- Ouvre `Assets/_Game/Scenes/Sandbox.unity` pour jouer dans l'avant-poste.
- Ouvre `Assets/_Game/Scenes/Atelier.unity` pour tes essais personnels.
- Utilise **Tools → RPG → Monde Unity → Ouvrir les niveaux** pour modifier un prefab ou choisir le niveau de départ.
- Les rencontres utilisent `SandboxCombat`. Les fiches d'ennemis restent dans `Assets/_Game/Data/Sandbox/`.
- Déplacements : ZQSD/WASD ou flèches ; interaction : E ; attaque : Entrée/Espace ; garde : G ; menu : Échap ; éclairage : T.

Dans Nacre, neutralise les drones puis active la balise. Les bornes de soin restent utilisables. La progression est conservée pendant la session, sans sauvegarde disque.

Voir [GUIDE-UNITY.md](GUIDE-UNITY.md) pour l'édition et [README-EXPEDITION.md](README-EXPEDITION.md) pour la mission principale.

Les anciens fichiers et instructions sont conservés dans l'archive locale `Archives/avant-migration-unity-*.zip`.
## Visuels provisoires

Les sprites, neuf images de marche, normal maps et décors déjà présents sont réutilisés. Un fond de combat original a été généré avec l'outil intégré **imagegen** et enregistré dans **`Assets/_Game/Art/Backgrounds/outpost-battle.png`**. L'ambition de ce premier lot est la lisibilité, les couleurs et l'éclairage ; le niveau de finition de Sea of Stars reste une direction, pas un résultat atteint par ces placeholders.

Prompt de génération utilisé :

> Use case: stylized-concept. Asset type: background for a playable retro 16-bit science-fiction JRPG turn-based battle. Wide 16:9 image. An abandoned little space outpost on a purple alien moon at dusk, distant ringed planet and sparse stars, old metal landing deck in foreground, luminous cyan plants along the edges and a few warm amber lamps. Pixel art with crisp square pixel clusters and limited palette, reminiscent of modern SNES-inspired RPG environments. Simple prototype visual, atmospheric readable shapes. Reserve the broad middle foreground for two game characters added later: an unobstructed horizontal metal floor spanning the width, with no foreground objects obscuring it. Horizon in upper third. Indigo shadows, soft cyan and amber accents. NO characters, NO enemies, NO text, NO interface, NO border, NO logos.

