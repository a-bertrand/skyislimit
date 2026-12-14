# Règles de génération des environnements

Mise à jour du 4 novembre 2026.

## Paramètres à préciser pour chaque demande

- Le biome et les matières de sol, de relief, de végétation et d'eau.
- Le contexte extérieur ou intérieur.
- Les références visuelles approuvées et la caméra fixe.
- Le nombre de variations, fixé par défaut à **10 par catégorie**.
- Les catégories adaptées au lieu et la destination des assets Unity.

## Style de référence

Le désert utilise les prefabs Falaise-Large, Falaise-Angle et Arbre-Xeno dans
Assets/_Game/Prefabs/DesertModular/Exterieur70. Observer leurs sprites avant de générer.
Le grès est terracotta, les sommets pêche lumineux, les arêtes crème et les
creux brun-violet profond. Les troncs gris-beige ont des reliefs ivoire.
Le feuillage bleu-vert présente des ombres denses et des pointes sauge.
Les variations gardent cette saturation, ce contraste et la densité de détail.
La lumière vient du haut à gauche. Les silhouettes et les contours sont nets.

Pour les autres biomes, adapter les matières et la palette tout en conservant
la lisibilité des plans, le contraste et la cohérence de l'éclairage.

## Une planche utilisable et des prefabs

Livrer une seule planche PNG principale, accompagnée d'une Tile Palette Unity
et de prefabs pour les décors. Ranger les sources ImageGen, prompts, inventaire
et preuves d'assemblage dans _work. Donner le nom de la palette à sélectionner.
Les textes, légendes et traits de grille figurent dans le guide de repérage.

Une case mesure exactement **70 × 70 pixels réels**. La taille totale est un
multiple de 70. Les pièces occupent des rectangles entiers de cette grille.
Les sprites importés utilisent 70 PPU, Point, aucune compression, aucun mipmap,
NPOT None, un Scale de 1 et une Grid Cell Size de 1 × 1.
Le découpage utilise Grid By Cell Size 70 × 70, Offset 0 et Padding 0.
Max Size couvre les dimensions réelles du PNG, avec 4096 pour la présente planche.

Un changement de rangement crée une nouvelle version de l'atlas et de ses
assets. Les identifiants des assets existants et les éditions de scène sont
conservés. Une réimportation de la même version garde ses identifiants.

## Rangement des pièces

Regrouper d'abord par famille de terrain. Utiliser le même ordre dans toutes
les familles pour permettre une recherche visuelle immédiate.

1. Centres et variantes de matière.
2. Bords droits N, E, S, O.
3. Angles sortants NO, NE, SE, SO.
4. Angles rentrants NO, NE, SE, SO.
5. Passages étroits verticaux et horizontaux, extrémités et pièce isolée.
6. Jonctions en T.
7. Combinaisons complexes et croisements.

Les angles d'un même type se suivent. Les variantes d'une même pièce se suivent.
Réserver des rangées séparées aux parois hautes, basses et seules, puis aux
terminaisons arrondies et aux escaliers. Regrouper les arbres entre eux, les
rochers entre eux, les plantes entre elles et les grandes falaises entre elles.
Décrire les emplacements en lignes et colonnes depuis le coin supérieur gauche.

## Raccords et orientations

Le nord est en haut. N/E/S/O désignent les directions dans une caméra fixe.
Dessiner les volumes selon leur orientation avec un éclairage constant.
Le dessus se raccorde au sol de même altitude, les faces au pied du relief.

Chaque famille de contour couvre les **47 configurations normalisées** des
huit voisins N, NE, E, SE, S, SO, O, NO. Une diagonale intervient lorsque ses
deux voisins cardinaux sont présents. Les directions, les angles, les passages
étroits, les extrémités, les T et les combinaisons sont tous représentés.

Les pièces compatibles possèdent les mêmes profils de bord. Les variations
changent les détails intérieurs, l'érosion et les motifs tout en maintenant
les hauteurs de jointure et les ouvertures. Vérifier aussi la bande de texture
autour de la jointure pour éviter un fondu flou ou une couture visible.

Les sols sont opaques. Les chemins sont des superpositions avec une vraie
transparence autour de la matière du chemin. Les contours de l'eau peu profonde
rejoignent le sable. L'eau profonde rejoint l'eau peu profonde, avec au moins
une case de transition peu profonde entre l'eau profonde et la berge.
La plateforme et le sommet de montagne partagent une matière commune.

## Quantité des variations

Prévoir **10 variantes visuellement distinctes** par matière principale et par
catégorie de décor demandée. Pour le désert extérieur, cela comprend les cinq
matières sable, chemin, sommet, eau peu profonde et eau profonde, puis 10 arbres,
10 rochers, 10 plantes et 10 grandes falaises.

Les silhouettes, proportions naturelles, branches, groupes rocheux et formes
de relief varient réellement. Garder une échelle commune des détails.
Les 47 orientations restent un ensemble structurel complet pour chaque famille.
Le nombre de variantes de matière et d'objet s'ajoute à cet ensemble.

## Relief modulaire commun

Prévoir 10 milieux interchangeables pour chaque série de parois.

- Paroi haute complète de 4 × 4 cases, avec une ligne de sommet et trois de face.
- Paroi basse complète de 4 × 3 cases, avec une ligne de sommet et deux de face.
- Face seule de 4 × 3 cases.
- Terminaisons arrondies gauche et droite, regroupées par hauteur.
- Escaliers montant vers le nord dans une façade sud, en largeurs de 2 et 3 cases.

Aligner les strates importantes et les raccords sur les multiples de 70 pixels.
Les paliers utilisent la matière du sommet. Les collisions du niveau doivent
ménager les passages au niveau des escaliers.

## Extérieurs et fermeture de la carte

Ajouter **10 grandes falaises de fermeture en prefabs**, inspirées de
Falaise-Large, pour créer la profondeur et délimiter la zone jouable.

Couvrir les longues façades, les angles gauche et droit, les retours latéraux,
les angles de premier plan, un renfoncement et une terminaison arrondie.
Prévoir des volumes assez larges pour composer une ceinture de relief.
Leur silhouette, leurs strates, leurs sommets et leurs ombres sont cohérents.

Les grands volumes se composent par recouvrement de leurs masses rocheuses.
La bande de raccord et les façades modulaires servent aux sections nécessitant
une répétition exacte sur la grille. Vérifier une composition de fermeture
avec les angles et les côtés avant livraison.

Adapter ce rôle au biome, par exemple escarpements de glace, remparts, parois
de canyon, talus boisés ou formations volcaniques.

## Intérieurs

Fermer la carte avec les murs de la salle, les parois latérales, les angles
intérieurs et les lèvres de plafond propres au lieu. Les entrées, couloirs et
alcôves utilisent ces mêmes matières et raccords.

Pour une grotte sableuse, utiliser un sol beige, des parois brunes creusées,
des surplombs et un toit brun-charbon. Les grandes falaises extérieures sont
réservées aux déclinaisons de plein air. Adapter les 10 variations aux décors
pertinents de l'intérieur, tels que piliers, concrétions, rochers et débris.

La livraison de référence intérieure se trouve dans output/grotte-sable-70.
La nouvelle règle s'applique aux prochaines générations de cet intérieur.

## Prefabs Unity

Fournir un sprite entier persistant par décor avec un pivot au pied,
Sprite Sort Point Pivot, Sorting Layer Default et Order in Layer 0.
Utiliser Sprite-Lit-Default pour recevoir l'éclairage 2D des scènes.
Conserver les shaders de vent compatibles avec l'éclairage 2D pour les arbres,
l'herbe et l'eau. Les variantes sans éclairage ne servent pas aux objets du décor.
Tester les décors avec une lumière d'intensité zéro puis un.

Les objets solides possèdent des Shadow Caster 2D sur des enfants dédiés,
avec des contours dérivés de leur emprise au sol. Préserver les colliders et
les formes d'ombre déjà personnalisées. Les arches gardent leur passage libre
entre les deux pieds. Les petites plantes traversables reçoivent la lumière
sans créer de grands obstacles lumineux. Les ombres de contact restent séparées.
Tester une lumière locale avec Shadows activé à gauche puis à droite.
La Global Light règle l'ambiance et ne produit pas d'ombres portées.

Pour un soleil extérieur, SunShadows2D projette les silhouettes dans une direction
commune et fusionne leur couverture avec un maximum, afin d'éviter le cumul.
Les falaises utilisent les profils de pixels opaques de SunShadowFootprints
pour garder les ombres attachées au pied réel du dessin. Recalculer ces profils
après une retouche des sprites. Garder ce contrôleur hors des scènes intérieures.

Les ombres et reflets dessinés dans les sprites restent fixes. Ne pas promettre
une réaction de relief sans normal maps dédiées. Pour les lampes et écrans,
séparer le corps, la partie lumineuse et la Light 2D pour gérer leur extinction.

Les arbres et les rochers disposent d'une collision au pied. Les grandes
falaises disposent d'une emprise au sol adaptée à leur silhouette.
Les petites plantes sont traversables. Le tri en Y suit l'emprise au sol.

Créer les assets avec AssetDatabase et PrefabUtility. Préserver les GUID,
les références de sprites et les collisions personnalisées lors des relances.
Les décors sont directement plaçables depuis leur dossier de prefabs.

## Préparation et validation

Générer les illustrations et retouches artistiques avec ImageGen.
La préparation technique extrait les objets, recadre, échantillonne au plus
proche voisin, compose les quartiers et normalise les profils de raccord.
Inspecter les sources avant extraction, notamment leurs limites et leur alpha.

Avant livraison, vérifier le PNG final, ses dimensions, les 70 × 70, la
transparence, les 47 cas par famille, les 10 variations, les escaliers, les
arrondis et les raccords de toutes les paires de façades.
Assembler des chemins en virage et en T, un contour fermé, un trou, une
plateforme et une zone d'eau profonde dans son eau peu profonde.
Vérifier le montage de fermeture extérieure avec les grandes falaises.
Contrôler les prefabs, les matériaux, les pivots, les collisions et la stabilité
des identifiants après deux préparations. Conserver la scène Unity de travail.

## Livraison désert extérieur actuelle

- Planche output/desert-exterieur-70/desert-exterieur-70.png.
- Format 3500 × 3080 pixels, 50 colonnes et 44 lignes.
- Palette Unity Desert-Exterieur-70.
- Art dans Assets/_Game/Art/DesertModular/Exterieur70.
- Prefabs dans Assets/_Game/Prefabs/DesertModular/Exterieur70.
- 5 familles de 47 contours, 50 variantes de matière, 10 façades par hauteur,
  4 arrondis, 4 escaliers et 40 prefabs de décor.
- Rangement détaillé dans output/desert-exterieur-70/LIRE-MOI.txt.

## Prompt commun réutilisable

```text
Create {ENVIRONMENT_KIND} environment assets for {BIOME}, using the approved
reference images for the fixed top-down oblique camera, material detail,
strong contrast and upper-left lighting.

Use {GROUND}, {ROCK}, {WATER}, {VEGETATION} with coherent texture scale.
Preserve bright readable tops, distinct edge highlights and deep contact shadows.
Provide 10 distinct variations per requested material and decoration category.
Keep common connection profiles and elevation across all compatible variants.

Terrain families cover all 47 normalized eight-neighbor cases.
Group each family by centers, N/E/S/W edges, convex corners, concave corners,
narrow passages, ends, T junctions and complex combinations.
Keep all corners of the same type adjacent. Use the same layout per family.
Paths have real alpha transparency outside their surface.
Platform and mountain summits share the same material.
Deep water connects to shallow water, then shallow water connects to the shore.

For EXTERIORS, provide 10 substantial environment-closing cliff modules,
using Falaise-Large as the desert reference, with straight fronts, corners,
side returns, foreground pieces, a recess and a rounded end.
For INTERIORS, use room walls, inner corners, ceiling lips and corridors
appropriate to the environment.

Use exact 70x70 final cells, zero slicing offset and zero padding.
Large assets occupy integer cell rectangles. Supply whole-object Unity prefabs
with foot pivots, appropriate collisions and Sprite-Lit-Default materials.
The main deliverable is one packed atlas and one organized Unity Tile Palette.
Store prompts, source artwork and validation previews in _work.
```
