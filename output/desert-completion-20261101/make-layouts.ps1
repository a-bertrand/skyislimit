Add-Type -AssemblyName System.Drawing
$layoutFolder = Join-Path $PSScriptRoot 'layouts'
New-Item -ItemType Directory -Path $layoutFolder -Force | Out-Null
$sand = [System.Drawing.ColorTranslator]::FromHtml('#BD6B49')
$path = [System.Drawing.ColorTranslator]::FromHtml('#D3AB7B')
$shallow = [System.Drawing.ColorTranslator]::FromHtml('#648D8B')
$deep = [System.Drawing.ColorTranslator]::FromHtml('#354E59')
$rim = [System.Drawing.ColorTranslator]::FromHtml('#D58E5B')
$clear = [System.Drawing.Color]::Transparent

function Test-Primary([int]$column, [int]$row, [int]$x, [int]$y) {
    if ($column -eq 3 -and $row -lt 3) { return $false }
    if ($row -eq 3) {
        switch ($column) {
            0 { return -not ($x -lt 8 -and $y -lt 8) }
            1 { return -not ($x -ge 24 -and $y -lt 8) }
            2 { return -not ($x -lt 8 -and $y -ge 24) }
            3 { return -not ($x -ge 24 -and $y -ge 24) }
        }
    }
    $insideX = ($column -ne 0 -or $x -ge 8) -and ($column -ne 2 -or $x -lt 24)
    $insideY = ($row -ne 0 -or $y -ge 8) -and ($row -ne 2 -or $y -lt 24)
    return $insideX -and $insideY
}

foreach ($kind in @('ground-path', 'plateau-top', 'water')) {
    $columns = if ($kind -eq 'water') { 8 } else { 4 }
    $rows = if ($kind -eq 'ground-path') { 5 } else { 4 }
    $scale = 4
    $bitmap = New-Object System.Drawing.Bitmap ($columns * 32 * $scale), ($rows * 32 * $scale)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.Clear($clear)
    $brushes = @{}
    try {
        for ($py = 0; $py -lt $rows * 32; $py++) {
            for ($px = 0; $px -lt $columns * 32; $px++) {
                $column = [int][Math]::Floor($px / 32)
                $row = [int][Math]::Floor($py / 32)
                $x = $px % 32
                $y = $py % 32
                $color = $clear
                if ($kind -eq 'ground-path' -and $row -eq 0) {
                    $color = $sand
                } else {
                    $localColumn = $column % 4
                    $localRow = if ($kind -eq 'ground-path') { $row - 1 } else { $row }
                    if (-not ($localColumn -eq 3 -and $localRow -lt 3)) {
                        $primary = Test-Primary $localColumn $localRow $x $y
                        if ($kind -eq 'water') {
                            if ($column -lt 4) { $color = if ($primary) { $shallow } else { $sand } }
                            else { $color = if ($primary) { $deep } else { $shallow } }
                        } elseif ($kind -eq 'ground-path') {
                            $color = if ($primary) { $path } else { $sand }
                        } elseif ($primary) {
                            $color = $sand
                            foreach ($offset in @(@(-2, 0), @(2, 0), @(0, -2), @(0, 2))) {
                                if (-not (Test-Primary $localColumn $localRow ($x + $offset[0]) ($y + $offset[1]))) { $color = $rim }
                            }
                        }
                    }
                }
                if ($color.A -eq 0) { continue }
                $key = $color.ToArgb().ToString()
                if (-not $brushes.ContainsKey($key)) { $brushes[$key] = New-Object System.Drawing.SolidBrush $color }
                $graphics.FillRectangle($brushes[$key], $px * $scale, $py * $scale, $scale, $scale)
            }
        }
        $destination = Join-Path $layoutFolder ($kind + '-layout.png')
        $bitmap.Save($destination, [System.Drawing.Imaging.ImageFormat]::Png)
        Write-Output $destination
    } finally {
        foreach ($brush in $brushes.Values) { $brush.Dispose() }
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}
