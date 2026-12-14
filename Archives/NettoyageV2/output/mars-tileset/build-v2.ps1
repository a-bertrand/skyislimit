$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot = 'C:\Users\norom\skyislimit'
$sourcePath = Join-Path $projectRoot 'output\mars-tileset\mars-source-v2.png'
$targetDir = Join-Path $projectRoot 'Assets\_Game\Art\Sprites\Tiles\Mars'
New-Item -ItemType Directory -Force -Path $targetDir | Out-Null
$source = [System.Drawing.Bitmap]::FromFile($sourcePath)
$atlas = [System.Drawing.Bitmap]::new(256, 208)
$clear = [System.Drawing.Color]::FromArgb(0,0,0,0)
$baseColor = [System.Drawing.Color]::FromArgb(255,196,83,43)

# Export exact integer cells. Crop the unwanted generated separator lines.
# Ground tiles use a shared, quiet two-pixel perimeter for compatible edges.
for ($i=0; $i -lt 16; $i++) {
    $cellX = $i % 8
    $cellY = [math]::Floor($i / 8)
    $samples = @()
    for ($v=0; $v -lt 16; $v++) {
        for ($u=0; $u -lt 16; $u++) {
            $sx = [int][math]::Floor($cellX*$source.Width/8 + 4 + ($u+0.5)*($source.Width/8-8)/16)
            $sy = [int][math]::Floor($cellY*$source.Height/8 + 4 + ($v+0.5)*($source.Height/8-8)/16)
            $samples += $source.GetPixel($sx,$sy)
        }
    }
    $medianR = ($samples.R | Sort-Object)[128]
    $medianG = ($samples.G | Sort-Object)[128]
    $medianB = ($samples.B | Sort-Object)[128]
    for ($y=0; $y -lt 16; $y++) {
        for ($x=0; $x -lt 16; $x++) {
            $sx = [int][math]::Floor($cellX*$source.Width/8 + 4 + ($x+0.5)*($source.Width/8-8)/16)
            $sy = [int][math]::Floor($cellY*$source.Height/8 + 4 + ($y+0.5)*($source.Height/8-8)/16)
            $pixel = $source.GetPixel($sx,$sy)
            $edge = [math]::Min([math]::Min($x,15-$x),[math]::Min($y,15-$y))
            $weight = [math]::Min(1.0,$edge)*0.65
            $r = [int][math]::Max(0,[math]::Min(255,[math]::Round($baseColor.R+($pixel.R-$medianR)*$weight)))
            $g = [int][math]::Max(0,[math]::Min(255,[math]::Round($baseColor.G+($pixel.G-$medianG)*$weight)))
            $b = [int][math]::Max(0,[math]::Min(255,[math]::Round($baseColor.B+($pixel.B-$medianB)*$weight)))
            $atlas.SetPixel($i*16+$x,$y,[System.Drawing.Color]::FromArgb(255,$r,$g,$b))
        }
    }
}

# Each generated prop is resampled into a 32px stamp with a clear 2px margin.
# Threshold alpha to avoid translucent speckling at native pixel-art resolution.
for ($i=0; $i -lt 48; $i++) {
    $cellX = $i % 8
    $cellY = 2 + [math]::Floor($i / 8)
    $destX = ($i % 8)*32
    $destY = 16 + [math]::Floor($i/8)*32
    for ($y=0; $y -lt 28; $y++) {
        for ($x=0; $x -lt 28; $x++) {
            $sx = [int][math]::Floor($cellX*$source.Width/8 + 4 + ($x+0.5)*($source.Width/8-8)/28)
            $sy = [int][math]::Floor($cellY*$source.Height/8 + 4 + ($y+0.5)*($source.Height/8-8)/28)
            $pixel = $source.GetPixel($sx,$sy)
            if ($pixel.A -ge 224) {
                $atlas.SetPixel($destX+2+$x,$destY+2+$y,[System.Drawing.Color]::FromArgb(255,$pixel.R,$pixel.G,$pixel.B))
            }
        }
    }
}
$atlasPath = Join-Path $targetDir 'mars-tileset-16-v2.png'
$atlas.Save($atlasPath,[System.Drawing.Imaging.ImageFormat]::Png)

# Deterministic visual preview: a 20x12 ground map and isolated rock stamps.
$preview = [System.Drawing.Bitmap]::new(320,192)
$graphics = [System.Drawing.Graphics]::FromImage($preview)
$graphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
$quietTiles = @(0,0,0,3,0,6,0,0,8,0,0,14,0,0,0,0,0,3,0)
for ($y=0; $y -lt 12; $y++) {
    for ($x=0; $x -lt 20; $x++) {
        $tile = $quietTiles[($x*7+$y*11+$x*$y)%$quietTiles.Length]
        $graphics.DrawImage($atlas,[System.Drawing.Rectangle]::new($x*16,$y*16,16,16),[System.Drawing.Rectangle]::new($tile*16,0,16,16),[System.Drawing.GraphicsUnit]::Pixel)
    }
}
$graphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceOver
$placements = @(@(0,16,16),@(1,48,16),@(2,88,24),@(7,256,16),@(8,16,64),@(12,256,64),@(14,144,64),@(19,48,128),@(22,96,144),@(30,240,128),@(37,192,128),@(45,160,16))
foreach ($p in $placements) {
    $i = $p[0]
    $graphics.DrawImage($atlas,[System.Drawing.Rectangle]::new($p[1],$p[2],32,32),[System.Drawing.Rectangle]::new(($i%8)*32,16+[math]::Floor($i/8)*32,32,32),[System.Drawing.GraphicsUnit]::Pixel)
}
$graphics.Dispose()
$zoom = [System.Drawing.Bitmap]::new(1280,768)
for ($y=0; $y -lt 768; $y++) {
    for ($x=0; $x -lt 1280; $x++) {
        $zoom.SetPixel($x,$y,$preview.GetPixel([math]::Floor($x/4),[math]::Floor($y/4)))
    }
}
$zoom.Save((Join-Path $projectRoot 'output\mars-tileset\mars-preview-v2.png'),[System.Drawing.Imaging.ImageFormat]::Png)

# Check exported dimensions, opaque ground, identical boundary colors, and
# transparent stamp perimeters. These validate actual pixel data, not filenames.
$check = [System.Drawing.Bitmap]::FromFile($atlasPath)
if ($check.Width -ne 256 -or $check.Height -ne 208) { throw 'Incorrect atlas dimensions' }
for ($i=0; $i -lt 16; $i++) {
    for ($p=0; $p -lt 16; $p++) {
        foreach ($xy in @(@(($i*16+$p),0),@(($i*16+$p),15),@(($i*16),$p),@(($i*16+15),$p))) {
            if ($check.GetPixel($xy[0],$xy[1]).ToArgb() -ne $baseColor.ToArgb()) { throw 'Ground seam mismatch' }
        }
    }
}
for ($i=0; $i -lt 48; $i++) {
    $dx=($i%8)*32
    $dy=16+[math]::Floor($i/8)*32
    for ($p=0; $p -lt 32; $p++) {
        foreach ($xy in @(@(($dx+$p),$dy),@(($dx+$p),($dy+31)),@($dx,($dy+$p)),@(($dx+31),($dy+$p)))) {
            if ($check.GetPixel($xy[0],$xy[1]).A -ne 0) { throw 'Prop spills out of cell' }
        }
    }
}
Write-Output 'PASS: 256x208 RGBA atlas, 16px grid, 16 opaque ground tiles with matching edges, 48 isolated 32px props.'
$check.Dispose()
$source.Dispose()
$atlas.Dispose()
$preview.Dispose()
$zoom.Dispose()

