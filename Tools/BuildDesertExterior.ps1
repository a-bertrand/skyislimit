$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$exteriorReferences = @(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll' -File | ForEach-Object { $_.FullName })
$exteriorReferences += [System.Drawing.Bitmap].Assembly.Location
$exteriorReferences += @(Get-ChildItem -LiteralPath (Split-Path ([System.Drawing.Bitmap].Assembly.Location) -Parent) -Filter 'System.Private.Windows*.dll' -File | ForEach-Object { $_.FullName })
Add-Type -ReferencedAssemblies $exteriorReferences -Path @((Join-Path $PSScriptRoot 'TerrainOrientations.cs'), (Join-Path $PSScriptRoot 'DesertBiomeAtlas.cs'), (Join-Path $PSScriptRoot 'DesertExteriorAtlas.cs'))
[DesertExteriorAtlas]::Build((Split-Path $PSScriptRoot -Parent))
