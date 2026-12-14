using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using static DesertBiomeAtlas;

public static class DesertExteriorAtlas
{
    const int Cell = 70;
    static readonly Dictionary<int, Point> Layout = new Dictionary<int, Point>();
    static readonly Dictionary<int, string> Labels = new Dictionary<int, string>();
    static StringBuilder inventory;

    static void Group(int row, string name, int[] masks, string[] suffixes)
    {
        for (int index = 0; index < masks.Length; index++)
        {
            Layout.Add(masks[index], new Point(index, row));
            Labels.Add(masks[index], name + "_" + suffixes[index]);
        }
    }

    static void PrepareLayout(List<int> masks)
    {
        Layout.Clear();
        Labels.Clear();
        Group(0, "Centre", new[] { 255 }, new[] { "Plein" });
        Group(1, "Bord", new[] { 124, 241, 199, 31 }, new[] { "N", "E", "S", "O" });
        Group(2, "AngleSortant", new[] { 28, 112, 193, 7 }, new[] { "NO", "NE", "SE", "SO" });
        Group(3, "AngleRentrant", new[] { 127, 253, 247, 223 }, new[] { "NO", "NE", "SE", "SO" });
        Group(4, "Passage", new[] { 17, 68, 1, 4, 16, 64, 0 }, new[] { "NS", "EO", "BoutN", "BoutE", "BoutS", "BoutO", "Isole" });
        Group(5, "JonctionT", new[] { 84, 81, 69, 21 }, new[] { "SansN", "SansE", "SansS", "SansO" });
        var remaining = masks.Where(mask => !Layout.ContainsKey(mask)).OrderBy(mask => mask).ToArray();
        for (int index = 0; index < remaining.Length; index++)
        {
            Layout.Add(remaining[index], new Point(index % 10, 6 + index / 10));
            Labels.Add(remaining[index], "Combinaison_" + remaining[index].ToString("D3"));
        }
        if (Layout.Count != 47) throw new InvalidDataException("47 configurations attendues.");
    }

    static void Put(Bitmap atlas, string name, Color[] pixels, int column, int row, int width = 70, int height = 70, int mask = -1)
    {
        Place(atlas, pixels, column, row, width, height);
        inventory.AppendLine($"{name},{column},{row},{width / 70},{height / 70},{mask}");
    }

    public static void Build(string project)
    {
        string folder = Path.Combine(project, "output/desert-exterieur-70");
        string work = Path.Combine(folder, "_work");
        string approved = Path.Combine(project, "output/desert-complet-70/_work");
        string contrast = Path.Combine(approved, "contrast");
        inventory = new StringBuilder("element,column,row,width_cells,height_cells,mask\n");
        var masks = TerrainOrientations.OrderedConfigurations();
        PrepareLayout(masks);
        using (var materials = new Bitmap(Path.Combine(approved, "materials.png")))
        using (var summitSource = new Bitmap(Path.Combine(contrast, "materials.png")))
        using (var shores = new Bitmap(Path.Combine(approved, "shores.png")))
        using (var path = new Bitmap(Path.Combine(approved, "path-transparent.png")))
        using (var contours = new Bitmap(Path.Combine(contrast, "terrain-contours.png")))
        using (var walls = new Bitmap(Path.Combine(contrast, "cliffs-final.png")))
        using (var ends = new Bitmap(Path.Combine(contrast, "cliff-ends.png")))
        using (var stairs = new Bitmap(Path.Combine(contrast, "stairs.png")))
        using (var atlas = new Bitmap(3500, 3080, PixelFormat.Format32bppArgb))
        {
            var matter = new[] { MaterialVariants(materials, 0, 0, 10), MaterialVariants(materials, 1, 0, 10),
                MaterialVariants(summitSource, 2, 0, 10), MaterialVariants(materials, 0, 1, 10), MaterialVariants(materials, 1, 1, 10) };
            string[] materialNames = { "Sable", "Chemin", "Sommet", "EauClaire", "EauProfonde" };
            for (int group = 0; group < matter.Length; group++)
            for (int variant = 0; variant < 10; variant++)
                Put(atlas, materialNames[group] + "_Variation_" + (variant + 1).ToString("D2"), matter[group][variant], group * 10 + variant, 0);
            var sand = matter[0][0];
            var summit = matter[2][0];
            var families = new[] {
                CreateFamily("Chemin", 0, 2, TransparentPathMaster(path, matter[1][0]), new Color[4900], true),
                CreateFamily("Plateforme", 10, 2, RockyMaster(contours, false, summit, sand), sand),
                CreateFamily("Montagne", 20, 2, RockyMaster(contours, true, summit, sand), sand),
                CreateFamily("EauClaire", 30, 2, TransitionMaster(shores, 1, matter[3][0], sand), sand, true),
                CreateFamily("EauProfonde", 40, 2, TransitionMaster(shores, 2, matter[4][0], matter[3][0]), matter[3][0], true)
            };
            foreach (var family in families)
            for (int index = 0; index < masks.Count; index++)
            {
                var position = Layout[masks[index]];
                Put(atlas, family.Name + "_" + Labels[masks[index]], family.Tiles[index], family.Column + position.X, family.Row + position.Y, mask: masks[index]);
            }

            var faces = WallVariants(walls, false, 10);
            var high = new List<Color[]>();
            var low = new List<Color[]>();
            for (int index = 0; index < 10; index++)
            {
                high.Add(CompleteWall(families[2], faces[index], sand, masks, false, false, 210));
                low.Add(CompleteWall(families[2], faces[index], sand, masks, false, false, 140));
                Put(atlas, "ParoiHaute_" + (index + 1).ToString("D2"), high[index], index * 4, 12, 280, 280);
                Put(atlas, "ParoiBasse_" + (index + 1).ToString("D2"), low[index], index * 4, 16, 280, 210);
                Put(atlas, "FaceSeule_" + (index + 1).ToString("D2"), faces[index], index * 4, 19, 280, 210);
            }
            for (int side = 0; side < 2; side++)
            {
                var topHigh = CompleteWall(families[2], faces[0], sand, masks, side == 0, side == 1, 210);
                var topLow = CompleteWall(families[2], faces[0], sand, masks, side == 0, side == 1, 140);
                Put(atlas, "ArrondiHaut_" + (side == 0 ? "O" : "E"), RoundedEnd(ends, side == 0, high[0], topHigh, 210), 40 + side * 2, 12, 140, 280);
                Put(atlas, "ArrondiBas_" + (side == 0 ? "O" : "E"), RoundedEnd(ends, side == 0, low[0], topLow, 140), 40 + side * 2, 16, 140, 210);
            }
            Put(atlas, "EscalierHaut_Etroit", StairModule(stairs, false, high[0], summit, 210), 44, 12, 140, 280);
            Put(atlas, "EscalierHaut_Large", StairModule(stairs, true, high[0], summit, 210), 46, 12, 210, 280);
            Put(atlas, "EscalierBas_Etroit", StairModule(stairs, false, low[0], summit, 140), 44, 16, 140, 210);
            Put(atlas, "EscalierBas_Large", StairModule(stairs, true, low[0], summit, 140), 46, 16, 210, 210);
            PackDecorations(atlas, work);
            atlas.Save(Path.Combine(folder, "desert-exterieur-70.png"), ImageFormat.Png);
            File.WriteAllText(Path.Combine(work, "inventaire.csv"), inventory.ToString());
            Validate(atlas, families, matter, new[] { high, low, faces }, masks, work);
            Preview(atlas, families, masks, work);
        }
    }

    static void PackDecorations(Bitmap atlas, string work)
    {
        int[][] limits = { new[] { 0, 536, 861, 1315, 1590, 2172 }, new[] { 0, 435, 860, 1295, 1745, 2172 } };
        for (int sheet = 0; sheet < 2; sheet++)
        using (var trees = new Bitmap(Path.Combine(work, sheet == 0 ? "arbres-01-05.png" : "arbres-06-10.png")))
        for (int index = 0; index < 5; index++)
        {
            var crop = Relative(trees, limits[sheet][index] / 2172f, 0, (limits[sheet][index + 1] - limits[sheet][index]) / 2172f, 1);
            int variant = sheet * 5 + index;
            Put(atlas, "Arbre_" + (variant + 1).ToString("D2"), Cutout(trees, crop, 350, 350, .55), variant * 5, 23, 350, 350);
        }
        using (var props = new Bitmap(Path.Combine(work, "rochers-plantes.png")))
        for (int index = 0; index < 20; index++)
        {
            bool plant = index >= 10;
            int variant = index % 10;
            int width = plant ? 140 : 210;
            int[] rockColumns = { 0, 340, 620, 920, 1220, 1536 };
            float cropLeft = plant ? index % 5 / 5f : rockColumns[index % 5] / 1536f;
            float cropWidth = plant ? 1 / 5f : (rockColumns[index % 5 + 1] - rockColumns[index % 5]) / 1536f;
            float cropTop = index >= 10 && index < 15 ? .53f : index / 5 / 4f;
            float cropHeight = index >= 10 && index < 15 ? .21f : 1 / 4f;
            var crop = Relative(props, cropLeft, cropTop, cropWidth, cropHeight);
            Put(atlas, (plant ? "Plante_" : "Rocher_") + (variant + 1).ToString("D2"), Cutout(props, crop, width, width, plant ? .45 : .65),
                plant ? 30 + variant * 2 : variant * 3, 28, width, width);
        }
        for (int sheet = 0; sheet < 5; sheet++)
        using (var cliffs = new Bitmap(Path.Combine(work, $"falaises-{sheet * 2 + 1:00}-{sheet * 2 + 2:00}.png")))
        for (int side = 0; side < 2; side++)
        {
            int variant = sheet * 2 + side;
            var pixels = Cutout(cliffs, Relative(cliffs, side * .5f, 0, .5f, 1), 700, 420, .6);
            Put(atlas, "FalaiseFermeture_" + (variant + 1).ToString("D2"), pixels, variant % 5 * 10, 32 + variant / 5 * 6, 700, 420);
        }
    }

    static void Validate(Bitmap atlas, Family[] families, List<Color[]>[] matter, List<Color[]>[] wallGroups, List<int> masks, string work)
    {
        int errors = 0, checks = 0;
        var random = new Random(701003);
        foreach (var family in families)
        for (int iteration = 0; iteration < 80; iteration++)
        {
            var cells = new bool[20, 20];
            for (int y = 0; y < 20; y++)
            for (int x = 0; x < 20; x++) cells[x, y] = random.NextDouble() < .7;
            for (int y = 0; y < 19; y++)
            for (int x = 0; x < 19; x++)
            {
                if (!cells[x, y]) continue;
                var current = family.Tiles[masks.IndexOf(TerrainOrientations.ConfigurationAt(cells, x, y))];
                var east = cells[x + 1, y] ? family.Tiles[masks.IndexOf(TerrainOrientations.ConfigurationAt(cells, x + 1, y))] : family.Exterior;
                var south = cells[x, y + 1] ? family.Tiles[masks.IndexOf(TerrainOrientations.ConfigurationAt(cells, x, y + 1))] : family.Exterior;
                errors += TerrainOrientations.EdgeDifferences(current, east, true);
                errors += TerrainOrientations.EdgeDifferences(current, south, false);
                checks += 2;
            }
        }
        foreach (var variants in matter)
        for (int first = 0; first < 10; first++)
        for (int second = 0; second < 10; second++)
        {
            errors += TerrainOrientations.EdgeDifferences(variants[first], variants[second], true);
            errors += TerrainOrientations.EdgeDifferences(variants[first], variants[second], false);
            if (first != second && variants[first].SequenceEqual(variants[second])) throw new InvalidDataException("Variation de matiere dupliquee.");
        }
        int[] centerMaterial = { 1, 2, 2, 3, 4 };
        for (int family = 0; family < families.Length; family++)
        {
            errors += TerrainOrientations.EdgeDifferences(families[family].Tiles[0], matter[centerMaterial[family]][0], true);
            errors += TerrainOrientations.EdgeDifferences(families[family].Tiles[0], matter[centerMaterial[family]][0], false);
            for (int index = 0; index < masks.Count; index++)
            {
                var position = Layout[masks[index]];
                for (int y = 0; y < 70; y++)
                for (int x = 0; x < 70; x++)
                    if (atlas.GetPixel((families[family].Column + position.X) * 70 + x, (2 + position.Y) * 70 + y).ToArgb() != families[family].Tiles[index][y * 70 + x].ToArgb()) errors++;
            }
        }
        foreach (var walls in wallGroups)
        foreach (var first in walls)
        foreach (var second in walls)
        for (int y = 0; y < first.Length / 280; y++)
            if (first[y * 280 + 279].ToArgb() != second[y * 280].ToArgb()) errors++;
        for (int height = 0; height < 2; height++)
        foreach (int column in new[] { 40, 42, 44, 46 })
        {
            int row = height == 0 ? 12 : 16;
            int width = column == 46 ? 210 : 140;
            for (int y = 0; y < (height == 0 ? 280 : 210); y++)
            {
                if (column != 40 && atlas.GetPixel(column * 70, row * 70 + y).ToArgb() != wallGroups[height][0][y * 280].ToArgb()) errors++;
                if (column != 42 && atlas.GetPixel(column * 70 + width - 1, row * 70 + y).ToArgb() != wallGroups[height][0][y * 280 + 279].ToArgb()) errors++;
            }
        }
        if (!families[1].Tiles[0].SequenceEqual(families[2].Tiles[0])) throw new InvalidDataException("Sommets differents.");
        if (families[0].Tiles.Sum(tile => tile.Count(pixel => pixel.A == 0)) < 20000) throw new InvalidDataException("Chemin sans transparence.");
        string report = $"Dimensions=3500x3080\nCell=70x70\nGroupedFamilies=5x47\nMaterialVariations=5x10\nTrees=10\nRocks=10\nPlants=10\nBoundaryCliffs=10\nWallVariations=3x10\nRoundedEnds=4\nStairs=4\nCheckedEdges={checks}\nMismatches={errors}\nSharedSummit=True\nTransparentPath=True\n";
        File.WriteAllText(Path.Combine(work, "validation.txt"), report);
        if (errors != 0) throw new InvalidDataException(report);
        Console.WriteLine(report);
    }

    static void Paint(Bitmap atlas, Bitmap preview, Family family, bool[,] cells, List<int> masks)
    {
        for (int y = 0; y < cells.GetLength(1); y++)
        for (int x = 0; x < cells.GetLength(0); x++)
        {
            if (!cells[x, y]) continue;
            var position = Layout[TerrainOrientations.ConfigurationAt(cells, x, y)];
            CopyRegion(atlas, preview, family.Column + position.X, family.Row + position.Y, 1, 1, x, y);
        }
    }

    static void Preview(Bitmap atlas, Family[] families, List<int> masks, string work)
    {
        using (var preview = new Bitmap(2100, 1540, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < 22; y++)
            for (int x = 0; x < 30; x++) CopyRegion(atlas, preview, (x * 3 + y * 7) % 10, 0, 1, 1, x, y);
            var road = new bool[30, 22];
            for (int y = 6; y < 22; y++) for (int x = 13; x <= 15; x++) road[x, y] = true;
            for (int y = 12; y <= 14; y++) for (int x = 5; x < 25; x++) road[x, y] = true;
            Paint(atlas, preview, families[0], road, masks);
            var pool = new bool[30, 22];
            var deep = new bool[30, 22];
            for (int y = 7; y < 11; y++) for (int x = 19; x < 26; x++) pool[x, y] = true;
            for (int y = 8; y < 10; y++) for (int x = 21; x < 24; x++) deep[x, y] = true;
            Paint(atlas, preview, families[3], pool, masks);
            Paint(atlas, preview, families[4], deep, masks);
            var platform = new bool[30, 22];
            for (int y = 7; y < 11; y++) for (int x = 5; x < 11; x++) platform[x, y] = true;
            platform[7, 8] = false;
            Paint(atlas, preview, families[1], platform, masks);
            CopyRegion(atlas, preview, 0, 32, 10, 6, 2, 0);
            CopyRegion(atlas, preview, 10, 32, 10, 6, 10, 0);
            CopyRegion(atlas, preview, 0, 32, 10, 6, 18, 0);
            CopyRegion(atlas, preview, 20, 32, 10, 6, 0, 2);
            CopyRegion(atlas, preview, 30, 32, 10, 6, 20, 2);
            CopyRegion(atlas, preview, 40, 32, 10, 6, -3, 6);
            CopyRegion(atlas, preview, 0, 38, 10, 6, 23, 6);
            CopyRegion(atlas, preview, 10, 38, 10, 6, -1, 15);
            CopyRegion(atlas, preview, 20, 38, 10, 6, 21, 15);
            CopyRegion(atlas, preview, 0, 23, 5, 5, 6, 14);
            CopyRegion(atlas, preview, 30, 23, 5, 5, 18, 14);
            CopyRegion(atlas, preview, 3, 28, 3, 3, 9, 8);
            CopyRegion(atlas, preview, 30, 28, 2, 2, 16, 14);
            preview.Save(Path.Combine(work, "assemblage.png"), ImageFormat.Png);
        }
    }
}
