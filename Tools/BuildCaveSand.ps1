$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$caveReferences = @(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll' -File | ForEach-Object { $_.FullName })
$caveReferences += [System.Drawing.Bitmap].Assembly.Location
$caveReferences += @(Get-ChildItem -LiteralPath (Split-Path ([System.Drawing.Bitmap].Assembly.Location) -Parent) -Filter 'System.Private.Windows*.dll' -File | ForEach-Object { $_.FullName })
Add-Type -ReferencedAssemblies $caveReferences -Path @((Join-Path $PSScriptRoot 'TerrainOrientations.cs'), (Join-Path $PSScriptRoot 'DesertBiomeAtlas.cs'), (Join-Path $PSScriptRoot 'CaveSandAtlas.cs'))
[CaveSandAtlas]::Build((Split-Path $PSScriptRoot -Parent))
