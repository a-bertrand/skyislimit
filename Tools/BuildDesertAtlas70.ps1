param(
    [ValidateSet('Guide', 'Build', 'Source')][string]$Mode = 'Source',
    [string]$Source = ''
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
if ($PSEdition -eq 'Core') {
    $atlasReferences = @(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll' -File | ForEach-Object { $_.FullName })
    $atlasReferences += [System.Drawing.Bitmap].Assembly.Location
    $atlasReferences += @(Get-ChildItem -LiteralPath (Split-Path -Path ([System.Drawing.Bitmap].Assembly.Location) -Parent) -Filter 'System.Private.Windows*.dll' -File | ForEach-Object { $_.FullName })
} else {
    $atlasReferences = @('System.Drawing', 'System.Core')
}
Add-Type -ReferencedAssemblies $atlasReferences -Path (Join-Path $PSScriptRoot 'DesertAtlas70Processor.cs')
$projectRoot = Split-Path $PSScriptRoot -Parent
$workFolder = Join-Path $projectRoot 'output\desert-atlas-70-v2'
New-Item -ItemType Directory -Path $workFolder -Force | Out-Null
if ($Mode -eq 'Guide') {
    $guidePath = Join-Path $workFolder 'layout-16x9.png'
    [DesertAtlas70Processor]::Guide($guidePath)
    Write-Output $guidePath
} elseif ($Mode -eq 'Source') {
    if ([string]::IsNullOrWhiteSpace($Source)) { $Source = Join-Path $workFolder 'source.png' }
    if (-not (Test-Path -LiteralPath $Source)) { throw 'Generated source image not found' }
    $atlasPath = Join-Path $workFolder 'source-70x70.png'
    [DesertAtlas70Processor]::BuildFaithful($Source, $atlasPath)
    Write-Output $atlasPath
} else {
    if (-not (Test-Path -LiteralPath $Source)) { throw 'Generated source image not found' }
    $assetFolder = Join-Path $projectRoot 'Assets\_Game\Art\DesertModular\Atlas70'
    New-Item -ItemType Directory -Path $assetFolder -Force | Out-Null
    $atlasPath = Join-Path $assetFolder 'desert-atlas-70-v2.png'
    [DesertAtlas70Processor]::BuildFaithful($Source, $atlasPath)
    Write-Output $atlasPath
}
