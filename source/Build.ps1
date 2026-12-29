param(
 [Parameter(Mandatory=$true)][string]$StockZip,
 [Parameter(Mandatory=$true)][string]$Assets,
 [Parameter(Mandatory=$true)][string]$Destination,
 [Parameter(Mandatory=$true)][string]$UnityEditor
)
# Windows x64. Use PowerShell 7. Python needs UnityPy==1.25.4.
$ErrorActionPreference="Stop"
$root=$PSScriptRoot
$StockZip=(Resolve-Path -LiteralPath $StockZip).Path
$Assets=(Resolve-Path -LiteralPath $Assets).Path
$UnityEditor=(Resolve-Path -LiteralPath $UnityEditor).Path
$out=[IO.Path]::GetFullPath($Destination)
if(Test-Path -LiteralPath $out){throw "Choose a new output directory"}
if((Get-FileHash -LiteralPath $StockZip).Hash -ne 'BE7F41F0882DBA35AFE46D508D20D6D73BC188DC5884D7A5287CF956287A360C'){throw 'Requires the official X3.3.0 Hotfix 1 archive'}
$u="$UnityEditor\Data\MonoBleedingEdge"
$mono="$u\bin\mono.exe";$mcs="$u\lib\mono\4.5\mcs.exe"
[void][Reflection.Assembly]::LoadFile((Get-ChildItem "$u\lib\mono\gac\Mono.Cecil\0.11*\Mono.Cecil.dll").FullName)
$stock=Join-Path $env:TEMP ("KaesiEngine-"+[guid]::NewGuid().ToString('N'))
[IO.Compression.ZipFile]::ExtractToDirectory($StockZip,$stock)
$engine="$out\MateEngine_Q";$data="$engine\MateEngineX_Data";$m="$data\Managed";$sa="$data\StreamingAssets"
[void][IO.Directory]::CreateDirectory($out)
Push-Location -LiteralPath $root
try {
foreach($x in Get-ChildItem -LiteralPath $stock -File -Recurse){
 $s=$x.FullName.Substring($stock.Length)
 if($x.Extension -in '.pdb','.exp','.lib','.deactivated' -or $x.Name -in '.keep','sharedassets0.assets','sharedassets0.assets.resS','level0' -or $s.Contains('\windows-cuda-cu12.2.0-full\') -or $s.Contains('\windows-hip\')){continue}
 [void][IO.Directory]::CreateDirectory((Split-Path "$engine$s" -Parent));Copy-Item -LiteralPath $x.FullName -Destination "$engine$s"
}
foreach($entry in '说明\Notice.txt','说明\Upstream-NOTICE.txt','说明\MateEngine-LICENSE.md','说明\形态转换说明.md','桌宠设置\Chaos.ico','桌宠设置\defaults.json','使用说明.txt','Chaos_Q2.vrm'){
 [void][IO.Directory]::CreateDirectory((Split-Path -Parent "$out\$entry"));Copy-Item -LiteralPath "$Assets\$entry" -Destination "$out\$entry"
}
$files='ChaosBubbles.png','ChaosClock.png','GameDeck.png','GameMenu.png','FormActions.png','Wool.png','Wool.qmesh','LLMManager.json','Kaesi_prompt.txt','llama-3.2-3b-instruct-q4_k_m.gguf'
foreach($file in $files){Copy-Item -LiteralPath "$Assets\MateEngine_Q\MateEngineX_Data\StreamingAssets\$file" -Destination $sa -Force}
python -X utf8 strip.py "$stock\MateEngineX_Data" $data
if($LASTEXITCODE){throw 'assets'}
$cs="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$opt=@('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001','/r:System.Drawing.dll','/r:System.Windows.Forms.dll')
$icon="/win32icon:$out\桌宠设置\Chaos.ico"
& $cs @opt $icon /r:System.Web.Extensions.dll "/out:$out\启动卡俄斯.exe" Launcher.cs
if($LASTEXITCODE){throw 'launcher'}
& $cs @opt $icon "/out:$out\导入卡俄斯皮肤.exe" StartImport.cs
if($LASTEXITCODE){throw 'import'}
& $cs @opt $icon "/out:$engine\KaesiSkinWindow.exe" Gate.cs Adapt.cs SafeStorage.cs
if($LASTEXITCODE){throw 'window'}
& $cs @opt $icon "/out:$sa\GameAdd.exe" GameAdd.cs
if($LASTEXITCODE){throw 'game picker'}
# Keep the validated game helpers byte-for-byte when rebuilding an unchanged release.
# If a helper or its source differs, rebuild it from the included source instead.
function Copy-VerifiedHelper([string]$id,[string]$exeHash,[string]$srcHash){
 $file=Join-Path $Assets "MateEngine_Q\MateEngineX_Data\StreamingAssets\$id.exe"
 if((Test-Path -LiteralPath $file -PathType Leaf) -and (Get-FileHash -LiteralPath $file).Hash -eq $exeHash -and (Get-FileHash -LiteralPath "$root\$id.cs").Hash -eq $srcHash){
   Copy-Item -LiteralPath $file -Destination "$sa\$id.exe" -Force
   return $true
 }
 return $false
}
if(!(Copy-VerifiedHelper 'GameList' 'C4CBEFAF22859D25F203FAFECCC4DA61C0366AC47386BFA460E8207C3F450C51' '7995F3A24CEB74D4F6092A3D79A2B8B32BED54D6643AB40E7F494203345722C7')){
& $cs @opt $icon "/out:$sa\GameList.exe" GameList.cs
if($LASTEXITCODE){throw 'list'}
}
if(!(Copy-VerifiedHelper 'ChaosGamePad' 'F38992C414598099C9D83BD72CAB0A46A56186EA1C97A73F271019E922750649' '665B0B8AD654CA593D680E45C70BAC62919C15EFD9214F23E3707CBEE86D84BF')){
& $mono $mcs -target:winexe -platform:x64 -optimize+ -r:System.Drawing.dll -r:System.Windows.Forms.dll "-out:$sa\ChaosGamePad.exe" ChaosGamePad.cs
if($LASTEXITCODE){throw 'pad'}
}
function Build-Extension([string]$name,[string[]]$files,[string[]]$refs){
 $flags=$refs|ForEach-Object {"-r:$m\$_.dll"}
 & $mono $mcs -nowarn:0618 -nostdlib -noconfig -target:library -optimize+ @flags "-out:$m\$name.dll" @files
 if($LASTEXITCODE){throw $name}
}
$basic=@('mscorlib','System','System.Core','UnityEngine','UnityEngine.CoreModule','UnityEngine.ImageConversionModule','UnityEngine.UIModule','UnityEngine.UI','UnityEngine.TextRenderingModule','UnityEngine.InputLegacyModule')
Build-Extension 'ChaosPose' @('ChaosPose.cs') ($basic+@('undream.llmunity.Runtime','UnityEngine.AnimationModule','UnityEngine.PhysicsModule','VRM','UnityEngine.DirectorModule','Unity.TextMeshPro','UnityEngine.TextCoreFontEngineModule','UnityEngine.TextCoreTextEngineModule'))
Build-Extension 'ChaosMusic' @('ChaosMusic.cs') ($basic+@('Unity.TextMeshPro','UnityEngine.TextCoreFontEngineModule','UnityEngine.TextCoreTextEngineModule','NAudio.Core','NAudio.Wasapi'))
Build-Extension 'ChaosForms' @('ChaosForms.cs','FormRig.cs','SafeStorage.cs') ($basic+@('ChaosPose'))
Build-Extension 'ChaosChatClear' @('ChatClear.cs','KaesiDialogue.cs') ($basic+@('ChaosPose','undream.llmunity.Runtime'))
. "$root\Integrate.ps1"
& "$root\ReleasePatch.ps1" -Managed $m
& "$root\LlmPatch.ps1" -Managed $m
& "$root\CompatPatch.ps1" -Managed $m
& "$root\DataPatch.ps1" -Managed $m
& "$root\Ui44Patch.ps1" -Managed $m
& "$root\ReleaseNotices.ps1" -OutputRoot $out -StockZip $StockZip
Write-Host "Output $out"
Write-Host "Unmodified temporary upstream files: $stock"
} finally { Pop-Location }
