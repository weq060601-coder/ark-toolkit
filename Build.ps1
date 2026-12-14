param([switch]$Offline)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.IO.Compression.FileSystem
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
foreach($d in 'inputs','dist','work'){[IO.Directory]::CreateDirectory("$PSScriptRoot\$d")|Out-Null}
$env:TEMP=$env:TMP="$PSScriptRoot\work"
function Get-CheckedAsset($Name,$Repo,$Tag,$Hash){
    $path="$PSScriptRoot\inputs\$Name"
    $url="https://github.com/weq060601-coder/$Repo/releases/download/$Tag/$Name"
    if($Repo -eq 'ArkPatch'){$url="https://codeload.github.com/weq060601-coder/ArkPatch/zip/$Tag"}
    if(!(Test-Path -LiteralPath $path) -and !$Offline){Invoke-WebRequest -Uri $url -OutFile $path -UseBasicParsing}
    if((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $Hash){throw "SHA256 mismatch: $Name"}
    return $path
}
$save=Get-CheckedAsset ARKSaveManager-Setup-v1.2.0.exe ark-ascended-save-manager v1.2.0 fb055a2578413e36ef50302ddf834bfea99dcdd7e873329255ef86bebdd08c9b
$map=Get-CheckedAsset MapLite-v1.1.0-Windows-x64.zip ark-maplite v1.1.0 8b89ccfb55e7775043be5caab371eb1cf713a07432c8528d0b6f9b0632e1c736
$dl=Get-CheckedAsset ARK-DLSSG-Setup.exe ark-dlssg v1.0.0-beta.1 39a64a5a98ad28fb7b01a9ccc5b8e6c0a0ebda5fe6145c423ac7c1a6abf0e183
$pve=Get-CheckedAsset ARK-PvE-Fix.exe ark-nondedicated-pve-fix v1.0.0-beta.1 bc087ae63629bde90097d2a07ff5a3c5b47dfa20f5520ce78fe5395aa83ef137
$commit='4723071cb1b349d8687866753ad2400c943a7935'
$patch=Get-CheckedAsset ArkPatch.zip ArkPatch $commit da1e72189be918fe8dd4e189d8dfc6fe8cc450c075953560fd1a942c48b5764d
$tmp="$PSScriptRoot\work\$([guid]::NewGuid().ToString('N'))"
[IO.Compression.ZipFile]::ExtractToDirectory($patch,$tmp)
$ap="$tmp\ArkPatch-$commit"
& "$ap\v2\src\build.ps1"
$bundle="$tmp\payload"
foreach($d in 'Save','Map','Weather','DLSS','PvE'){[IO.Directory]::CreateDirectory("$bundle\$d")|Out-Null}
Copy-Item -LiteralPath $save -Destination "$bundle\Save"
Copy-Item -LiteralPath $dl -Destination "$bundle\DLSS"
Copy-Item -LiteralPath $pve -Destination "$bundle\PvE"
Copy-Item -LiteralPath main.lua -Destination "$bundle\Weather"
[IO.Compression.ZipFile]::ExtractToDirectory($map,"$bundle\Map")
Copy-Item -LiteralPath $ap -Destination "$bundle\ArkPatch" -Recurse
[IO.Compression.ZipFile]::CreateFromDirectory($bundle,"$tmp\Tools.zip",[IO.Compression.CompressionLevel]::NoCompression,$false)
$sha=(Get-FileHash "$tmp\Tools.zip").Hash
[IO.File]::WriteAllText("$tmp\Digest.cs","internal static class Digest { internal const string Value = ""$sha""; }")
$common=@('/nologo','/codepage:65001','/platform:x64','/optimize+','/reference:System.IO.Compression.dll',"/resource:$tmp\Tools.zip,Tools.zip",'SteamLocator.cs','Kit.cs','Window.cs',"$tmp\Digest.cs")
& "$fx\csc.exe" /target:winexe /win32manifest:app.manifest /out:dist\ARK-Toolkit.exe @common
if($LASTEXITCODE){throw 'Compile failed'}
& "$fx\csc.exe" /target:exe /main:Verify /out:work\Verify.exe @common Verify.cs
if($LASTEXITCODE){throw 'Verify compile failed'}
& ".\work\Verify.exe"
if($LASTEXITCODE){throw 'Verify failed'}
Get-FileHash dist\ARK-Toolkit.exe

