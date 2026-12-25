# Publishes the version written in src\ModInfo.cs as a GitHub release. Installed copies update themselves to it.
# Commit and push first. Needs the GitHub CLI (gh), signed in.
param([string]$Notes = '', [switch]$DryRun)
$ErrorActionPreference = 'Stop'
$name = 'MoreStamina'
Set-Location $PSScriptRoot
$version = [regex]::Match((Get-Content src\ModInfo.cs -Raw), 'Version = "(\d+\.\d+\.\d+)"').Groups[1].Value
if (-not $version) { throw 'No version in src\ModInfo.cs' }
& "$PSScriptRoot\build.ps1"
$files = Get-ChildItem bin -File
$lines = @("version=$version") + ($files | ForEach-Object { "file=$($_.Name)|" + (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLower() })
# A zip with the mod's folder inside, for people installing it the first time.
$folder = "bin\zip\$name"
New-Item -ItemType Directory -Force $folder | Out-Null
$files | Copy-Item -Destination $folder
Copy-Item config.txt $folder
Compress-Archive $folder "bin\$name.zip" -Force
Remove-Item bin\zip -Recurse -Force
[IO.File]::WriteAllText("$PSScriptRoot\bin\update.txt", ($lines -join "`n") + "`n")
if ($DryRun) { Write-Output "Ready: v$version, nothing published"; return }
if (git status --porcelain) { throw 'Commit your changes first' }
git fetch -q origin
if ((git rev-parse HEAD) -ne (git rev-parse origin/main)) { throw 'Push your commits first' }
$assets = Get-ChildItem bin -File | ForEach-Object { $_.FullName }
gh release create "v$version" @assets --title "$name $version" --notes "$Notes" --target main
if ($LASTEXITCODE) { throw 'Release failed' }
