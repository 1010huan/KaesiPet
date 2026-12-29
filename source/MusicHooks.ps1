$apps=$asm.GetType("AllowedAppsManager")
$avatar=$asm.GetType("AvatarAnimatorController")
function Get-Bridge($name){$asm.ImportReference(($helper.GetType("ChaosMusic").Methods|Where-Object Name -eq $name))}
function Get-FreshBody($type,$name){
 $fn=$type.Methods|Where-Object Name -eq $name
 $fn.Body=[Mono.Cecil.Cil.MethodBody]::new($fn)
 $fn.Body.GetILProcessor()
}
$op=[Mono.Cecil.Cil.OpCodes]
$il=Get-FreshBody $apps 'GetRunningAudioAppNames'
$il.Emit($op::Call,(Get-Bridge Players))
$il.Emit($op::Ret)
$il=Get-FreshBody $apps 'UpdateDefaultDevice'
$il.Emit($op::Ret)
$start=$apps.Methods|Where-Object Name -eq 'Start'
$il=$start.Body.GetILProcessor()
if($start.Body.Instructions[-1].OpCode.Code -ne 'Ret'){throw 'start'}
$il.Remove($start.Body.Instructions[-1])
$il.Emit($op::Ldarg_0)
foreach($field in 'runningAppsDropdown','addToAllowedListButton'){
 $il.Emit($op::Ldarg_0)
 $il.Emit($op::Ldfld,($apps.Fields|Where-Object Name -eq $field))
}
$il.Emit($op::Call,(Get-Bridge Watch))
$il.Emit($op::Ret)
$il=Get-FreshBody $avatar 'IsValidAppPlaying'
foreach($field in 'allowedApps','SOUND_THRESHOLD','isDancing','lastSoundCheckTime'){
 $il.Emit($op::Ldarg_0)
 $code=if($field -eq 'lastSoundCheckTime'){$op::Ldflda}else{$op::Ldfld}
 $il.Emit($code,($avatar.Fields|Where-Object Name -eq $field))
}
$il.Emit($op::Call,(Get-Bridge Playing))
$il.Emit($op::Ret)
function Clear-DeviceCheck($name,$min,$max,$count){
 $fn=$avatar.Methods|Where-Object Name -eq $name
 $ops=@($fn.Body.Instructions | Where-Object {$_.Offset -ge $min -and $_.Offset -lt $max})
 if($ops.Count -ne $count){throw "layout: $name $($ops.Count)"}
 foreach($ins in $ops){$ins.OpCode=$op::Nop;$ins.Operand=$null}
}
Clear-DeviceCheck 'OnEnable' 0x1a 0x38 10
Clear-DeviceCheck 'CheckForSound' 0x1f 0x28 4
$co=($avatar.NestedTypes|Where-Object Name -like '*CheckSoundContinuously*').Methods|Where-Object Name -eq MoveNext
$sleep=$co.Body.Instructions|Where-Object {$_.OpCode.Code -eq 'Ldc_R4' -and $_.Operand -eq 2}
if(!$sleep){throw 'interval'}
$sleep.Operand=[single]0.5

