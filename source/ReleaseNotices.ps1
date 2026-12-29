param(
  [Parameter(Mandatory=$true)][string]$OutputRoot,
  [Parameter(Mandatory=$true)][string]$StockZip
)
# Purely local build step. Copies only a pinned set of text notices. Never starts the product.
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$outputPath=(Resolve-Path -LiteralPath $OutputRoot).Path
$engine=Join-Path $outputPath 'MateEngine_Q'
$docs=Join-Path $outputPath '说明'
$dest=Join-Path $docs 'ThirdParty'
$src=Join-Path $PSScriptRoot 'ThirdParty'
$index=Join-Path $src 'SHA256.txt'
function Get-ReleaseHash([string]$Path){(Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash}
if((Get-ReleaseHash $StockZip) -ne 'BE7F41F0882DBA35AFE46D508D20D6D73BC188DC5884D7A5287CF956287A360C'){throw 'Wrong upstream ZIP'}
if((Get-ReleaseHash $index) -ne 'C1C84A71C74375DCCE8BB9DA2B853E67C1E5460001521EFB783C7DF7D12487D3'){throw 'Unexpected third-party notice index'}
$verified=@{}
foreach($line in [IO.File]::ReadAllLines($index)){
  if($line -cnotmatch '^([A-F0-9]{64})  ([A-Za-z0-9._-]+\.(?:txt|md))$'){throw 'Invalid notice index entry'}
  $file=$Matches[2];$expected=$Matches[1]
  if($verified.ContainsKey($file) -or (Get-ReleaseHash (Join-Path $src $file)) -ne $expected){throw "Invalid notice $file"}
  $verified.Add($file,$expected)
}
if($verified.Count -ne 34){throw 'Missing upstream notices'}
$verified.Add('SHA256.txt',(Get-ReleaseHash $index))
[void][IO.Directory]::CreateDirectory($dest)
foreach($file in $verified.Keys){
  $target=Join-Path $dest $file
  Copy-Item -LiteralPath (Join-Path $src $file) -Destination $target -Force
  if((Get-ReleaseHash $target) -ne $verified[$file]){throw "Notice copy failed $file"}
}
foreach($pair in @(@('Notice.txt','Notice.txt'),@('Upstream-NOTICE.txt','Upstream-NOTICE.txt'),@('LICENSE.md','MateEngine-LICENSE.md'))){
  if((Get-ReleaseHash (Join-Path $PSScriptRoot $pair[0])) -ne (Get-ReleaseHash (Join-Path $docs $pair[1]))){throw "Mismatched source and packaged notices $($pair[1])"}
}
$files=@('说明/Notice.txt','说明/Upstream-NOTICE.txt','说明/MateEngine-LICENSE.md','说明/形态转换说明.md','桌宠设置/Chaos.ico','桌宠设置/defaults.json','使用说明.txt','Chaos_Q2.vrm')
foreach($file in @('ChaosBubbles.png','ChaosClock.png','GameDeck.png','GameMenu.png','FormActions.png','Wool.png','Wool.qmesh','LLMManager.json','Kaesi_prompt.txt','llama-3.2-3b-instruct-q4_k_m.gguf')){
  $files+="MateEngine_Q/MateEngineX_Data/StreamingAssets/$file"
}
$hashes=foreach($file in $files){
  $sum=Get-ReleaseHash (Join-Path $outputPath $file)
  if($file.EndsWith('.gguf') -and $sum -ne 'C55A83BFB6396799337853CA69918A0B9BBB2917621078C34570BC17D20FD7A1'){throw 'Unexpected quantized model'}
  "$sum  $file"
}
[IO.File]::WriteAllLines((Join-Path $docs '构建输入校验.txt'),[string[]]$hashes,[Text.UTF8Encoding]::new($false))
$rows=[Collections.Generic.List[string]]::new()
$rows.Add('卡俄斯桌宠 · 修订版 50 · 随包二进制清单')
$rows.Add('上游基线为 MateEngine X3.3.0 Hotfix 1。下表版本取自文件资源，空缺或 0.0.0.0 不表示上游包版本。')
$rows.Add('Steamworks.NET 2024.8.0 的说明保留封装库原始参考值。两处 Valve 原生 DLL 的实测版本均为 09.60.44.10，各 319584 字节。')
$rows.Add('来源栏按同名文件与原版 ZIP 的 SHA-256 比较。上游原样文件可能保留构建机调试符号路径，程序不需要这些路径。')
$rows.Add('第三方许可和说明见 ThirdParty/INDEX.md。该表不改变各组件的授权范围。')
$rows.Add('')
$rows.Add("文件`t文件版本`t字节数`t来源`tSHA-256")
$stock=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $StockZip).Path)
$nativeCount=0
try{
  foreach($item in (Get-ChildItem -LiteralPath $outputPath -Recurse -File | Where-Object { $_.Extension -in '.dll','.exe' } | Sort-Object FullName)){
    $relative=[IO.Path]::GetRelativePath($outputPath,$item.FullName).Replace('\','/')
    $hash=Get-ReleaseHash $item.FullName
    $version=$item.VersionInfo.FileVersion
    if([string]::IsNullOrWhiteSpace($version)){$version='—'}
    $origin='定制新增'
    if($relative.StartsWith('MateEngine_Q/')){
      $entry=$stock.GetEntry($relative.Substring('MateEngine_Q/'.Length))
      if($null -ne $entry){
        $stream=$entry.Open()
        try{$same=(Get-FileHash -InputStream $stream -Algorithm SHA256).Hash -eq $hash}finally{$stream.Dispose()}
        $origin=if($same){'上游原样'}else{'改版处理'}
      }
    }
    if($item.Name -eq 'steam_api64.dll'){
       if($hash -ne 'E082BF5C9F881C822B1540A76B74F9D15E18019A73EBD206A559595BADCB7F65' -or $origin -ne '上游原样'){throw 'Unexpected Valve native binary'}
       $nativeCount++
    }
    $rows.Add("$relative`t$version`t$($item.Length)`t$origin`t$hash")
  }
}finally{$stock.Dispose()}
if($nativeCount -ne 2){throw 'Steam native loader layout changed'}
[IO.File]::WriteAllLines((Join-Path $docs '第三方组件与版本.txt'),$rows,[Text.UTF8Encoding]::new($true))
Write-Host "Notices checked: $($verified.Count). Build resources: $($hashes.Count). Executables and libraries: $($rows.Count-7)."
