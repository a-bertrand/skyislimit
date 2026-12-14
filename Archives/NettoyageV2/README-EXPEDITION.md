# Première mission : le fragment d'Astérion

Dans Unity, ouvre **Tools → RPG → Première mission → Ouvrir la mission**, puis lance **Play**.

## Interface et systèmes de jeu

Le menu **Échap / Tab / Start** reprend `Contexts/Gameplay.md` : navigation à gauche, état du personnage à droite. Souris, flèches et croix directionnelle permettent de choisir ; Entrée / A valide, gauche / B revient à la navigation. Le menu suspend le temps de jeu.

- **Objets** : lire, utiliser et trier les gels médicaux, cellules d'énergie et éclats de résonance. Un objet sans effet n'est pas consommé.
- **Capacités** : consulter les coûts et soigner hors combat avec un module équipé.
- **Équipement** : combinaisons légères, normales ou lourdes, arme, modules et accessoires. Les emplacements, bonus et capacités influencent réellement le combat. Retirer les modules en trop permet de passer à une combinaison plus légère ; changer de combinaison ne recharge pas sa batterie.
- **Carte** : relevé schématique des secteurs visités et position du joueur dans le secteur actuel.
- **Journal** : objectifs et progression de la mission d'Ilyne.
- **Options** : volume, accent cyan/cuivre et profil graphique Unity. Volume et thème sont conservés entre les sessions.
- **Quitter** : confirmation indiquant que cette version ne sauvegarde pas encore la progression sur disque.

Le héros de la mission est **Tech** par défaut. Pour essayer la **Magie**, règle **Starting Hero Discipline → Magic** sur le composant **Sandbox World** de la scène avant de lancer une nouvelle session Play. Les voyages conservent ensuite le profil choisi. Le kit de départ contient les équipements de comparaison ; deux pierres associées débloquent Résonance. Aucun nouvel équipier narratif n'est ajouté.

### Combat ATB

Les jauges avancent simultanément. On peut agir à **50 %**, avec une puissance réduite ; **70 %** donne la puissance normale, **100 %** environ 143 %. Chaque action vide la jauge. Certaines capacités exigent 60 ou 70 %. Les animations et la pause figent la simulation.

Choisis une capacité avec les flèches, la croix directionnelle ou un clic, puis **Entrée / A** ou **Agir**. **G / X** utilise la garde et **Échap / Start** suspend le combat. L'ennemi continue de charger pendant la sélection. Les modules débloquent réparation, missile, drone de soutien et bulles atmosphériques ; les pierres magiques débloquent dégâts élémentaires, protection, affaiblissement et soin combiné. Ces valeurs constituent un premier équilibrage modifiable dans `BattleSkill.cs`.

### Batterie et atmosphère

Les niveaux actuels restent respirables. Pour un futur niveau hostile, décoche **Breathable** dans son composant **World Level**, via l'Inspector Unity. Le chargement du niveau transmet ce réglage à l'exploration et au combat.

En milieu hostile, la batterie alimente l'assistance respiratoire ; vide, elle laisse place à la réserve d'O₂, puis aux dégâts de suffocation. Hors combat, les PV restent à 1 pour permettre un retour aux soins. Les bulles changent temporairement l'atmosphère du combat et l'air irrespirable réduit les dégâts magiques. Médecin, bornes et vaisseau restaurent PV, batterie, magie et O₂. Les ressources restantes sont conservées après une victoire.

### Contrôler l'intégration

**Tools → RPG → Systèmes de jeu → Vérifier inventaire et équipements** exécute les contrôles du modèle hors Play. **Tester interface et combat** démarre Play dans la scène actuellement ouverte et vérifie menu, actions et retour de combat ; utilise `DesertModulaire` pour inclure une rencontre. La scène ouverte est restaurée par Unity à la sortie de Play. Captures et rapport : `output/gameplay-interface/` ; contrôles du modèle : `Logs/gameplay-state-checks.txt`. Les tests purs ATB se trouvent dans `Assets/_Game/Scripts/Combat/Tests/AtbBattleTests.cs`.

Cette passe couvre le menu et les systèmes de combat/exploration du prototype. Navigation spatiale, scans, combats de vaisseaux, puzzles supplémentaires et sauvegarde disque restent à construire.

## Niveaux Unity

Les trois niveaux sont des prefabs dans `Assets/_Game/Worlds/Expedition/` : `Arche`, `Asterion`, `Grotte`. La scène contient une instance visible hors Play. Les déplacements entre cartes chargent ces prefabs ; aucun import LDtk n'est nécessaire.

Pour éditer : **Tools → RPG → Monde Unity → Ouvrir les niveaux**, puis **Éditer**. Le [guide Unity](GUIDE-UNITY.md) détaille les placements, les collisions, les duplications et les modifications de prefab.

**Astérion** est une petite zone modulaire : Tilemaps pour le sol et le chemin, prefabs séparés pour les falaises, arbres, rochers, caisses et entrée de grotte. Les collisions suivent les objets, avec une petite emprise de tronc pour les arbres. Test direct : **Tools → RPG → Désert modulaire → Ouvrir la zone de test**, puis Play. Pour la quête complète, commence dans la station avec le menu Première mission.

Le nouveau kit est dans `Assets/_Game/Art/DesertModular/` et `Assets/_Game/Prefabs/DesertModular/` ; ses prompts sont dans `output/desert-modular/PROVENANCE.md`. La station et l'intérieur de la grotte gardent encore leurs illustrations fixes (`StationV2/` et `PlanetV2/`), avec leur provenance dans `output/station-v2/` et `output/planet-v2/`.

Les arbres du désert ont trois variantes (parasol, fourchu, élancé), avec un vent animé et un profil partagé. **Tools → RPG → Arbres et vent** ouvre les prefabs, les réglages communs et une scène de démonstration. Les collisions personnalisées restent héritées du modèle `Arbre-Xeno.prefab`. Voir le [guide Unity](GUIDE-UNITY.md) pour régler ou mutualiser leurs composants.

Le sable suit désormais la même direction et les mêmes rafales que les arbres. La marche laisse des empreintes alternées sur le sable et le chemin, qui s'effacent avec le vent. Réglages : **Tools → RPG → Vent et sable → Régler le vent commun**. Les falaises utilisent un point de tri dans leur emprise au sol pour gérer le passage devant ou derrière ; leur collision personnalisée est conservée.

## Parcours

1. Dans l'Arche, parle à **Ilyne, l'archiviste**, puis accepte sa mission. Le mécanicien donne un peu de contexte ; le médecin restaure les PV.
2. Rejoins la **navette** et interagis pour arriver directement sur **Astérion**, près du vaisseau posé. Le vol et les combats de vaisseaux sont hors de cette ébauche.
3. Explore le désert rouge. Toucher un monstre lance le combat au tour par tour existant. Les ennemis vaincus disparaissent pour la session et les PV restants sont conservés.
4. Entre dans la **grotte**. Élimine ses monstres, dont le gardien, puis récupère le **fragment de stèle**. Une borne de soin permet de reprendre des forces.
5. Reviens au vaisseau, retourne dans l'Arche et rapporte le fragment à Ilyne. La mission donne **120 crédits**, une seule fois.

Un retour à la station avant d'avoir récupéré le fragment reste possible. Le vaisseau posé permet de se soigner et de rester sur place. Une défaite restaure les PV et ramène au point de départ de la carte sans annuler la quête. La mission peut être rejouée après sa conclusion.

## Commandes

| Action | Clavier | Manette |
| --- | --- | --- |
| Marcher | ZQSD / WASD ou flèches | Stick gauche |
| Interagir / confirmer un dialogue | E | A |
| Attaquer en combat / poursuivre après le combat | Entrée ou Espace | A |
| Se défendre en combat | G | X |
| Menu | Échap | Start |

Les commandes de dialogue et d'interaction sont aussi cliquables. Les dialogues interrompent les déplacements et les rencontres.

## Modifier la mission

- **Monde Unity** : `Assets/_Game/Worlds/Expedition.asset`, avec les prefabs `Arche`, `Asterion` et `Grotte`.
- **Scène** : `Assets/_Game/Scenes/Expedition.unity` ; elle utilise `SandboxCombat` pour les rencontres.
- **Catalogue et monstres** : `Assets/_Game/Data/Expedition/`.
- **Quête, dialogues et HUD** : `Assets/_Game/Scripts/Exploration/ExpeditionMission.cs`.
- **Accès aux niveaux** : `Assets/Editor/WorldEditorWindow.cs`.

Les objets se modifient dans l'éditeur Unity, sans édition manuelle du YAML. Les mondes Nacre et Atelier sont également conservés sous forme de prefabs indépendants.

La progression est mémorisée pendant la session, y compris entre les cartes et les combats. Il n'y a pas encore de sauvegarde sur disque. Le combat reprend le moteur actuel ; le système ATB, les équipements et la gestion d'oxygène décrits dans les intentions du jeu ne sont pas implémentés par cette mission.

## Vérifications relançables

**Tools → RPG → Première mission → Valider les cartes et rencontres** contrôle les ressources, les scènes disponibles, les références des prefabs et les caractéristiques des monstres. Rapport : `Logs/expedition-editmode.txt`.

**Tools → RPG → Première mission → Tester la boucle complète** démarre une nouvelle session et pilote les interactions et les vrais combats : briefing, soin, retour anticipé, défaite, victoires, collecte, remise unique et redémarrage. Enregistre ta scène avant de lancer ce contrôle. Rapport : `Logs/expedition-playmode.txt`, avec les captures `Logs/expedition-*.png`.

Le contrôle automatique déplace le joueur pour atteindre les interactions ; il ne remplace pas un essai au clavier pour évaluer la circulation, la lisibilité et le ressenti.


**Monde Unity → Tester le chargement des niveaux** vérifie les huit cartes converties. **Première mission → Tester le désert, la grotte et la remise** exerce les trajets avec la physique et les combats. Rapports : `Logs/native-world-*.txt` et `Logs/planet-visual-playmode.txt`.
