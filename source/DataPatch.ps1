param([Parameter(Mandatory=$true)][string]$Managed)
# Apply after the stock X3.3.0 Hotfix 1 integration and the chat patch.
$ErrorActionPreference='Stop'
$op=[Mono.Cecil.Cil.OpCodes]
$forms=[Mono.Cecil.ModuleDefinition]::ReadModule("$Managed\ChaosForms.dll")
function Get-DataHook($module,[string]$type,[string]$method){
  $target=@($forms.GetType($type).Methods|Where-Object Name -eq $method)
  if($target.Count -ne 1 -or !$target[0].IsStatic -or !$target[0].IsPublic){throw "Missing form hook $method"}
  return $module.ImportReference($target[0])
}
function Disable-LegacyMethod($fn){
  if(!$fn -or $fn.ReturnType.FullName -ne 'System.Void'){throw 'Unexpected legacy callback'}
  $fn.Body=[Mono.Cecil.Cil.MethodBody]::new($fn)
  $fn.Body.GetILProcessor().Emit($op::Ret)
}
function Set-AtomicSave($module,$fn){
  $write=@($fn.Body.Instructions|Where-Object {$_.Operand.FullName -eq 'System.Void System.IO.File::WriteAllText(System.String,System.String)'})
  if($write.Count -ne 1){throw "Unexpected save path $fn"}
  $write[0].Operand=Get-DataHook $module SafeStorage WriteText
}
try{
  $path="$Managed\Assembly-CSharp.dll"
  $a=[Mono.Cecil.ModuleDefinition]::ReadModule($path)
  try{
    $reset=$a.GetType('SettingsHandlerButtons').Methods|Where-Object Name -eq OnResetClicked
    $call=@($reset.Body.Instructions|Where-Object {$_.Operand.FullName -eq 'System.Void VRMLoader::ResetModel()'})
    if($call.Count -ne 1 -or $call[0].Previous.Operand.Name -ne 'vrmLoader' -or $call[0].Next.Operand.DeclaringType.Name -ne 'SaveLoadHandler'){throw 'Unexpected settings reset callback'}
    # Keep existing settings controls and their save. No model reset, selection
    # change or shared VRM folder cleanup, including via serialized Unity calls.
    $call[0].OpCode=$op::Pop;$call[0].Operand=$null
    Disable-LegacyMethod ($a.GetType('VRMLoader').Methods|Where-Object Name -eq ResetModel)
    # Upstream's reset also turns Discord RPC on, sets every volume to 100%
    # and restores the stock avatar scale. Use the packaged Kaesi defaults
    # both on the visible widgets and in the settings fields they represent.
    $defaults=Get-Content -LiteralPath "$Managed\..\..\..\桌宠设置\defaults.json" -Raw -Encoding utf8|ConvertFrom-Json -AsHashtable
    foreach($group in 'Toggles','Sliders','Audio'){
      $handler=$a.GetType("SettingsHandler$group")
      $fn=$handler.Methods|Where-Object Name -eq ResetToDefaults
      $count=0
      foreach($i in $fn.Body.Instructions){
        if($i.OpCode.Code -eq 'Stfld' -and $i.Operand.DeclaringType.Name -eq 'SettingsData'){
          $key=$i.Operand.Name
        }elseif($i.Operand.Name -in 'SetIsOnWithoutNotify','SetValueWithoutNotify'){
          $source=$i.Previous
          while($source -and $source.OpCode.Code -ne 'Ldfld'){$source=$source.Previous}
          if(!$source -or $source.Operand.DeclaringType.Name -ne $handler.Name){throw "Unexpected $group reset control"}
          $key=$source.Operand.Name -replace '(Toggle|Slider)$',''
          if($key -eq 'hueShift'){$key='uiHueShift'}
          if($key -eq 'saturation'){$key='uiSaturation'}
        }else{continue}
        if(!$defaults.Contains($key)){throw "Missing packaged reset value $key"}
        $literal=$i.Previous
        switch([string]$literal.OpCode.Code){
          'Ldc_R4' {$literal.Operand=[single]$defaults[$key]}
          'Ldc_I4_S' {$literal.Operand=[sbyte]$defaults[$key]}
          {$_ -in 'Ldc_I4_0','Ldc_I4_1'} {
            if($defaults[$key]){$literal.OpCode=$op::Ldc_I4_1}else{$literal.OpCode=$op::Ldc_I4_0}
          }
          default {throw "Unexpected reset constant $key"}
        }
        $count++
      }
      if($count -ne @{Toggles=37;Sliders=26;Audio=6}[$group]){throw "Unexpected $group reset field count"}
      if($group -eq 'Toggles'){
        # The stock handler resets the widget but omits its backing field.
        $slot=$fn.Body.Instructions|Where-Object {$_.OpCode.Code -eq 'Stfld' -and $_.Operand.Name -eq 'enableMinecraftMessages'}
        $field=$slot.Operand.DeclaringType.Fields|Where-Object Name -eq 'enableRandomAvatar'
        if(!$field -or $defaults['enableRandomAvatar']){throw 'Unexpected random avatar default'}
        $il=$fn.Body.GetILProcessor()
        $value=$slot.Previous
        $il.InsertBefore($value,$il.Create($op::Dup))
        $il.InsertBefore($value,$il.Create($op::Ldc_I4_0))
        $il.InsertBefore($value,$il.Create($op::Stfld,$field))
      }
    }
    foreach($name in 'Start','DeleteHistoryFiles'){
      Disable-LegacyMethod ($a.GetType('DeleteAIHistory').Methods|Where-Object Name -eq $name)
    }
    Set-AtomicSave $a ($a.GetType('SaveLoadHandler').Methods|Where-Object Name -eq SaveToDisk)
    $blend=$a.GetType('BlendshapeManager')
    Set-AtomicSave $a ($blend.Methods|Where-Object Name -eq SaveToDisk)
    $build=$blend.Methods|Where-Object Name -eq BuildRefsIfChanged
    $il=$build.Body.GetILProcessor()
    $enabled=$build.Body.Instructions|Where-Object {$_.Operand.FullName -eq 'System.Boolean UnityEngine.Renderer::get_enabled()'}
    $name=$build.Body.Instructions|Where-Object {$_.Operand.Name -eq 'GetBlendShapeName'}
    $head=($build.Body.Instructions|Where-Object {$_.Operand.Name -eq 'ResolveActiveAvatarRoot'}).Next.Next
    if(!$enabled -or $name.Previous.Previous.Operand.Name -ne 'get_sharedMesh' -or $head.OpCode.Code -ne 'Ldloc_1'){throw 'Unexpected expression scan'}
    $enabled.OpCode=$op::Call;$enabled.Operand=Get-DataHook $a ChaosForms IncludeRenderer
    $mesh=$name.Previous.Previous;$mesh.OpCode=$op::Nop;$mesh.Operand=$null
    $name.OpCode=$op::Call;$name.Operand=Get-DataHook $a ChaosForms ExpressionName
    $il.InsertBefore($head,$il.Create($op::Ldloc_1))
    $il.InsertBefore($head,$il.Create($op::Call,(Get-DataHook $a ChaosForms ExpressionProfile)))
    $il.InsertBefore($head,$il.Create($op::Stloc_1))
    $a.Write("$path.data")
  }finally{$a.Dispose()}
  [IO.File]::Move("$path.data",$path,$true)
  $path="$Managed\undream.llmunity.Runtime.dll"
  $a=[Mono.Cecil.ModuleDefinition]::ReadModule($path)
  try{
    $save=$a.GetType('LLMUnity.LLMCharacter').NestedTypes|Where-Object Name -like '<Save>d__*'
    Set-AtomicSave $a ($save.Methods|Where-Object Name -eq MoveNext)
    $a.Write("$path.data")
  }finally{$a.Dispose()}
  [IO.File]::Move("$path.data",$path,$true)
}finally{$forms.Dispose()}
