<#
.SYNOPSIS
    Script chay kiem thu tu dong va Fuzzing cho luong Playlist & Live TV (Nhom D/E).
.EXAMPLE
    .\run-tests.ps1
    .\run-tests.ps1 -FuzzerOnly
    .\run-tests.ps1 -Docker
#>
param(
    [switch]$FuzzerOnly,
    [switch]$Docker
)

$ErrorActionPreference = "Stop"
$ProjectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoRoot = Resolve-Path (Join-Path $ProjectDir "..\..")
$LogDir = Join-Path $ProjectDir "logs"
$LogFile = Join-Path $LogDir "latest-run.log"

if (-not (Test-Path $LogDir)) {
    New-Item -ItemType Directory -Path $LogDir -Force | Out-Null
}

$FilterArg = @()
if ($FuzzerOnly) {
    $FilterArg = @("--filter", "FullyQualifiedName~Execute_Mutation_Fuzzing_On_Playlist_And_LiveTv_Parsers")
}

Write-Host "================================================================================" -ForegroundColor Cyan
Write-Host " CHAY KIEM THU PLAYLIST & LIVE TV (JELLYFIN v12.2 - FUZZ TESTING K09)" -ForegroundColor Cyan
Write-Host " Log output se duoc luu tai: $LogFile" -ForegroundColor Gray
Write-Host "================================================================================" -ForegroundColor Cyan

if ($Docker) {
    $RelProject = "tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/Jellyfin.Tests.TestingPlaylistAndLiveTv.csproj"
    $DockerCmd = "dotnet test $RelProject --logger `"console;verbosity=detailed`""
    if ($FuzzerOnly) {
        $DockerCmd += " --filter `"FullyQualifiedName~Execute_Mutation_Fuzzing_On_Playlist_And_LiveTv_Parsers`""
    }
    docker run --rm -v "${RepoRoot}:/src" -w /src mcr.microsoft.com/dotnet/sdk:10.0 sh -c $DockerCmd 2>&1 | Tee-Object -FilePath $LogFile
    exit $LASTEXITCODE
}

& dotnet test $ProjectDir @FilterArg --logger "console;verbosity=detailed" 2>&1 | Tee-Object -FilePath $LogFile
$ExitCode = $LASTEXITCODE

if ($ExitCode -eq 0) {
    Write-Host "`n[OK] Hoan tat! Tat ca test deu PASS. Xem log chi tiet tai: $LogFile" -ForegroundColor Green
} else {
    Write-Host "`n[FAIL] Co loi xay ra (ExitCode=$ExitCode). Kiem tra log tai: $LogFile" -ForegroundColor Red
}

exit $ExitCode
