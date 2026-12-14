using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using static DesertBiomeAtlas;

// Cave artwork shares the desert kit's exact packing, edge matching and sprite scale.
public static class CaveSandAtlas
{
    const int Cell = 70;
    const int Columns = 24;
    const int Rows = 28;

    // Keep complete texture pixels at joins instead of blurring two textures together.
    static readonly int[] JoinThresholds = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    static Color CrispJoin(Color source, Color target, double amount, int x, int y)
    {
        double threshold = (JoinThresholds[(y % 4) * 4 + x % 4] + .5) / 16;
        return amount >= threshold ? target : source;
    }

    static double ChamberCoordinate(int pixel, double first, double last)
    {
        if (pixel < 35) return pixel / 35.0 * first;
        if (pixel >= 175) return last + (pixel - 175) / 35.0 * (1 - last);
        return first + (pixel - 35) / 140.0 * (last - first);
    }

    static Color[] ChamberMaster(Bitmap source, Color[] floor, Color[] exterior)
    {
        var master = new Color[210 * 210];
        for (int y = 0; y < 210; y++)
        for (int x = 0; x < 210; x++)
        {
            // Compress each illustrated rim into a half-cell, preserving the camera.
            int sourceX = (int)(ChamberCoordinate(x, .17, .84) * source.Width / 2);
            int sourceY = Math.Min(source.Height - 1, (int)(ChamberCoordinate(y, .37, .86) * source.Height));
            Color color = source.GetPixel(sourceX, sourceY);
            int textureIndex = y % Cell * Cell + x % Cell;
            int distance = Math.Min(Math.Min(x, 209 - x), Math.Min(y, 209 - y));
            if (distance < 8) color = Blend(color, exterior[textureIndex], (8 - distance) / 8.0);
            if (distance > 32) color = Blend(color, floor[textureIndex], (distance - 32) / 10.0);
            master[y * 210 + x] = color;
        }
        return master;
    }

    static Color[] ShelfMaster(Bitmap source, Color[] floor, Color[] exterior)
    {
        var master = Sample(source, Relative(source, .564f, .174f, .389f, .61f), 210, 210);
        for (int y = 0; y < 210; y++)
        for (int x = 0; x < 210; x++)
        {
            int index = y % Cell * Cell + x % Cell;
            int distance = Math.Min(Math.Min(x, 209 - x), Math.Min(y, 209 - y));
            if (distance < 10) master[y * 210 + x] = exterior[index];
            if (distance > 26) master[y * 210 + x] = Blend(master[y * 210 + x], floor[index], (distance - 26) / 10.0);
        }
        return master;
    }

    static Color[] BackWall(Color[] face, Color[] ceiling)
    {
        var result = new Color[280 * 280];
        for (int y = 0; y < 70; y++)
        for (int x = 0; x < 280; x++) result[y * 280 + x] = ceiling[y * 70 + x % 70];
        Array.Copy(face, 0, result, 70 * 280, face.Length);
        // Keep the generated overhang while joining its dark roof to the rock fill.
        for (int y = 52; y < 70; y++)
        for (int x = 0; x < 280; x++)
            result[y * 280 + x] = Blend(result[y * 280 + x], face[x], (y - 52) / 17.0);
        return result;
    }

    static List<Color[]> InteriorFaces(Bitmap source, Color[] sand)
    {
        var faces = WallVariants(source, true);
        foreach (var face in faces)
        for (int y = 198; y < 210; y++)
        for (int x = 0; x < 280; x++)
            face[y * 280 + x] = Blend(face[y * 280 + x], sand[y % 70 * 70 + x % 70], (y - 198) / 11.0);
        return faces;
    }

    static Color[] SideWall(Bitmap source, bool left, Color[] sand, Color[] ceiling)
    {
        var pixels = Sample(source, Relative(source, left ? 2f / 3 : 5f / 6, 0, 1f / 6, 1), 70, 280);
        for (int y = 0; y < 280; y++)
        for (int x = 0; x < 70; x++)
        {
            int outside = left ? x : 69 - x;
            int inside = 69 - outside;
            int index = y % 70 * 70 + x;
            if (outside < 12) pixels[y * 70 + x] = CrispJoin(pixels[y * 70 + x], ceiling[index], (12 - outside) / 12.0, x, y);
            if (inside < 18) pixels[y * 70 + x] = CrispJoin(pixels[y * 70 + x], sand[index], (18 - inside) / 18.0, x, y);
        }
        var seam = new Color[70];
        for (int x = 0; x < 70; x++) seam[x] = pixels[x];
        for (int inset = 0; inset < 8; inset++)
        for (int x = 0; x < 70; x++)
        {
            pixels[inset * 70 + x] = CrispJoin(pixels[inset * 70 + x], seam[x], (8 - inset) / 8.0, x, inset);
            pixels[(279 - inset) * 70 + x] = CrispJoin(pixels[(279 - inset) * 70 + x], seam[x], (8 - inset) / 8.0, x, inset);
        }
        return pixels;
    }

    static Color[] InnerCorner(Bitmap source, bool left, Color[] back, Color[] side, Color[] sand, Color[] ceiling)
    {
        var pixels = Sample(source, Relative(source, left ? 0 : 1f / 3, 0, 1f / 3, 1), 140, 280);
        for (int y = 0; y < 280; y++)
        for (int x = 0; x < 140; x++)
        {
            int outside = left ? x : 139 - x;
            int opening = 139 - outside;
            int index = y % 70 * 70 + x % 70;
            Color color = pixels[y * 140 + x];
            if (outside < 12) color = CrispJoin(color, ceiling[index], (12 - outside) / 12.0, x, y);
            if (y < 50) color = CrispJoin(color, ceiling[index], (50 - y) / 25.0, x, y);
            if (y > 255)
            {
                bool atSide = left ? x < 70 : x >= 70;
                Color bottom = atSide ? side[x % 70] : sand[x % 70];
                color = CrispJoin(color, bottom, (y - 255) / 24.0, x, y);
            }
            if (opening < 12) color = CrispJoin(color, back[y * 280], (12 - opening) / 12.0, x, y);
            pixels[y * 140 + x] = color;
        }
        return pixels;
    }

    public static void Build(string project)
    {
        string folder = Path.Combine(project, "output/grotte-sable-70");
        string work = Path.Combine(folder, "_work");
        string interior = Path.Combine(work, "interieur");
        var masks = TerrainOrientations.OrderedConfigurations();
        var inventory = new StringBuilder("element,column,row,width_cells,height_cells,mask\n");
        using (var materials = new Bitmap(Path.Combine(interior, "materials.png")))
        using (var contours = new Bitmap(Path.Combine(interior, "contours.png")))
        using (var opening = new Bitmap(Path.Combine(interior, "ouverture-nette.png")))
        using (var walls = new Bitmap(Path.Combine(interior, "walls.png")))
        using (var ends = new Bitmap(Path.Combine(interior, "ends.png")))
        using (var stairs = new Bitmap(Path.Combine(interior, "stairs.png")))
        using (var props = new Bitmap(Path.Combine(interior, "props.png")))
        using (var path = new Bitmap(Path.Combine(interior, "path.png")))
        using (var atlas = new Bitmap(Columns * Cell, Rows * Cell, PixelFormat.Format32bppArgb))
        {
            var sand = MaterialVariants(materials, 0, 0, 8);
            var floor = MaterialVariants(materials, 1, 0, 8);
            var ceiling = MaterialVariants(materials, 2, 0, 8);
            var looseSand = MaterialVariants(materials, 0, 1, 8);
            var materialGroups = new[] { sand, floor, ceiling, looseSand };
            for (int group = 0; group < 4; group++)
            for (int variant = 0; variant < 8; variant++)
            {
                int column = group == 3 ? variant : group * 8 + variant;
                int row = group == 3 ? 1 : 0;
                Place(atlas, materialGroups[group][variant], column, row);
                inventory.AppendLine($"matiere_{group}_{variant},{column},{row},1,1,-");
            }
            var families = new[] {
                CreateFamily("salle", 0, 2, ChamberMaster(contours, sand[0], ceiling[0]), ceiling[0]),
                CreateFamily("plateforme", 8, 2, ShelfMaster(contours, floor[0], sand[0]), sand[0]),
                CreateFamily("sable_clair", 16, 2, TransparentPathMaster(path, looseSand[0]), new Color[Cell * Cell], true)
            };
            foreach (var family in families)
            for (int index = 0; index < masks.Count; index++)
            {
                int column = family.Column + index % 8, row = family.Row + index / 8;
                Place(atlas, family.Tiles[index], column, row);
                inventory.AppendLine($"{family.Name}_{index},{column},{row},1,1,{masks[index]}");
            }

            var faces = InteriorFaces(walls, sand[0]);
            var backWalls = new List<Color[]>();
            var highShelves = new List<Color[]>();
            var lowShelves = new List<Color[]>();
            for (int index = 0; index < faces.Count; index++)
            {
                backWalls.Add(BackWall(faces[index], ceiling[0]));
                highShelves.Add(CompleteWall(families[1], faces[index], sand[0], masks, index == 0, index == 5, 210));
                lowShelves.Add(CompleteWall(families[1], faces[index], sand[0], masks, index == 0, index == 5, 140));
                Place(atlas, backWalls[index], index * 4, 8, 280, 280);
                Place(atlas, lowShelves[index], index * 4, 12, 280, 210);
                Place(atlas, highShelves[index], index * 4, 19, 280, 280);
                inventory.AppendLine($"paroi_fond_{index},{index * 4},8,4,4,-");
                inventory.AppendLine($"plateforme_basse_{index},{index * 4},12,4,3,-");
                inventory.AppendLine($"plateforme_haute_{index},{index * 4},19,4,4,-");
            }
            RectangleF[] propCrops = {
                new RectangleF(20, 100, 370, 390), new RectangleF(414, 50, 310, 450),
                new RectangleF(735, 155, 365, 345), new RectangleF(1110, 130, 420, 370),
                new RectangleF(22, 650, 330, 270), new RectangleF(382, 600, 335, 320),
                new RectangleF(730, 660, 375, 260), new RectangleF(1110, 585, 420, 330)
            };
            for (int index = 0; index < 8; index++)
            {
                var bounds = propCrops[index];
                var crop = Relative(props, bounds.X / 1536, bounds.Y / 1024, bounds.Width / 1536, bounds.Height / 1024);
                Place(atlas, Cutout(props, crop, 210, 280, .5), index * 3, 15, 210, 280);
                inventory.AppendLine($"decor_{index},{index * 3},15,3,4,-");
            }
            for (int side = 0; side < 2; side++)
            {
                int end = side == 0 ? 0 : 5;
                Place(atlas, RoundedEnd(ends, side == 0, highShelves[1], highShelves[end], 210), side * 2, 23, 140, 280);
                Place(atlas, RoundedEnd(ends, side == 0, lowShelves[1], lowShelves[end], 140), 4 + side * 2, 23, 140, 210);
                inventory.AppendLine($"arrondi_haut_{side},{side * 2},23,2,4,-");
                inventory.AppendLine($"arrondi_bas_{side},{4 + side * 2},23,2,3,-");
            }
            Place(atlas, StairModule(stairs, false, highShelves[1], floor[0], 210), 8, 23, 140, 280);
            Place(atlas, StairModule(stairs, true, highShelves[1], floor[0], 210), 10, 23, 210, 280);
            Place(atlas, StairModule(stairs, false, lowShelves[1], floor[0], 140), 13, 23, 140, 210);
            Place(atlas, StairModule(stairs, true, lowShelves[1], floor[0], 140), 15, 23, 210, 210);
            inventory.AppendLine("escalier_haut_etroit,8,23,2,4,-\nescalier_haut_large,10,23,3,4,-");
            inventory.AppendLine("escalier_bas_etroit,13,23,2,3,-\nescalier_bas_large,15,23,3,3,-");
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0;
                var sideWall = SideWall(opening, left, sand[0], ceiling[0]);
                var corner = InnerCorner(opening, left, backWalls[1], sideWall, sand[0], ceiling[0]);
                Place(atlas, corner, 18 + side * 2, 23, 140, 280);
                Place(atlas, sideWall, 22 + side, 23, 70, 280);
                inventory.AppendLine($"angle_interieur_nord_{side},{18 + side * 2},23,2,4,-");
                inventory.AppendLine($"paroi_laterale_{side},{22 + side},23,1,4,-");
            }
            atlas.Save(Path.Combine(folder, "grotte-sable-70.png"), ImageFormat.Png);
            File.WriteAllText(Path.Combine(work, "inventaire.csv"), inventory.ToString());
            Validate(atlas, families, materialGroups, new[] { backWalls, lowShelves, highShelves }, masks, work);
            Preview(atlas, families, masks, work);
        }
    }

    static void Validate(Bitmap atlas, Family[] families, List<Color[]>[] materials,
        List<Color[]>[] wallGroups, List<int> masks, string work)
    {
        int errors = 0, checks = 0;
        var random = new Random(70261102);
        foreach (var family in families)
        for (int attempt = 0; attempt < 80; attempt++)
        {
            var cells = new bool[20, 20];
            for (int y = 0; y < 20; y++)
            for (int x = 0; x < 20; x++) cells[x, y] = random.NextDouble() < .7;
            for (int y = 0; y < 19; y++)
            for (int x = 0; x < 19; x++)
            {
                if (!cells[x, y]) continue;
                var tile = family.Tiles[masks.IndexOf(TerrainOrientations.ConfigurationAt(cells, x, y))];
                var east = cells[x + 1, y] ? family.Tiles[masks.IndexOf(TerrainOrientations.ConfigurationAt(cells, x + 1, y))] : family.Exterior;
                var south = cells[x, y + 1] ? family.Tiles[masks.IndexOf(TerrainOrientations.ConfigurationAt(cells, x, y + 1))] : family.Exterior;
                errors += TerrainOrientations.EdgeDifferences(tile, east, true);
                errors += TerrainOrientations.EdgeDifferences(tile, south, false);
                checks += 2;
            }
        }
        foreach (var group in materials)
        foreach (var first in group)
        foreach (var second in group)
        {
            errors += TerrainOrientations.EdgeDifferences(first, second, true);
            errors += TerrainOrientations.EdgeDifferences(first, second, false);
        }
        int[] centers = { 0, 1, 3 };
        for (int family = 0; family < families.Length; family++)
        {
            errors += TerrainOrientations.EdgeDifferences(families[family].Tiles[0], materials[centers[family]][0], true);
            errors += TerrainOrientations.EdgeDifferences(families[family].Tiles[0], materials[centers[family]][0], false);
            for (int index = 0; index < 47; index++)
            for (int y = 0; y < 70; y++)
            for (int x = 0; x < 70; x++)
                if (atlas.GetPixel((families[family].Column + index % 8) * 70 + x,
                    (families[family].Row + index / 8) * 70 + y).ToArgb() != families[family].Tiles[index][y * 70 + x].ToArgb())
                    throw new InvalidDataException("Case exportee incorrecte.");
        }
        foreach (var group in wallGroups)
        for (int first = 0; first < 5; first++)
        for (int second = 1; second < 6; second++)
        for (int y = 0; y < group[first].Length / 280; y++)
            if (group[first][y * 280 + 279].ToArgb() != group[second][y * 280].ToArgb()) errors++;
        foreach (int column in new[] { 0, 2, 4, 6, 8, 10, 13, 15 })
        {
            bool low = column == 4 || column == 6 || column >= 13;
            var reference = wallGroups[low ? 1 : 2][1];
            int width = column == 10 || column == 15 ? 210 : 140;
            int height = low ? 210 : 280;
            for (int y = 0; y < height; y++)
            {
                if (column != 0 && column != 4 && atlas.GetPixel(column * 70, 23 * 70 + y).ToArgb() != reference[y * 280].ToArgb()) errors++;
                if (column != 2 && column != 6 && atlas.GetPixel(column * 70 + width - 1, 23 * 70 + y).ToArgb() != reference[y * 280 + 279].ToArgb()) errors++;
            }
        }
        if (families[2].Tiles.Sum(tile => tile.Count(pixel => pixel.A == 0)) < 20000)
            throw new InvalidDataException("Le sable superpose doit garder sa transparence.");
        for (int side = 0; side < 2; side++)
        {
            int cornerX = (18 + side * 2) * 70;
            int sideX = (22 + side) * 70;
            int openingX = side == 0 ? cornerX + 139 : cornerX;
            for (int y = 0; y < 280; y++)
                if (atlas.GetPixel(openingX, 23 * 70 + y).ToArgb() != wallGroups[0][1][y * 280].ToArgb()) errors++;
            for (int x = 0; x < 70; x++)
            {
                int bottomX = cornerX + x + (side == 0 ? 0 : 70);
                Color sideTop = atlas.GetPixel(sideX + x, 23 * 70);
                if (atlas.GetPixel(bottomX, 27 * 70 - 1).ToArgb() != sideTop.ToArgb()) errors++;
                if (atlas.GetPixel(sideX + x, 27 * 70 - 1).ToArgb() != sideTop.ToArgb()) errors++;
            }
        }
        if (atlas.Width != 1680 || atlas.Height != 1960) throw new InvalidDataException("Dimensions incorrectes.");
        string report = $"Dimensions=1680x1960\nCell=70x70\nFamilies=3x47\nMaterialVariants=32\nProps=8\nRoundedEnds=4\nStairs=4\nInteriorCorners=2\nSideWalls=2\nCheckedEdges={checks}\nMismatches={errors}\nTransparentOverlay=True\n";
        File.WriteAllText(Path.Combine(work, "validation.txt"), report);
        if (errors != 0) throw new InvalidDataException(report);
        Console.WriteLine(report);
    }

    static void Paint(Bitmap atlas, Bitmap preview, Family family, bool[,] cells, List<int> masks, int materialColumn, int materialRow)
    {
        for (int y = 0; y < cells.GetLength(1); y++)
        for (int x = 0; x < cells.GetLength(0); x++)
        {
            if (!cells[x, y]) continue;
            int index = masks.IndexOf(TerrainOrientations.ConfigurationAt(cells, x, y));
            int column = index == 0 ? materialColumn + (x * 3 + y * 5) % 8 : family.Column + index % 8;
            int row = index == 0 ? materialRow : family.Row + index / 8;
            CopyRegion(atlas, preview, column, row, 1, 1, x, y);
        }
    }

    static void Preview(Bitmap atlas, Family[] families, List<int> masks, string work)
    {
        using (var preview = new Bitmap(1680, 1260, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < 18; y++)
            for (int x = 0; x < 24; x++) CopyRegion(atlas, preview, 16 + (x + y * 3) % 8, 0, 1, 1, x, y);
            var room = new bool[24, 18];
            for (int y = 2; y <= 15; y++)
            for (int x = 2; x <= 21; x++) room[x, y] = true;
            for (int y = 10; y <= 13; y++)
            for (int x = 22; x < 24; x++) room[x, y] = true;
            for (int y = 16; y < 18; y++)
            for (int x = 10; x <= 13; x++) room[x, y] = true;
            Paint(atlas, preview, families[0], room, masks, 0, 0);
            for (int variant = 0; variant < 4; variant++) CopyRegion(atlas, preview, variant * 4, 8, 4, 4, 4 + variant * 4, 2);
            CopyRegion(atlas, preview, 18, 23, 2, 4, 2, 2);
            CopyRegion(atlas, preview, 20, 23, 2, 4, 20, 2);
            CopyRegion(atlas, preview, 22, 23, 1, 4, 2, 6);
            CopyRegion(atlas, preview, 22, 23, 1, 4, 2, 10);
            CopyRegion(atlas, preview, 23, 23, 1, 4, 21, 6);
            for (int x = 11; x <= 12; x++) CopyRegion(atlas, preview, x % 8, 0, 1, 1, x, 17);
            for (int y = 11; y <= 12; y++) CopyRegion(atlas, preview, y % 8, 0, 1, 1, 23, y);
            int[] propX = { 4, 17, 5, 14, 18, 8, 14, 10 };
            int[] propY = { 6, 6, 9, 6, 10, 6, 10, 10 };
            for (int index = 0; index < 8; index++) CopyRegion(atlas, preview, index * 3, 15, 3, 4, propX[index], propY[index]);
            preview.Save(Path.Combine(work, "assemblage.png"), ImageFormat.Png);
        }
    }
}
