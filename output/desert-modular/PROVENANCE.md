# Ressources du désert modulaire

Génération : outil intégré `imagegen`, 1er novembre 2026. Les PNG originaux sont copiés sans retouche dans `Assets/_Game/Art/DesertModular/`. Le découpage en sprites est effectué dans Unity ; la scène utilise des tuiles et des prefabs indépendants.

| Fichier livré | Utilisation |
| --- | --- |
| `Assets/_Game/Art/DesertModular/ground-atlas.png` | Sable et dalles du vaisseau |
| `Assets/_Game/Art/DesertModular/cliff-atlas.png` | Falaises, piliers et entrée de grotte |
| `Assets/_Game/Art/DesertModular/prop-atlas.png` | Arbre, deux rochers et caisse |
| `Assets/_Game/Art/DesertModular/trail-patch.png` | Chemin avec raccords automatiques, neuf découpes Unity |
| `Assets/_Game/Art/DesertModular/beacon.png` | Balise directionnelle |

Les prompts exacts des deux derniers fichiers sont dans [PROVENANCE-AJUSTEMENTS.md](PROVENANCE-AJUSTEMENTS.md). Les sprites sont conservés dans `DesertSprites.asset`, les objets assemblés dans `Assets/_Game/Prefabs/DesertModular/`. Les PNG n'ont été ni redimensionnés ni détourés par script ; leur alpha est celui de l'outil intégré.

## ground

Transparence : false

Use case: stylized-concept. Asset type: seamless ground texture atlas for Unity Tilemap. Produce a SQUARE 1024x1024 PNG containing precisely four full-bleed SQUARE textures in a regular 2 columns by 2 rows grid, NO gutters or lines. Each quadrant is an independent seamless tile viewed straight overhead, each designed on a coarse logical 32x32 pixel grid enlarged uniformly to 512x512. Top-left: quiet muted terracotta desert sand, extremely subtle low-contrast broad mottling with just a few tiny grains; edges all nearly the same muted warm red-sand colour. Top-right: smooth pale copper-beige compacted sandy trail, same quiet texture but slightly lighter. Bottom-left: dark reddish weathered bedrock ground, restrained broad horizontal cracks with no relief. Bottom-right: worn grey-violet metal landing-pad square floor panel, thin inset seams, restrained warm dust and a few pale cream wear marks; no symbols or lettering. No borders, no rounded corners, no perspective, no rocks or objects, no lighting gradient across a quadrant. The sandy quadrants must repeat without visible square outlines. Three-quarter overhead orthographic 2D JRPG, all objects face south, consistent warm upper-left lighting, copper red sandstone with peach dusty highlights and deep desaturated plum shadows, sparse dusty teal vegetation. Refined modern 16-bit pixel art with crisp intentional stepped pixel clusters, no painterly antialiasing, no blur, no microscopic noise. This is a GAME ASSET, not a scene.

## cliffs

Transparence : true

Use case: stylized-concept. Asset type: transparent modular cliff sprite atlas for a Unity 2D pixel-art RPG. Create ONE SQUARE 1536x1536 spritesheet divided invisibly into EXACTLY 3 equal columns and 2 equal rows (each cell 512x768). Exactly SIX entirely isolated sandstone formations, one per cell, with abundant transparent separation and the entire base visible. No checkerboard, no ground sheet, no labels, no grid. Upper-left: broad low sandstone cliff formation, approximately twice as wide as tall, flat rugged plateau top and vertical south-facing stratified wall, irregular clear foot silhouette. Upper-middle: slightly taller convex corner sandstone cliff with visible top and layered front and right faces. Upper-right: tall narrow pair of eroded sandstone pillars with a clearly visible small footprint. Lower-left: wide low rugged sandstone ridge with broken angular top, viewed from the same perspective. Lower-middle: broad sandstone cave entrance module, dark arched opening at its base, solid rock surrounding the opening, three-quarter overhead, no path painted outside the rock. Lower-right: wide sandstone cliff with an eroded slope at its left end and flat top. No big cast shadows outside the rock; shadows will be added in the game. All six formations from the same biome and texture language; simple broad rock strata, low fine-detail density, strong large readable shapes. Each visible sprite designed at approximately 96-128 logical pixels in width, enlarged with crisp pixel blocks. Three-quarter overhead orthographic 2D JRPG, all objects face south, consistent warm upper-left lighting, copper red sandstone with peach dusty highlights and deep desaturated plum shadows, sparse dusty teal vegetation. Refined modern 16-bit pixel art with crisp intentional stepped pixel clusters, no painterly antialiasing, no blur, no microscopic noise. This is a GAME ASSET, not a scene.

## props

Transparence : true

Use case: stylized-concept. Asset type: transparent environmental sprite atlas for Unity 2D pixel-art desert RPG. ONE SQUARE 1024x1024 sheet with EXACTLY 2 columns by 2 rows, invisible equal 512x512 cells. Four independent fully isolated objects with transparent separation and ample padding, no floor, no checkerboard, no labels. Top-left: a medium squat angular rust-red sandstone boulder, clear faceted top, craggy strata and a narrow uneven base. Top-right: a taller stack of two weathered red sandstone boulders, rounded eroded silhouette. Bottom-left: a striking alien desert tree, chalk-grey twisted narrow woody trunk with a broad umbrella-shaped crown of thick dusty teal succulent leaves; small clearly visible trunk base at the bottom, crown much wider than the trunk, strong readable silhouette, no roots extending to the cell edge. Bottom-right: a squat battered ivory sci-fi cargo crate with muted anthracite inset panels and a small copper latch, a little red dust around its base, perspective matching all the other sprites. Keep every object fully inside its cell. No large cast shadow painted outside the object; add only tight contact shading. Designed with a consistent coarse logical pixel scale around 64x64 per cell, no fine fuzzy detail. Three-quarter overhead orthographic 2D JRPG, all objects face south, consistent warm upper-left lighting, copper red sandstone with peach dusty highlights and deep desaturated plum shadows, sparse dusty teal vegetation. Refined modern 16-bit pixel art with crisp intentional stepped pixel clusters, no painterly antialiasing, no blur, no microscopic noise. This is a GAME ASSET, not a scene.

