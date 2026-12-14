$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$terrainReferences = @(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll' -File | ForEach-Object { $_.FullName })
$terrainReferences += [System.Drawing.Bitmap].Assembly.Location
$terrainReferences += @(Get-ChildItem -LiteralPath (Split-Path -Path ([System.Drawing.Bitmap].Assembly.Location) -Parent) -Filter 'System.Private.Windows*.dll' -File | ForEach-Object { $_.FullName })
Add-Type -ReferencedAssemblies $terrainReferences -Path (Join-Path $PSScriptRoot 'TerrainOrientations.cs')
[TerrainOrientations]::Build((Join-Path (Split-Path $PSScriptRoot -Parent) 'output/desert-terrain-70'))
