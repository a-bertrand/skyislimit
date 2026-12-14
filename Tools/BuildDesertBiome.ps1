$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$biomeReferences = @(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll' -File | ForEach-Object { $_.FullName })
$biomeReferences += [System.Drawing.Bitmap].Assembly.Location
$biomeReferences += @(Get-ChildItem -LiteralPath (Split-Path ([System.Drawing.Bitmap].Assembly.Location) -Parent) -Filter 'System.Private.Windows*.dll' -File | ForEach-Object { $_.FullName })
Add-Type -ReferencedAssemblies $biomeReferences -Path @((Join-Path $PSScriptRoot 'TerrainOrientations.cs'), (Join-Path $PSScriptRoot 'DesertBiomeAtlas.cs'))
[DesertBiomeAtlas]::Build((Split-Path $PSScriptRoot -Parent))
