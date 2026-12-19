# Downloads the free Asset Store models into this project. Run it once after cloning, with Unity closed:
#   powershell -ExecutionPolicy Bypass -File SetupAssets.ps1
# Needs the Unity CLI ("unity") and a free Unity account. Safe to run again if a download fails.
Set-Location $PSScriptRoot

unity auth status
if ($LASTEXITCODE -ne 0) { unity auth login } # opens the browser
unity plugin install assetlibrary --accept-eula

# One line per asset: its id, then the render pipeline version to download.
$assets = @(
    @('29fbcc50-a54e-4529-af4e-0b9ebe402d6b', 'urp'),
    @('01a1a397-9ab9-7192-a91a-96d78b4af0a5', 'urp'),
    @('01a1c324-c0ce-7ad0-8970-3d8519914e15', 'urp'),
    @('1b6f0b1d-dfc6-45ac-9749-d918eb7b3ff4', 'urp'),
    @('01a1a38d-ec01-7517-a384-ede8590b1cd6', 'builtin'),
    @('01a1a38d-ec01-74d4-ae3d-a75b80c308fe', 'builtin'),
    @('01a12261-3e9e-7614-af76-f5abce898506', 'builtin'),
    @('01a1a40c-de2e-7a71-8bfe-c9adeb21c1e4', 'urp'),
    @('01a1a40c-de2e-7a78-a22b-cb8b10b54b67', 'urp'),
    @('01a1a40c-de2e-7a75-a670-625fe4b3a086', 'urp'),
    @('01a1a486-3b8a-7a1f-a45a-49dbf23e6163', 'builtin'),
    @('01a1a486-3b8a-7a20-ae59-6f7b152ef7f2', 'builtin'),
    @('01a1a486-3b8a-7a22-83ad-3a380b417f53', 'builtin'),
    @('01a1a486-3b8a-7a1d-9185-7a543452fcba', 'builtin'),
    @('01a12257-2ad8-7694-84cb-d02c9d7ac3af', 'urp'),
    @('01a1a436-f035-7693-b165-9ef0a50a1e09', 'builtin'),
    @('01a1a394-7ae9-758e-849a-ea0f915e42f2', 'builtin'),
    @('01a1a481-edc9-7805-8545-b387b52c1cc5', 'builtin'),
    @('01a1228b-c5af-703d-b5de-efba2d5ea0f4', 'builtin'),
    @('01a12261-3e9e-7637-9101-62074e512a0b', 'builtin'),
    @('01a0ee38-097c-776f-8167-c9cf918b6f67', 'builtin')
)

$failed = 0
$number = 0
foreach ($asset in $assets) {
    $number++
    Write-Host "[$number/$($assets.Count)] importing $($asset[0])"
    # Try up to 3 times: big downloads sometimes get cut off. Files that are already here are skipped.
    for ($try = 1; $try -le 3; $try++) {
        unity assetlibrary import $asset[0] --project . --render-pipeline $asset[1]
        if ($LASTEXITCODE -eq 0) { break }
    }
    if ($LASTEXITCODE -ne 0) { $failed++; Write-Host "  FAILED" -ForegroundColor Red }
}

if ($failed -gt 0) { Write-Host "$failed downloads failed. Run this script again." -ForegroundColor Red }
else { Write-Host "Done. Open the project in Unity, then click Zombie Arena > Fix Imported Materials." -ForegroundColor Green }
