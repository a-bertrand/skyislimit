# Désert modulaire — guide Unity

Le projet actif contient uniquement le désert et ses outils. La station, l'intérieur de la grotte, la quête, les combats et les anciens prototypes sont archivés hors de `Assets` dans `Archives/avant-nettoyage-desert-20261101-164109.zip`. Le vaisseau, les créatures et l'entrée de grotte restent des éléments du terrain de test.

## Tester

**Tools → RPG → Ouvrir le désert**, puis **Play**. Marcher avec ZQSD/WASD, les flèches ou le stick gauche. Échap/Start met en pause.

La scène `Assets/_Game/Scenes/DesertModulaire.unity` est le seul point d'entrée du build. `Scenes/Tests/ArbresVent.unity` sert à comparer les arbres. Aucun décor n'est reconstruit au lancement.

## Éditer le niveau

**Tools → RPG → Éditer le niveau** ouvre `Assets/_Game/Prefabs/Levels/Asterion.prefab`.

- **Sol · sable**, **Chemin · tuiles**, **Aire d'atterrissage · dalles** : Tilemaps éditables avec **Window → 2D → Tile Palette**. Tuiles dans `Art/DesertModular/Tiles`. Sable : cellules de 2 unités ; chemin et dalles : 1 unité. Le chemin raccorde ses bords automatiquement ; peindre des passages d'au moins deux cellules de large.
- **Falaises et végétation · prefabs** : décors réutilisables.
- **Objets** : vaisseau, créatures animées, rochers, entrée de grotte et repère de départ.

**Tools → RPG → Objets → Ouvrir les prefabs** sélectionne le kit. Glisse un prefab dans le niveau pour ajouter un exemplaire.

Les changements dans le prefab s'appliquent à ses instances. Une modification dans la scène est un override : **Overrides → Apply** la reporte sur le prefab, **Revert** revient au modèle. Les overrides préexistants ont été conservés. Les modifications en Play sont temporaires.

## Collisions et profondeur

La collision bloque le mouvement ; le tri d'affichage décide ce qui masque le personnage.

Pour un arbre, ouvre son prefab et utilise **Polygon Collider 2D → Edit Collider**. Trace l'emprise du tronc, pas celle du feuillage. Éditer `Arbre-Xeno.prefab` applique la modification aux trois variantes, sauf override de collision.

Les falaises ont un enfant **Point de tri · emprise au sol**, portant le **Sorting Group**, centré dans leur collision. Après modification de l'emprise, utilise le menu contextuel **Modular Obstacle → Recentrer le point de tri au sol**. Pour un long relief avec plusieurs profondeurs, utilise plusieurs modules.

L'ombre de contact est un petit visuel transparent sous l'objet ; elle n'intervient pas dans la collision.

## Arbres, vent, sable et empreintes

**Tools → RPG → Objets → Ouvrir les trois arbres** sélectionne les variantes **Parasol**, **Fourchu** et **Elance**, héritées d'`Arbre-Xeno.prefab`.

**Tools → RPG → Vent → Régler le vent commun** ouvre `Art/DesertTrees/Vent-Desert.asset`. Direction, force et rafales sont partagées par feuillage, sable et érosion des traces.

- **Sand Speed** : vitesse du sable.
- **Sand Density** : quantité de sable.
- **Footprint Erosion** : usure des traces par le vent.

**Tree Wind** anime le haut du sprite sans déplacer son Transform ni son collider. **Trunk Anchor** et **Canopy Start** règlent la hauteur à partir de laquelle le feuillage peut bouger.

**Footstep Trail** règle distance entre les pas (**Stride**), écartement (**Foot Separation**), durée (**Lifetime**) et nombre maximal (**Capacity**). Les empreintes apparaissent sur sable et chemin, jamais sur les dalles. Prefab commun : `Prefabs/DesertEffects/Empreinte.prefab`.

**Tools → RPG → Vent → Ouvrir la démonstration** compare les trois arbres.

## Assembler une image découpée

Avec un PNG en **Sprite Mode → Multiple**, sélectionne **Navette → Visuel**, puis **Tools → RPG → Sprites → Assembler depuis l'image**. Coche les découpes et clique sur **Assembler / mettre à jour**.

**Sprite Assembly → Recaler les morceaux depuis l'image** actualise l'assemblage après modification des rectangles dans le Sprite Editor. Matériaux, colliders et tri sont préservés. Ctrl+Z annule le recalage.

Les enfants restent à **Position (0,0,0)** et **Scale (1,1,1)** grâce à un pivot commun. Pour agrandir le vaisseau, change le **Scale de Navette**, à la racine.

Ordres de rendu : **−50** sous le personnage, **0** pour le tri par position, **10** pour un surplomb. Les Sorting Groups des morceaux utilisent **Sort at Root**. Les collisions se règlent séparément.

Le PNG est partagé ; les sprites dérivés sont dans `Art/Assemblages`. Les rectangles définissent les pixels affichés : un recouvrement peut dessiner certains pixels deux fois. Pour les futurs objets, Aseprite et PSD peuvent générer un prefab depuis des calques.

## Passages entre le désert et la grotte

Les scènes `Desert` et `Desert - Grotte` sont reliées par deux déclencheurs.
Ouvre **Tools → RPG → Passages → Ouvrir le desert seul**, lance Play et marche
vers le haut dans l'entrée de grotte. Le passage de retour se trouve sous
l'arche rocheuse à l'intérieur. Le joueur arrive en retrait du déclencheur.

Chaque scène contient une racine **Passages**. Le rectangle orange représente
le portail et la croix cyan indique le point d'arrivée, avec Gizmos activé.

- Dans `Desert`, **TP vers Grotte** vise la scène `Desert - Grotte` et l'Id `DepuisDesert`.
- Dans `Desert - Grotte`, **TP vers Desert** vise la scène `Desert` et l'Id `DepuisGrotte`.
- Déplace les objets **TP** avec l'outil Move. Ajuste la surface de détection dans **Box Collider 2D → Size**, avec **Is Trigger** coché.
- Déplace les objets **Arrivee** sur une zone praticable, à distance des déclencheurs.

Pour ajouter un nouveau passage, crée un Empty dans la scène de départ et
ajoute **Scene Portal**. Glisse le fichier de la scène cible dans
**Scene de destination** et renseigne **Id du point d'arrivee**.
Dans la scène cible, crée un Empty avec **Scene Spawn Point**, donne-lui
exactement le même **Id** et place-le au point de sortie voulu.
Ajoute la scène cible à **File → Build Profiles → Scene List**.
Un joueur avec **Player Movement**, un **Rigidbody2D** et un **Collider2D** doit
être présent dans chaque scène. Assigne ce joueur au **Target** de **Camera Follow**.

Le chargement utilise **Single**. Chaque destination fournit son joueur,
sa caméra et sa lumière globale. Le désert démarre à une intensité de 1 et
la grotte à 0, avec la lampe du joueur. Les menus **Ouvrir le desert seul** et
**Ouvrir la grotte seule** permettent d'éditer chaque éclairage séparément.

**Tools → RPG → Passages → Verifier l'aller-retour en Play** teste deux
allers-retours par déplacement réel. Le rapport est enregistré dans
`Logs/scene-portal-checks.txt` et les captures dans `output/scene-portals`.

## Lumières et ombres des objets

Les décors de `Prefabs/DesertModular` utilisent des matériaux éclairés. Le vent
des arbres et des herbes reste actif. Les objets solides possèdent un enfant
**Ombres 2D - emprise au sol** avec les formes qui bloquent les lumières locales.
Les petites plantes traversables reçoivent l'éclairage sans projeter de grandes
ombres. Les petites ombres de contact existantes sont conservées.

Pour voir les ombres, sélectionne une **Light 2D** locale, active **Shadows**
et règle **Strength** au-dessus de zéro. Les **Target Sorting Layers** doivent
inclure le sol et les objets concernés. Une **Global Light 2D** ne projette pas
d'ombre. Pour un essai, baisse son **Intensity** vers 0,1 et déplace la lampe
de part et d'autre d'un rocher. Remets ensuite l'ambiance souhaitée.

Pour ajuster une ombre, ouvre le prefab, sélectionne **Ombres 2D - emprise au sol**
puis **Forme 1**, et utilise **Shadow Caster 2D → Casting Source → Shape Editor →
Edit Shape**. Les formes d'ombre et les colliders sont indépendants. Après une
modification de collider, ajuste aussi l'ombre si nécessaire.

**Tools → RPG → Eclairage → Mettre a jour les objets** convertit les anciens
matériaux et ajoute les formes manquantes. Les contours déjà présents sont
conservés. **Verifier les lumieres et les ombres** teste le rendu dans une scène
temporaire et conserve la scène de travail. Rapports et captures dans
`output/decor-lighting`.

Les zones claires ou sombres dessinées dans l'image restent fixes. Les sprites
n'ont pas de carte de relief dédiée. Les instances liées aux prefabs héritent
des changements, sauf pour les propriétés remplacées dans leurs Overrides.

L'ambiance coucher de soleil du désert utilise la **Global Light 2D** avec
**Color #FFD0A6** (pêche dorée) et **Intensity 0,68**. Elle est fixe et garde les
lampes locales existantes. Modifie ces deux champs pour ajuster la chaleur et
la luminosité. **Tools → RPG → Eclairage → Ambiance coucher de soleil du desert**
réapplique ces valeurs et enregistre la scène après une copie de sauvegarde.
L'objet **Soleil - fin de journee** projette les silhouettes au sol dès le
lancement. Dans **Sun Shadows 2D**, **Shadow Direction** règle leur direction,
**Length** leur longueur et **Opacity** leur force. Les ombres sont fusionnées
dans un masque commun et ne s'assombrissent pas en se superposant. Celle du
personnage s'arrête lorsqu'elle rencontre un collider solide.

Le pied des falaises est relevé colonne par colonne dans leurs sprites. Après
une retouche d'image, utilise **Tools → RPG → Eclairage → Recaler et fusionner
les ombres solaires** pour actualiser ces profils et enregistrer la scène.
Ce sont des projections au sol adaptées au décor 2D. Les lumières locales
conservent leurs Shadow Caster 2D. Les ombres solaires ne sont actives que dans
la scène qui contient **Soleil - fin de journee**.

## Organisation des dossiers

| Dossier | Contenu |
| --- | --- |
| `Assets/_Game/Scenes` | Désert et démonstration dans Tests |
| `Assets/_Game/Prefabs/Levels` | Niveau Asterion |
| `Assets/_Game/Prefabs/DesertModular` | Décors et variantes |
| `Assets/_Game/Prefabs/DesertEffects` | Empreinte |
| `Assets/_Game/Art` | Images, tuiles, matériaux, shaders et sprites utilisés |
| `Assets/_Game/Scripts` | Déplacements, objets et effets |
| `Assets/Editor` | Menus, inspectors, importeur et contrôles |
| `Contexts` | Intentions artistiques et objectifs futurs |
| `Archives` | Anciennes versions récupérables hors Unity |

Caméra : **640 × 360**, **32 pixels par unité**, agrandissement Point, sans post-traitement.

## Vérifications

**Tools → RPG → Vérifications** propose les contrôles des références, du terrain et des collisions, du vent et des empreintes, ainsi que de l'animation des arbres. Les tests Play quittent Play à leur terme.

Rapports dans `Logs`, captures et provenance des images dans `output`. Les anciens outils de génération et d'installation sont archivés ; l'édition se fait sur les prefabs existants.
