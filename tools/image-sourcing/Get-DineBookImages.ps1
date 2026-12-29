#requires -Version 5.1
<#
.SYNOPSIS
  Finds commercially usable restaurant, dish and sign-in photos on Pexels, checks each one,
  converts it to WebP and writes its credits. Run this on Windows, from your project.

.DESCRIPTION
  Names come from the seed data in DineBook.Infrastructure\Database\DiningSeeder.cs, so the
  file names match the paths the app already uses:
    wwwroot\img\restaurant\<slug>.webp        one per restaurant
    wwwroot\img\dishes\<photo-seed>.webp      one per dish (the app's ImageUrl uses the photo seed)
    wwwroot\img\auth\signin.webp, register.webp, admin-login.webp

  A photo is only downloaded when:
    - it comes from Pexels (the Pexels License allows commercial use),
    - it is at least 1200 px wide and not already used by another image,
    - for dishes, its description mentions a word from the dish name,
    - the downloaded bytes are a real JPEG or PNG at least 800 px wide,
    - its bytes are not identical to a photo already saved.
  Existing files are never replaced unless -Overwrite is given.

.PARAMETER ProjectRoot
  The folder that contains DineBook.slnx. Defaults to the project this script sits in.

.PARAMETER DryRun
  Search and check only. Nothing is downloaded or written.

.PARAMETER Overwrite
  Replace existing image files and docs\image-credits.md. Without it, existing files are kept.
#>
[CmdletBinding()]
param(
    [string]$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path,
    [switch]$DryRun,
    [switch]$Overwrite
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.Drawing

# ---------- Settings ----------
$MinSourceWidth = 1200      # Pexels photo width before any resize
$MinDownloadWidth = 800     # width of the downloaded file, checked after download
$MinBytes = 20KB
$WebpQuality = 82
$PexelsLicenseUrl = 'https://www.pexels.com/license/'

# Restaurant search text, by slug. Any slug not listed uses "<name> restaurant interior".
$RestaurantQueries = @{
    'spice-route' = 'Indian restaurant dining room interior'
    'chai-co'     = 'cafe interior coffee shop'
}
$SignInQuery   = 'elegant restaurant dining room'
$RegisterQuery = 'restaurant table setting'
$AdminQuery    = 'restaurant kitchen chef'
# Words that do not identify a dish
$StopWords = @('with', 'and', 'the', 'food', 'style', 'fresh', 'cream', 'sauce', 'pack', 'from')

# ---------- Key and tools ----------
$ApiKey = $env:PEXELS_API_KEY
if ([string]::IsNullOrWhiteSpace($ApiKey)) {
    throw 'PEXELS_API_KEY is not set. See tools\image-sourcing\README.md, step 2.'
}
if (-not (Test-Path (Join-Path $ProjectRoot 'DineBook.slnx'))) {
    throw "DineBook.slnx was not found in '$ProjectRoot'. Use -ProjectRoot to point at the project."
}

function Get-WebpEncoder {
    if ($env:CWEBP_PATH -and (Test-Path $env:CWEBP_PATH)) { return @{ Kind = 'cwebp'; Path = $env:CWEBP_PATH } }
    $cwebp = Get-Command cwebp -ErrorAction SilentlyContinue
    if ($cwebp) { return @{ Kind = 'cwebp'; Path = $cwebp.Source } }
    $magick = Get-Command magick -ErrorAction SilentlyContinue
    if ($magick) { return @{ Kind = 'magick'; Path = $magick.Source } }
    throw 'No WebP encoder found. Install libwebp (cwebp.exe) or ImageMagick (magick.exe), then set CWEBP_PATH or add it to PATH. See README.md, step 3.'
}

$Encoder = Get-WebpEncoder
Write-Host "WebP encoder: $($Encoder.Kind) ($($Encoder.Path))"

# ---------- Helpers ----------
function ConvertTo-Slug([string]$Name) {
    # Same rule as DineBook.Domain RestaurantSlug.FromName
    $slug = ([regex]::Replace($Name.Trim().ToLowerInvariant(), '[^a-z0-9]+', '-')).Trim('-')
    if ($slug.Length -gt 50) { $slug = $slug.Substring(0, 50).TrimEnd('-') }
    if ($slug.Length -eq 0) { $slug = 'restaurant' }
    $reserved = @('admin', 'api', 'bookings', 'checkout', 'css', 'error', 'img', 'index', 'js', 'lib',
                  'customer', 'login', 'logout', 'orders', 'payment', 'profile', 'registration',
                  'reservations', 'restaurants', 'staff')
    if ($reserved -contains $slug) { $slug += '-restaurant' }
    return $slug
}

function Get-Keywords([string]$Name) {
    @($Name.ToLowerInvariant() -split '[^a-z]+' | Where-Object { $_.Length -ge 4 -and $StopWords -notcontains $_ })
}

function Invoke-Pexels([string]$Query) {
    $uri = 'https://api.pexels.com/v1/search?query=' + [uri]::EscapeDataString($Query) +
           '&per_page=20&orientation=landscape'
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try {
            return Invoke-RestMethod -Uri $uri -Headers @{ Authorization = $ApiKey } -Method Get
        }
        catch {
            $status = $null
            if ($_.Exception.Response) { $status = [int]$_.Exception.Response.StatusCode }
            if ($status -eq 401 -or $status -eq 403) { throw 'Pexels rejected the API key (401/403). Check PEXELS_API_KEY.' }
            # Retry rate limits (429), server errors and network failures
            if ($status -eq 429 -or -not $status -or $status -ge 500) {
                Write-Warning "Pexels search '$Query' failed (attempt $attempt of 3). Waiting before retry."
                Start-Sleep -Seconds (5 * $attempt)
                continue
            }
            throw "Pexels search '$Query' failed: $($_.Exception.Message)"
        }
    }
    throw "Pexels search '$Query' failed after 3 attempts."
}

function Select-Photo($Response, [string[]]$Keywords, [bool]$NeedKeyword, $UsedIds) {
    foreach ($photo in @($Response.photos)) {
        if ($UsedIds.ContainsKey([string]$photo.id)) { continue }
        if ($photo.width -lt $MinSourceWidth) { continue }
        if ([string]$photo.url -notlike 'https://www.pexels.com/*') { continue }
        if ($NeedKeyword) {
            $alt = ([string]$photo.alt).ToLowerInvariant()
            if (@($Keywords | Where-Object { $alt.Contains($_) }).Count -eq 0) { continue }
        }
        return $photo
    }
    return $null
}

function Get-PhotoBytes([string]$Url) {
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try {
            $response = Invoke-WebRequest -Uri $Url -UseBasicParsing
            return [byte[]]$response.Content
        }
        catch {
            Write-Warning "Download failed (attempt $attempt of 3): $Url"
            Start-Sleep -Seconds (3 * $attempt)
        }
    }
    throw "Download failed after 3 attempts: $Url"
}

function Test-ImageBytes([byte[]]$Bytes, [string]$TempPath) {
    if ($Bytes.Length -lt $MinBytes) { return 'file too small' }
    $isJpeg = ($Bytes[0] -eq 0xFF -and $Bytes[1] -eq 0xD8 -and $Bytes[2] -eq 0xFF)
    $isPng = ($Bytes[0] -eq 0x89 -and $Bytes[1] -eq 0x50 -and $Bytes[2] -eq 0x4E -and $Bytes[3] -eq 0x47)
    if (-not ($isJpeg -or $isPng)) { return 'not a JPEG or PNG' }
    [IO.File]::WriteAllBytes($TempPath, $Bytes)
    $image = [System.Drawing.Image]::FromFile($TempPath)
    try {
        if ($image.Width -lt $MinDownloadWidth) { return "only $($image.Width) px wide" }
    }
    finally { $image.Dispose() }
    return $null
}

function Test-WebpFile([string]$Path) {
    if (-not (Test-Path $Path)) { return $false }
    $head = [IO.File]::ReadAllBytes($Path)[0..11]
    return ([Text.Encoding]::ASCII.GetString($head[0..3]) -eq 'RIFF' -and
            [Text.Encoding]::ASCII.GetString($head[8..11]) -eq 'WEBP')
}

function Convert-ToWebp([string]$Source, [string]$Destination) {
    if ($Encoder.Kind -eq 'cwebp') {
        & $Encoder.Path -quiet -q $WebpQuality -m 6 $Source -o $Destination
    }
    else {
        & $Encoder.Path $Source -quality $WebpQuality -define webp:method=6 $Destination
    }
    if ($LASTEXITCODE -ne 0 -or -not (Test-WebpFile $Destination)) {
        throw "WebP conversion failed for $Source"
    }
}

# ---------- Read the names from the seed data ----------
$seedPath = Join-Path $ProjectRoot 'DineBook.Infrastructure\Database\DiningSeeder.cs'
$seed = Get-Content -Raw -Encoding UTF8 $seedPath

$restaurantNames = @([regex]::Matches($seed, 'new Restaurant\("(?<n>[^"]+)"') |
    ForEach-Object { $_.Groups['n'].Value } | Select-Object -Unique)

$dishMatches = [regex]::Matches($seed,
    'new\("(?<name>[^"]+)",\s*"[^"]*",\s*(?:null|"[^"]*"),\s*[0-9.]+m,\s*"(?<seed>[a-z0-9-]+)"\)')
$dishes = @($dishMatches | ForEach-Object {
    [pscustomobject]@{ Name = $_.Groups['name'].Value; PhotoSeed = $_.Groups['seed'].Value }
} | Group-Object PhotoSeed | ForEach-Object { $_.Group[0] })

Write-Host "Found $($restaurantNames.Count) restaurant(s) and $($dishes.Count) distinct dish photo name(s) in the seed data."

# ---------- Build the target list ----------
$imgRoot = Join-Path $ProjectRoot 'DineBook.Web.Admin\wwwroot\img'
$targets = New-Object System.Collections.Generic.List[object]

foreach ($name in $restaurantNames) {
    $slug = ConvertTo-Slug $name
    $query = if ($RestaurantQueries.ContainsKey($slug)) { $RestaurantQueries[$slug] } else { "$name restaurant interior" }
    $targets.Add([pscustomobject]@{
        Kind = 'restaurant'; Label = "$name ($slug)"; Query = $query
        Keywords = @('restaurant', 'dining', 'cafe', 'interior', 'table'); NeedKeyword = $true
        RelPath = "img\restaurant\$slug.webp"
    })
}

$targets.Add([pscustomobject]@{ Kind = 'auth'; Label = 'Sign in'; Query = $SignInQuery
    Keywords = @('restaurant', 'dining', 'table', 'interior'); NeedKeyword = $true; RelPath = 'img\auth\signin.webp' })
$targets.Add([pscustomobject]@{ Kind = 'auth'; Label = 'Registration'; Query = $RegisterQuery
    Keywords = @('restaurant', 'table', 'dining', 'setting'); NeedKeyword = $true; RelPath = 'img\auth\register.webp' })
$targets.Add([pscustomobject]@{ Kind = 'auth'; Label = 'Admin sign in'; Query = $AdminQuery
    Keywords = @('restaurant', 'kitchen', 'chef', 'cook'); NeedKeyword = $true; RelPath = 'img\auth\admin-login.webp' })

foreach ($dish in $dishes) {
    $targets.Add([pscustomobject]@{
        Kind = 'dish'; Label = $dish.Name; Query = "$($dish.Name) food"
        Keywords = (Get-Keywords $dish.Name); NeedKeyword = $true
        RelPath = "img\dishes\$($dish.PhotoSeed).webp"
    })
}

# ---------- Run ----------
$usedIds = @{}
$usedHashes = @{}
$results = New-Object System.Collections.Generic.List[object]
$today = (Get-Date).ToUniversalTime().ToString('yyyy-MM-dd')

foreach ($t in $targets) {
    $dest = Join-Path $imgRoot $t.RelPath
    $rec = [ordered]@{
        Kind = $t.Kind; Target = $t.Label; File = "DineBook.Web.Admin\wwwroot\$($t.RelPath)"; Query = $t.Query
        Status = ''; PhotoId = ''; PhotoPage = ''; Photographer = ''; PhotographerUrl = ''
        License = 'Pexels License'; LicenseUrl = $PexelsLicenseUrl; DownloadDate = ''; Message = ''
    }

    if ((Test-Path $dest) -and -not $Overwrite) {
        $rec.Status = 'skipped-exists'
        $rec.Message = 'File already exists. Use -Overwrite to replace it.'
        $results.Add([pscustomobject]$rec); Write-Host "[skip] $($t.Label): file exists"; continue
    }

    try {
        $response = Invoke-Pexels $t.Query
        Start-Sleep -Milliseconds 400   # stay well inside the Pexels rate limit
        $photo = Select-Photo $response $t.Keywords $t.NeedKeyword $usedIds
    }
    catch {
        $rec.Status = 'error'; $rec.Message = $_.Exception.Message
        $results.Add([pscustomobject]$rec); Write-Warning "$($t.Label): $($_.Exception.Message)"; continue
    }

    if (-not $photo) {
        $rec.Status = 'no-match'
        $rec.Message = 'No suitable Pexels photo found. Nothing was downloaded for this image.'
        $results.Add([pscustomobject]$rec); Write-Warning "[no match] $($t.Label)"; continue
    }

    $rec.PhotoId = [string]$photo.id
    $rec.PhotoPage = [string]$photo.url
    $rec.Photographer = [string]$photo.photographer
    $rec.PhotographerUrl = [string]$photo.photographer_url

    if ($DryRun) {
        $rec.Status = 'dry-run'; $rec.Message = "Would download $($photo.src.large2x)"
        $usedIds[$rec.PhotoId] = $true
        $results.Add([pscustomobject]$rec); Write-Host "[dry-run] $($t.Label): photo $($rec.PhotoId) by $($rec.Photographer)"; continue
    }

    $tmpSource = Join-Path ([IO.Path]::GetTempPath()) ("dinebook-src-" + $rec.PhotoId + '.jpg')
    $tmpWebp = Join-Path ([IO.Path]::GetTempPath()) ("dinebook-out-" + $rec.PhotoId + '.webp')
    try {
        $bytes = Get-PhotoBytes ([string]$photo.src.large2x)
        $problem = Test-ImageBytes $bytes $tmpSource
        if ($problem) { throw "Downloaded file rejected: $problem" }

        $hash = [BitConverter]::ToString((New-Object Security.Cryptography.SHA256Managed).ComputeHash($bytes))
        if ($usedHashes.ContainsKey($hash)) {
            $rec.Status = 'duplicate'; $rec.Message = 'Identical to an image already saved in this run.'
            $results.Add([pscustomobject]$rec); Write-Warning "[duplicate] $($t.Label)"; continue
        }

        New-Item -ItemType Directory -Force -Path (Split-Path $dest) | Out-Null
        Convert-ToWebp $tmpSource $tmpWebp
        Move-Item -Force $tmpWebp $dest

        $usedIds[$rec.PhotoId] = $true
        $usedHashes[$hash] = $true
        $rec.Status = 'downloaded'
        $rec.DownloadDate = $today
        Write-Host "[ok] $($t.Label): photo $($rec.PhotoId) by $($rec.Photographer) -> $($t.RelPath)"
    }
    catch {
        $rec.Status = 'error'; $rec.Message = $_.Exception.Message
        Write-Warning "$($t.Label): $($_.Exception.Message)"
    }
    finally {
        Remove-Item -ErrorAction SilentlyContinue $tmpSource, $tmpWebp
    }
    $results.Add([pscustomobject]$rec)
}

# ---------- Reports ----------
$toolsDir = Join-Path $ProjectRoot 'tools\image-sourcing'
$reportPath = Join-Path $toolsDir 'report.json'
$results | ConvertTo-Json -Depth 4 | Out-File -Encoding UTF8 $reportPath

if (-not $DryRun) {
    $done = @($results | Where-Object { $_.Status -eq 'downloaded' })
    if ($done.Count -gt 0) {
        $creditsPath = Join-Path $ProjectRoot 'docs\image-credits.md'
        if ((Test-Path $creditsPath) -and -not $Overwrite) {
            $creditsPath = Join-Path $ProjectRoot 'docs\image-credits.pexels.md'
            Write-Warning "docs\image-credits.md exists, so the credits were written to $(Split-Path $creditsPath -Leaf). Use -Overwrite to replace it."
        }
        $lines = New-Object System.Collections.Generic.List[string]
        $lines.Add('# Image credits (Pexels)')
        $lines.Add('')
        $lines.Add("Generated by tools/image-sourcing/Get-DineBookImages.ps1 on $today (UTC).")
        $lines.Add('')
        $lines.Add('Every photo below came from Pexels. The Pexels License (https://www.pexels.com/license/) allows free commercial use. Attribution is not required, but the photographer is credited here.')
        $lines.Add('')
        $lines.Add('| Image | File | Photo page | Photographer | License | Download date (UTC) |')
        $lines.Add('|---|---|---|---|---|---|')
        foreach ($r in $done) {
            $lines.Add("| $($r.Target) | ``$($r.File)`` | $($r.PhotoPage) | [$($r.Photographer)]($($r.PhotographerUrl)) | [$($r.License)]($($r.LicenseUrl)) | $($r.DownloadDate) |")
        }
        $lines | Out-File -Encoding UTF8 $creditsPath
        Write-Host "Credits written to $creditsPath"
    }
}

# ---------- Summary ----------
Write-Host ''
Write-Host 'Summary:'
$results | Group-Object Status | ForEach-Object { Write-Host ("  {0,-15} {1}" -f $_.Name, $_.Count) }
$missing = @($results | Where-Object { $_.Status -in @('no-match', 'error', 'duplicate') })
if ($missing.Count -gt 0) {
    Write-Host ''
    Write-Host 'Not downloaded (review these; no unrelated photo was used):'
    $missing | ForEach-Object { Write-Host "  - $($_.Target): $($_.Status). $($_.Message)" }
}
Write-Host "Full report: $reportPath"
