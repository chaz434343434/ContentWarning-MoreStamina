# Builds the mod into bin\. Needs the game installed, nothing else. -Install also copies it into the game.
param([string]$Game, [switch]$Install)
$ErrorActionPreference = 'Stop'
$name = 'MoreStamina'
if (-not $Game) {
    $roots = @("${env:ProgramFiles(x86)}\Steam") + (Get-PSDrive -PSProvider FileSystem | ForEach-Object { "$($_.Root)SteamLibrary" })
    $Game = $roots | ForEach-Object { "$_\steamapps\common\Content Warning" } | Where-Object { Test-Path "$_\Content Warning.exe" } | Select-Object -First 1
    if (-not $Game) { throw 'Content Warning not found. Use: build.ps1 -Game "<game folder>"' }
}
$managed = "$Game\Content Warning_Data\Managed"
$refs = 'mscorlib','netstandard','System','System.Core','UnityEngine','UnityEngine.CoreModule','UnityEngine.PhysicsModule','UnityEngine.InputLegacyModule',
    'UnityEngine.ImageConversionModule','UnityEngine.IMGUIModule','UnityEngine.TextRenderingModule','UnityEngine.UI','UnityEngine.UIModule','UnityEngine.UnityWebRequestModule',
    'Unity.TextMeshPro','Unity.InputSystem','Unity.Mathematics','Unity.Collections','Assembly-CSharp','0Harmony','PhotonUnityNetworking','PhotonRealtime','Photon3Unity3D',
    'Zorro.Core.Runtime','Zorro.Settings.Runtime','Zorro.PhotonUtility','Sirenix.Serialization','Sirenix.OdinInspector.Attributes' | ForEach-Object { "-r:$managed\$_.dll" }
$bin = "$PSScriptRoot\bin"
if (Test-Path $bin) { Remove-Item "$bin\*" -Force }
New-Item -ItemType Directory -Force $bin | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -nologo -noconfig -nostdlib+ -target:library -optimize+ "-out:$bin\$name.dll" @refs "$PSScriptRoot\src\*.cs"
if ($LASTEXITCODE) { throw 'Build failed' }
if (Test-Path "$PSScriptRoot\assets") { Copy-Item "$PSScriptRoot\assets\*.png" $bin }
Write-Output "Built $bin\$name.dll"
if ($Install) {
    $target = "$Game\Plugins\$name"
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item "$bin\*" $target -Force
    if (-not (Test-Path "$target\config.txt")) { Copy-Item "$PSScriptRoot\config.txt" $target }
    Write-Output "Installed to $target"
}
