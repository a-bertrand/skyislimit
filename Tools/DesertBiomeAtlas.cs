using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;

public static class DesertBiomeAtlas
{
    const int Cell = 70;
    const int Columns = 32;
    const int Rows = 28;

    internal sealed class Family
    {
        public string Name;
        public int Column;
        public int Row;
        public Color[] Exterior;
        public List<Color[]> Tiles;
    }

    internal static Color Blend(Color first, Color second, double amount)
    {
        amount = Math.Max(0, Math.Min(1, amount));
        if (first.A != 255 || second.A != 255)
        {
            double alpha = first.A * (1 - amount) + second.A * amount;
            if (alpha < .5) return Color.FromArgb(0, 0, 0, 0);
            return Color.FromArgb((int)Math.Round(alpha),
                (int)Math.Round((first.R * first.A * (1 - amount) + second.R * second.A * amount) / alpha),
                (int)Math.Round((first.G * first.A * (1 - amount) + second.G * second.A * amount) / alpha),
                (int)Math.Round((first.B * first.A * (1 - amount) + second.B * second.A * amount) / alpha));
        }
        return Color.FromArgb(255,
            (int)Math.Round(first.R + (second.R - first.R) * amount),
            (int)Math.Round(first.G + (second.G - first.G) * amount),
            (int)Math.Round(first.B + (second.B - first.B) * amount));
    }

    internal static Color[] Sample(Bitmap source, RectangleF crop, int width, int height, bool opaque = true)
    {
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int sourceX = Math.Min(source.Width - 1, (int)(crop.X + (x + .5) * crop.Width / width));
            int sourceY = Math.Min(source.Height - 1, (int)(crop.Y + (y + .5) * crop.Height / height));
            Color color = source.GetPixel(Math.Max(0, sourceX), Math.Max(0, sourceY));
            if (opaque) color = Color.FromArgb(255, color.R, color.G, color.B);
            else if (color.A < 160) color = Color.FromArgb(0, 0, 0, 0);
            pixels[y * width + x] = color;
        }
        return pixels;
    }

    internal static RectangleF Relative(Bitmap source, float x, float y, float width, float height)
    {
        return new RectangleF(x * source.Width, y * source.Height, width * source.Width, height * source.Height);
    }

    internal static void Place(Bitmap canvas, Color[] pixels, int column, int row, int width = Cell, int height = Cell)
    {
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            canvas.SetPixel(column * Cell + x, row * Cell + y, pixels[y * width + x]);
    }

    internal static List<Color[]> MaterialVariants(Bitmap materials, int column, int row, int count)
    {
        var variants = new List<Color[]>();
        float panelWidth = materials.Width / 3f;
        float panelHeight = materials.Height / 2f;
        int sampleRows = (count + 3) / 4;
        for (int index = 0; index < count; index++)
        {
            float left = column * panelWidth + 16 + (index % 4) * (panelWidth - 160) / 3;
            float top = row * panelHeight + 16 + (index / 4) * (panelHeight - 160) / Math.Max(1, sampleRows - 1);
            var pixels = Sample(materials, new RectangleF(left, top, 128, 128), Cell, Cell);
            TerrainOrientations.NormalizeMaterial(pixels, index == 0 ? null : variants[0]);
            variants.Add(pixels);
        }
        return variants;
    }

    internal static Color[] TransitionMaster(Bitmap shores, int index, Color[] interior, Color[] exterior)
    {
        var master = Sample(shores, Relative(shores, index / 3f, 0, 1 / 3f, 1), 210, 210);
        for (int y = 0; y < 210; y++)
        for (int x = 0; x < 210; x++)
        {
            int distance = Math.Min(Math.Min(x, 209 - x), Math.Min(y, 209 - y));
            int textureIndex = (y % Cell) * Cell + x % Cell;
            if (distance < 10) master[y * 210 + x] = exterior[textureIndex];
            if (distance > 22) master[y * 210 + x] = Blend(master[y * 210 + x], interior[textureIndex], (distance - 22) / 10.0);
        }
        return master;
    }

    internal static Color[] RockyMaster(Bitmap source, bool mountain, Color[] interior, Color[] exterior)
    {
        float sourceX = mountain ? 1188 : 599;
        float sourceWidth = mountain ? 438 : 425;
        var crop = Relative(source, sourceX / 1774f, 36 / 887f, sourceWidth / 1774f, 381 / 887f);
        var rocks = Sample(source, crop, 182, 182);
        var master = new Color[210 * 210];
        int rockWidth = mountain ? 19 : 13;
        for (int y = 0; y < 210; y++)
        for (int x = 0; x < 210; x++)
        {
            int textureIndex = (y % Cell) * Cell + x % Cell;
            int distance = Math.Min(Math.Min(x - 14, 195 - x), Math.Min(y - 14, 195 - y));
            Color color = exterior[textureIndex];
            if (distance >= 0)
                color = Blend(rocks[(y - 14) * 182 + x - 14], interior[textureIndex], (distance - rockWidth) / 7.0);
            master[y * 210 + x] = color;
        }
        return master;
    }

    internal static Color[] TransparentPathMaster(Bitmap source, Color[] interior)
    {
        var master = Sample(source, new RectangleF(0, 0, source.Width, source.Height), 210, 210, false);
        for (int y = 0; y < 210; y++)
        for (int x = 0; x < 210; x++)
        {
            int distance = Math.Min(Math.Min(x, 209 - x), Math.Min(y, 209 - y));
            if (distance < 10) master[y * 210 + x] = Color.FromArgb(0, 0, 0, 0);
            if (distance > 22)
                master[y * 210 + x] = Blend(master[y * 210 + x], interior[(y % Cell) * Cell + x % Cell], (distance - 22) / 10.0);
        }
        return master;
    }

    static void ConnectWallEdge(Color[] pixels, int width, int height, Color[] reference, bool leftEdge)
    {
        for (int y = 0; y < height; y++)
        for (int inset = 0; inset < 12; inset++)
        {
            int x = leftEdge ? inset : width - 1 - inset;
            Color edge = reference[y * 280];
            pixels[y * width + x] = Blend(pixels[y * width + x], edge, (12 - inset) / 12.0);
        }
    }

    internal static Color[] RoundedEnd(Bitmap source, bool leftEnd, Color[] reference, Color[] topReference, int faceHeight)
    {
        int height = Cell + faceHeight;
        var pixels = new Color[140 * height];
        float[] boundaries = { .024f, .256f, .460f, .674f, .956f };
        for (int layer = 0; layer < height / Cell; layer++)
        {
            int sourceLayer = faceHeight == 140 && layer == 2 ? 3 : layer;
            var crop = Relative(source, leftEnd ? .025f : .523f, boundaries[sourceLayer],
                leftEnd ? .454f : .446f, boundaries[sourceLayer + 1] - boundaries[sourceLayer]);
            var band = Sample(source, crop, 140, 70, false);
            Array.Copy(band, 0, pixels, layer * Cell * 140, band.Length);
        }
        // The upper edge meets the existing plateau contour before the front rounds out.
        for (int y = 0; y < 50; y++)
        for (int x = 0; x < 140; x++)
        {
            bool outside = leftEnd ? x < 14 : x >= 126;
            Color top = outside ? Color.FromArgb(0, 0, 0, 0) : topReference[y * 280 + x + (leftEnd ? 0 : 140)];
            pixels[y * 140 + x] = Blend(pixels[y * 140 + x], top, (50 - y) / 18.0);
        }
        ConnectWallEdge(pixels, 140, height, reference, !leftEnd);
        return pixels;
    }

    internal static Color[] StairModule(Bitmap source, bool wide, Color[] reference, Color[] summit, int faceHeight)
    {
        int width = wide ? 210 : 140;
        int height = 70 + faceHeight;
        var result = new Color[width * height];
        float left = wide ? .367f : .071f;
        float cropWidth = wide ? .563f : .240f;
        var landing = Sample(source, Relative(source, left, .126f, cropWidth, .142f), width, 70);
        var steps = Sample(source, Relative(source, left, .268f, cropWidth, .684f), width, 210);
        Array.Copy(landing, result, landing.Length);
        Array.Copy(steps, (210 - faceHeight) * width, result, landing.Length, faceHeight * width);
        for (int y = 0; y < 60; y++)
        for (int x = 0; x < width; x++)
            result[y * width + x] = Blend(result[y * width + x], summit[y * 70 + x % 70], (60 - y) / 15.0);
        ConnectWallEdge(result, width, height, reference, true);
        ConnectWallEdge(result, width, height, reference, false);
        return result;
    }

    internal static Family CreateFamily(string name, int column, int row, Color[] master, Color[] exterior, bool softCorners = false)
    {
        return new Family { Name = name, Column = column, Row = row, Exterior = exterior,
            Tiles = TerrainOrientations.CreateCompatibleFamily(master, exterior, softCorners) };
    }

    internal static List<Color[]> WallVariants(Bitmap source, bool naturalWall = false, int count = 6)
    {
        var result = new List<Color[]>();
        float[] layerBoundaries = naturalWall
            ? new[] { 0f, 1 / 3f, 2 / 3f, 1f }
            : new[] { 0f, 240 / 724f, 460 / 724f, 1f };
        float cropWidth = source.Height * 4f / 3f;
        for (int variant = 0; variant < count; variant++)
        {
            var pixels = new Color[280 * 210];
            for (int layer = 0; layer < 3; layer++)
            {
                var crop = new RectangleF(variant * (source.Width - cropWidth) / Math.Max(1, count - 1),
                    layerBoundaries[layer] * source.Height, cropWidth,
                    (layerBoundaries[layer + 1] - layerBoundaries[layer]) * source.Height);
                var band = Sample(source, crop, 280, 70);
                Array.Copy(band, 0, pixels, layer * 70 * 280, band.Length);
            }
            result.Add(pixels);
        }
        for (int y = 0; y < 210; y++)
        {
            Color seam = Blend(result[0][y * 280], result[0][y * 280 + 279], .5);
            foreach (var pixels in result)
            for (int inset = 0; inset < 12; inset++)
            {
                double weight = (12 - inset) / 12.0;
                pixels[y * 280 + inset] = Blend(pixels[y * 280 + inset], seam, weight);
                pixels[y * 280 + 279 - inset] = Blend(pixels[y * 280 + 279 - inset], seam, weight);
            }
        }
        return result;
    }

    internal static Color[] CompleteWall(Family mountains, Color[] wall, Color[] sand, List<int> masks, bool leftEnd, bool rightEnd, int faceHeight)
    {
        var pixels = new Color[280 * (70 + faceHeight)];
        for (int y = 0; y < 70 + faceHeight; y++)
        for (int x = 0; x < 280; x++)
        {
            bool outside = (leftEnd && x < 14) || (rightEnd && x >= 266);
            Color color = sand[(y % Cell) * Cell + x % Cell];
            if (!outside && y < 70)
            {
                int mask = 199;
                if (leftEnd && x < 70) mask = 7;
                if (rightEnd && x >= 210) mask = 193;
                int capY = Math.Min(55, (int)(y * 56 / 70.0));
                color = mountains.Tiles[masks.IndexOf(mask)][capY * Cell + x % Cell];
            }
            else if (!outside)
            {
                int wallY = y - 70;
                if (faceHeight == 140 && wallY >= 70) wallY += 70;
                color = wall[wallY * 280 + x];
            }
            pixels[y * 280 + x] = color;
        }
        return pixels;
    }

    internal static Color[] Cutout(Bitmap source, RectangleF crop, int width, int height, double scale)
    {
        int sourceWidth = Math.Max(1, (int)crop.Width);
        int sourceHeight = Math.Max(1, (int)crop.Height);
        var sourcePixels = Sample(source, crop, sourceWidth, sourceHeight, false);
        int minX = sourceWidth, minY = sourceHeight, maxX = 0, maxY = 0;
        for (int y = 0; y < sourceHeight; y++)
        for (int x = 0; x < sourceWidth; x++)
        {
            if (sourcePixels[y * sourceWidth + x].A == 0) continue;
            minX = Math.Min(minX, x); minY = Math.Min(minY, y);
            maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
        }
        if (minX > maxX) throw new InvalidDataException("Objet vide dans la source.");
        int boundsWidth = maxX - minX + 1, boundsHeight = maxY - minY + 1;
        scale = Math.Min(scale, Math.Min((width - 8.0) / boundsWidth, (height - 8.0) / boundsHeight));
        int drawWidth = Math.Max(1, (int)(boundsWidth * scale));
        int drawHeight = Math.Max(1, (int)(boundsHeight * scale));
        int offsetX = (width - drawWidth) / 2, offsetY = height - drawHeight - 4;
        var result = new Color[width * height];
        for (int y = 0; y < drawHeight; y++)
        for (int x = 0; x < drawWidth; x++)
        {
            int sampleX = minX + Math.Min(boundsWidth - 1, (int)(x / scale));
            int sampleY = minY + Math.Min(boundsHeight - 1, (int)(y / scale));
            result[(offsetY + y) * width + offsetX + x] = sourcePixels[sampleY * sourceWidth + sampleX];
        }
        return result;
    }

    public static void Build(string project)
    {
        string folder = Path.Combine(project, "output/desert-complet-70");
        string work = Path.Combine(folder, "_work");
        string contrast = Path.Combine(work, "contrast");
        var masks = TerrainOrientations.OrderedConfigurations();
        var inventory = new StringBuilder("element,column,row,width_cells,height_cells,mask\n");
        using (var materials = new Bitmap(Path.Combine(work, "materials.png")))
        using (var summitMaterials = new Bitmap(Path.Combine(contrast, "materials.png")))
        using (var shores = new Bitmap(Path.Combine(work, "shores.png")))
        using (var pathOverlay = new Bitmap(Path.Combine(work, "path-transparent.png")))
        using (var roundedEnds = new Bitmap(Path.Combine(contrast, "cliff-ends.png")))
        using (var stairs = new Bitmap(Path.Combine(contrast, "stairs.png")))
        using (var rocks = new Bitmap(Path.Combine(contrast, "terrain-contours.png")))
        using (var cliffs = new Bitmap(Path.Combine(contrast, "cliffs-final.png")))
        using (var trees = new Bitmap(Path.Combine(contrast, "trees.png")))
        using (var props = new Bitmap(Path.Combine(contrast, "props.png")))
        using (var atlas = new Bitmap(Columns * Cell, Rows * Cell, PixelFormat.Format32bppArgb))
        {
            var sand = MaterialVariants(materials, 0, 0, 8);
            var path = MaterialVariants(materials, 1, 0, 8);
            var summit = MaterialVariants(summitMaterials, 2, 0, 8);
            var shallow = MaterialVariants(materials, 0, 1, 4);
            var deep = MaterialVariants(materials, 1, 1, 4);
            var bases = sand.Concat(path).Concat(summit).Concat(shallow).Concat(deep).ToList();
            for (int index = 0; index < bases.Count; index++)
            {
                Place(atlas, bases[index], index, 0);
                inventory.AppendLine($"matiere_{index},{index},0,1,1,-");
            }
            var families = new[] {
                CreateFamily("chemin", 0, 1, TransparentPathMaster(pathOverlay, path[0]), new Color[Cell * Cell], true),
                CreateFamily("plateforme", 8, 1, RockyMaster(rocks, false, summit[0], sand[0]), sand[0]),
                CreateFamily("montagne", 16, 1, RockyMaster(rocks, true, summit[0], sand[0]), sand[0]),
                CreateFamily("eau_peu_profonde", 24, 1, TransitionMaster(shores, 1, shallow[0], sand[0]), sand[0], true),
                CreateFamily("eau_profonde", 0, 7, TransitionMaster(shores, 2, deep[0], shallow[0]), shallow[0], true)
            };
            foreach (var family in families)
            for (int index = 0; index < 47; index++)
            {
                int column = family.Column + index % 8, row = family.Row + index / 8;
                Place(atlas, family.Tiles[index], column, row);
                inventory.AppendLine($"{family.Name}_{index},{column},{row},1,1,{masks[index]}");
            }
            var wallVariants = WallVariants(cliffs);
            var completeWalls = new List<Color[]>();
            for (int index = 0; index < 6; index++)
            {
                var complete = CompleteWall(families[2], wallVariants[index], sand[0], masks, index == 0, index == 5, 210);
                completeWalls.Add(complete);
                Place(atlas, complete, 8 + index * 4, 7, 280, 280);
                Place(atlas, wallVariants[index], 8 + index * 4, 11, 280, 210);
                Place(atlas, CompleteWall(families[2], wallVariants[index], sand[0], masks, index == 0, index == 5, 140), index * 4, 20, 280, 210);
                inventory.AppendLine($"falaise_haute_{index},{8 + index * 4},7,4,4,-");
                inventory.AppendLine($"paroi_seule_{index},{8 + index * 4},11,4,3,-");
                inventory.AppendLine($"falaise_basse_{index},{index * 4},20,4,3,-");
            }
            var lowWall = CompleteWall(families[2], wallVariants[1], sand[0], masks, false, false, 140);
            for (int side = 0; side < 2; side++)
            {
                int endIndex = side == 0 ? 0 : 5;
                var lowTop = CompleteWall(families[2], wallVariants[endIndex], sand[0], masks, side == 0, side == 1, 140);
                var highEnd = RoundedEnd(roundedEnds, side == 0, completeWalls[1], completeWalls[endIndex], 210);
                var lowEnd = RoundedEnd(roundedEnds, side == 0, lowWall, lowTop, 140);
                Place(atlas, highEnd, side * 2, 24, 140, 280);
                Place(atlas, lowEnd, 4 + side * 2, 24, 140, 210);
                inventory.AppendLine($"arrondi_haut_{side},{side * 2},24,2,4,-");
                inventory.AppendLine($"arrondi_bas_{side},{4 + side * 2},24,2,3,-");
            }
            Place(atlas, StairModule(stairs, false, completeWalls[1], summit[0], 210), 8, 24, 140, 280);
            Place(atlas, StairModule(stairs, true, completeWalls[1], summit[0], 210), 10, 24, 210, 280);
            Place(atlas, StairModule(stairs, false, lowWall, summit[0], 140), 13, 24, 140, 210);
            Place(atlas, StairModule(stairs, true, lowWall, summit[0], 140), 15, 24, 210, 210);
            inventory.AppendLine("escalier_haut_etroit,8,24,2,4,-");
            inventory.AppendLine("escalier_haut_large,10,24,3,4,-");
            inventory.AppendLine("escalier_bas_etroit,13,24,2,3,-");
            inventory.AppendLine("escalier_bas_large,15,24,3,3,-");
            RectangleF[] treeCrops = {
                new RectangleF(5,165,470,440), new RectangleF(480,190,330,415),
                new RectangleF(835,215,375,390), new RectangleF(1220,275,210,330),
                new RectangleF(1440,125,543,480)
            };
            for (int index = 0; index < 5; index++)
            {
                var crop = treeCrops[index];
                crop = Relative(trees, crop.X / 1983, crop.Y / 793, crop.Width / 1983, crop.Height / 793);
                Place(atlas, Cutout(trees, crop, 280, 350, .50), index * 4, 14, 280, 350);
                inventory.AppendLine($"arbre_{index + 1},{index * 4},14,4,5,-");
            }
            for (int index = 0; index < 12; index++)
            {
                int sourceRow = index / 4, sourceColumn = index % 4;
                float top = sourceRow == 0 ? 0 : sourceRow == 1 ? .37f : .69f;
                float height = sourceRow == 0 ? .36f : .30f;
                var crop = Relative(props, sourceColumn / 4f, top, 1 / 4f, height);
                int cells = index < 4 ? 3 : 2;
                int column = index < 4 ? 20 + index * 3 : 20 + (index % 4) * 3;
                int row = index < 4 ? 14 : index < 8 ? 17 : 18;
                if (index >= 8) { column = 24 + (index % 4) * 2; row = 20; }
                Place(atlas, Cutout(props, crop, cells * Cell, cells * Cell, index < 8 ? .5 : .35), column, row, cells * Cell, cells * Cell);
                inventory.AppendLine($"decor_{index + 1},{column},{row},{cells},{cells},-");
            }
            string destination = Path.Combine(folder, "desert-complet-70.png");
            atlas.Save(destination, ImageFormat.Png);
            File.WriteAllText(Path.Combine(work, "inventaire.csv"), inventory.ToString());
            Validate(folder, families, bases, completeWalls, masks);
            Preview(folder, families, masks);
            Console.WriteLine(destination);
        }
    }

    static void Validate(string folder, Family[] families, List<Color[]> materials, List<Color[]> walls, List<int> masks)
    {
        int checkedEdges = 0, mismatches = 0;
        var random = new Random(702026);
        foreach (var family in families)
        for (int iteration = 0; iteration < 80; iteration++)
        {
            var occupied = new bool[20, 20];
            for (int y = 0; y < 20; y++)
            for (int x = 0; x < 20; x++) occupied[x, y] = random.NextDouble() < .7;
            for (int y = 0; y < 19; y++)
            for (int x = 0; x < 19; x++)
            {
                if (!occupied[x, y]) continue;
                var tile = family.Tiles[masks.IndexOf(TerrainOrientations.ConfigurationAt(occupied, x, y))];
                var east = occupied[x + 1, y] ? family.Tiles[masks.IndexOf(TerrainOrientations.ConfigurationAt(occupied, x + 1, y))] : family.Exterior;
                var south = occupied[x, y + 1] ? family.Tiles[masks.IndexOf(TerrainOrientations.ConfigurationAt(occupied, x, y + 1))] : family.Exterior;
                mismatches += TerrainOrientations.EdgeDifferences(tile, east, true);
                mismatches += TerrainOrientations.EdgeDifferences(tile, south, false);
                checkedEdges += 2;
            }
        }
        int wallErrors = 0;
        int materialErrors = 0;
        int[] starts = { 0, 8, 16, 24, 28 };
        int[] counts = { 8, 8, 8, 4, 4 };
        for (int group = 0; group < starts.Length; group++)
        for (int first = starts[group]; first < starts[group] + counts[group]; first++)
        for (int second = starts[group]; second < starts[group] + counts[group]; second++)
        {
            materialErrors += TerrainOrientations.EdgeDifferences(materials[first], materials[second], true);
            materialErrors += TerrainOrientations.EdgeDifferences(materials[first], materials[second], false);
        }
        int[] interiors = { 8, 16, 16, 24, 28 };
        for (int family = 0; family < families.Length; family++)
        {
            materialErrors += TerrainOrientations.EdgeDifferences(families[family].Tiles[0], materials[interiors[family]], true);
            materialErrors += TerrainOrientations.EdgeDifferences(families[family].Tiles[0], materials[interiors[family]], false);
        }
        for (int first = 0; first < 5; first++)
        for (int second = 1; second < 6; second++)
        for (int y = 0; y < 280; y++)
            if (walls[first][y * 280 + 279] != walls[second][y * 280]) wallErrors++;
        bool sharedSummit = families[1].Tiles[0].SequenceEqual(families[2].Tiles[0]);
        using (var actual = new Bitmap(Path.Combine(folder, "desert-complet-70.png")))
        {
            if (actual.Width != Columns * Cell || actual.Height != Rows * Cell) throw new Exception("Dimensions incorrectes.");
            foreach (var family in families)
            for (int index = 0; index < 47; index++)
            for (int y = 0; y < 70; y++)
            for (int x = 0; x < 70; x++)
            {
                Color pixel = actual.GetPixel((family.Column + index % 8) * Cell + x, (family.Row + index / 8) * Cell + y);
                if (pixel.ToArgb() != family.Tiles[index][y * Cell + x].ToArgb()) throw new Exception("Case exportee incorrecte.");
                if (family.Name != "chemin" && pixel.A != 255) throw new Exception("Case de terrain non opaque.");
            }
            int transparentPathPixels = families[0].Tiles.Sum(tile => tile.Count(pixel => pixel.A == 0));
            if (transparentPathPixels < 20000) throw new Exception("Les contours de chemin doivent etre transparents.");
            // Check the actual exported connector edges of rounded ends and stairs.
            foreach (int column in new[] { 0, 2, 8, 10 })
            for (int y = 0; y < 280; y++)
            {
                int width = column == 10 ? 210 : 140;
                if (column != 0 && actual.GetPixel(column * 70, 24 * 70 + y).ToArgb() != walls[1][y * 280].ToArgb()) wallErrors++;
                if (column != 2 && actual.GetPixel(column * 70 + width - 1, 24 * 70 + y).ToArgb() != walls[1][y * 280].ToArgb()) wallErrors++;
            }
        }
        string report = $"Dimensions={Columns * Cell}x{Rows * Cell}\nCell=70x70\nFamilies=5x47\nTrees=5\nProps=12\nTransparentPath=True\nRoundedEnds=4\nStairs=4\nCheckedEdges={checkedEdges}\nEdgeMismatches={mismatches}\nMaterialMismatches={materialErrors}\nWallMismatches={wallErrors}\nSameSummitMaterial={sharedSummit}\n";
        File.WriteAllText(Path.Combine(folder, "_work/validation.txt"), report);
        if (mismatches != 0 || materialErrors != 0 || wallErrors != 0 || !sharedSummit) throw new Exception("Raccords non conformes. " + report);
        Console.WriteLine(report);
    }

    internal static void CopyRegion(Bitmap source, Bitmap target, int sourceColumn, int sourceRow, int columns, int rows, int targetColumn, int targetRow)
    {
        for (int y = 0; y < rows * Cell; y++)
        for (int x = 0; x < columns * Cell; x++)
        {
            Color pixel = source.GetPixel(sourceColumn * Cell + x, sourceRow * Cell + y);
            if (pixel.A == 0) continue;
            int targetX = targetColumn * Cell + x, targetY = targetRow * Cell + y;
            if (targetX < 0 || targetY < 0 || targetX >= target.Width || targetY >= target.Height) continue;
            if (pixel.A < 255) pixel = Blend(target.GetPixel(targetX, targetY), Color.FromArgb(255, pixel.R, pixel.G, pixel.B), pixel.A / 255.0);
            target.SetPixel(targetX, targetY, pixel);
        }
    }

    static void PaintFamily(Bitmap atlas, Bitmap preview, Family family, bool[,] occupied, List<int> masks)
    {
        for (int y = 0; y < occupied.GetLength(1); y++)
        for (int x = 0; x < occupied.GetLength(0); x++)
        {
            if (!occupied[x, y]) continue;
            int index = masks.IndexOf(TerrainOrientations.ConfigurationAt(occupied, x, y));
            if (index == 0)
            {
                int start = family.Name == "chemin" ? 8 : family.Name == "eau_peu_profonde" ? 24 : family.Name == "eau_profonde" ? 28 : 16;
                int variants = start >= 24 ? 4 : 8;
                CopyRegion(atlas, preview, start + (x * 3 + y * 5) % variants, 0, 1, 1, x, y);
            }
            else CopyRegion(atlas, preview, family.Column + index % 8, family.Row + index / 8, 1, 1, x, y);
        }
    }

    static void Preview(string folder, Family[] families, List<int> masks)
    {
        using (var atlas = new Bitmap(Path.Combine(folder, "desert-complet-70.png")))
        using (var preview = new Bitmap(Columns * Cell, Rows * Cell, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < Rows; y++)
            for (int x = 0; x < Columns; x++) CopyRegion(atlas, preview, (x + y * 3) % 8, 0, 1, 1, x, y);
            var path = new bool[Columns, Rows];
            for (int x = 1; x <= 30; x++) path[x, 12] = true;
            for (int y = 8; y <= 21; y++) path[15, y] = true;
            PaintFamily(atlas, preview, families[0], path, masks);
            var platform = new bool[Columns, Rows];
            for (int y = 2; y <= 8; y++)
            for (int x = 2; x <= 11; x++) platform[x, y] = !(x >= 5 && x <= 7 && y >= 4 && y <= 5);
            PaintFamily(atlas, preview, families[1], platform, masks);
            var mountain = new bool[Columns, Rows];
            for (int y = 2; y <= 8; y++)
            for (int x = 18; x <= 29; x++) mountain[x, y] = !(x > 25 && y < 5);
            PaintFamily(atlas, preview, families[2], mountain, masks);
            CopyRegion(atlas, preview, 12, 7, 4, 4, 18, 8);
            CopyRegion(atlas, preview, 16, 7, 4, 4, 22, 8);
            CopyRegion(atlas, preview, 24, 7, 4, 4, 26, 8);
            for (int y = 8; y < 12; y++)
            foreach (int x in new[] { 18, 19, 28, 29 }) CopyRegion(atlas, preview, 0, 0, 1, 1, x, y);
            CopyRegion(atlas, preview, 0, 24, 2, 4, 18, 8);
            CopyRegion(atlas, preview, 2, 24, 2, 4, 28, 8);
            CopyRegion(atlas, preview, 10, 24, 3, 4, 23, 8);
            var water = new bool[Columns, Rows];
            var depths = new bool[Columns, Rows];
            for (int y = 15; y <= 21; y++)
            for (int x = 2; x <= 11; x++) water[x, y] = !(x < 4 && y < 17);
            for (int y = 17; y <= 19; y++)
            for (int x = 5; x <= 9; x++) depths[x, y] = true;
            PaintFamily(atlas, preview, families[3], water, masks);
            PaintFamily(atlas, preview, families[4], depths, masks);
            for (int index = 0; index < 5; index++) CopyRegion(atlas, preview, index * 4, 14, 4, 5, 12 + index * 4, 16);
            CopyRegion(atlas, preview, 20, 14, 3, 3, 1, 9);
            CopyRegion(atlas, preview, 26, 14, 3, 3, 27, 13);
            CopyRegion(atlas, preview, 4, 24, 2, 3, 2, 24);
            CopyRegion(atlas, preview, 4, 20, 4, 3, 4, 24);
            CopyRegion(atlas, preview, 15, 24, 3, 3, 8, 24);
            CopyRegion(atlas, preview, 6, 24, 2, 3, 11, 24);
            preview.Save(Path.Combine(folder, "_work/assemblage.png"), ImageFormat.Png);
        }
    }
}
