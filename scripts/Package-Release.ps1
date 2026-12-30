param(
    [string]$Version = "",
    [switch]$SkipPublish,
    [switch]$SkipInstaller,
    [string]$IsccPath = ""
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$propsPath = Join-Path $repoRoot 'Directory.Build.props'

if (-not (Test-Path -LiteralPath $propsPath)) {
    throw "Directory.Build.props not found at: $propsPath"
}

[xml]$propsXml = Get-Content -LiteralPath $propsPath -Raw
$versionNode = $propsXml.SelectSingleNode('/Project/PropertyGroup/Version')
if ($null -eq $versionNode -or [string]::IsNullOrWhiteSpace($versionNode.InnerText)) {
    throw "A non-empty <Version> element was not found in Directory.Build.props."
}

$propsVersion = $versionNode.InnerText.Trim()
if (-not [string]::IsNullOrWhiteSpace($Version)) {
    $normalizedInput = $Version.Trim()
    if ($normalizedInput.StartsWith('v', [System.StringComparison]::OrdinalIgnoreCase)) {
        $normalizedInput = $normalizedInput.Substring(1)
    }

    if ($normalizedInput -cne $propsVersion) {
        throw "Requested version '$normalizedInput' does not match Directory.Build.props <Version> '$propsVersion'."
    }

    $resolvedVersion = $normalizedInput
}
else {
    $resolvedVersion = $propsVersion
}

$projectPath = Join-Path $repoRoot 'src\WindowWise.App\WindowWise.App.csproj'
$publishDir = Join-Path $repoRoot 'artifacts\publish\win-x64'
$releaseDir = Join-Path $repoRoot 'artifacts\release'
$issPath = Join-Path $repoRoot 'packaging\inno\WindowWise.iss'

if (-not $SkipPublish) {
    if (Test-Path -LiteralPath $publishDir) {
        Remove-Item -LiteralPath $publishDir -Recurse -Force
    }

    Write-Host "Publishing WindowWise v$resolvedVersion (win-x64, self-contained)..."
    & dotnet publish $projectPath -p:PublishProfile=win-x64
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE."
    }
}

$publishedExe = Join-Path $publishDir 'WindowWise.exe'
if (-not (Test-Path -LiteralPath $publishedExe)) {
    throw "Published executable not found at: $publishedExe"
}

if (Test-Path -LiteralPath $releaseDir) {
    Remove-Item -LiteralPath $releaseDir -Recurse -Force
}
New-Item -ItemType Directory -Path $releaseDir -Force | Out-Null

$zipName = "WindowWise-v$resolvedVersion-win-x64.zip"
$zipPath = Join-Path $releaseDir $zipName
Write-Host "Creating portable ZIP: $zipName..."
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $publishDir,
    $zipPath,
    [System.IO.Compression.CompressionLevel]::Optimal,
    $false
)

if (-not $SkipInstaller) {
    $resolvedIscc = $null
    if (-not [string]::IsNullOrWhiteSpace($IsccPath)) {
        if (-not (Test-Path -LiteralPath $IsccPath)) {
            throw "Specified Inno Setup compiler not found: $IsccPath"
        }
        $resolvedIscc = $IsccPath
    }
    else {
        $isccCommand = Get-Command iscc -ErrorAction SilentlyContinue
        if ($null -ne $isccCommand) {
            $resolvedIscc = $isccCommand.Source
        }
        else {
            $candidates = @(
                'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
                'C:\Program Files\Inno Setup 6\ISCC.exe'
            )
            foreach ($candidate in $candidates) {
                if (Test-Path -LiteralPath $candidate) {
                    $resolvedIscc = $candidate
                    break
                }
            }
        }
    }

    if ([string]::IsNullOrWhiteSpace($resolvedIscc)) {
        throw "Inno Setup 6 (ISCC.exe) was not found. Install Inno Setup 6 or re-run with -SkipInstaller."
    }

    Write-Host "Building Inno Setup installer using $resolvedIscc..."
    & $resolvedIscc "/DMyAppVersion=$resolvedVersion" "/DSourceDir=$publishDir" "/DOutputDir=$releaseDir" "/DRepoRoot=$repoRoot" $issPath
    if ($LASTEXITCODE -ne 0) {
        throw "Inno Setup compilation failed with exit code $LASTEXITCODE."
    }
}

$packageFiles = Get-ChildItem -LiteralPath $releaseDir -File |
    Where-Object { $_.Extension -in @('.zip', '.exe') } |
    Sort-Object Name

$checksumLines = @()
foreach ($file in $packageFiles) {
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    $checksumLines += "$hash  $($file.Name)"
}

$checksumPath = Join-Path $releaseDir 'SHA256SUMS.txt'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
[System.IO.File]::WriteAllLines($checksumPath, $checksumLines, $utf8NoBom)

Write-Host ""
Write-Host "Release artifacts created in $releaseDir`:"
Get-ChildItem -LiteralPath $releaseDir -File | Sort-Object Name | ForEach-Object {
    $sizeMb = [math]::Round($_.Length / 1MB, 2)
    Write-Host ("  - {0} ({1} MB)" -f $_.Name, $sizeMb)
}
