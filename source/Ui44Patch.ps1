param([Parameter(Mandatory=$true)][string]$Managed)
# MateEngine X3.3.0 Hotfix 1. Stop on any incompatible upstream change.
$ErrorActionPreference='Stop'
$op=[Mono.Cecil.Cil.OpCodes]
function Save-UiModule([Mono.Cecil.ModuleDefinition]$module,[string]$name){
 $path=Join-Path $Managed ($name+'.dll')
 $module.Write("$path.ui44");$module.Dispose();[IO.File]::Move("$path.ui44",$path,$true)
}
$a=[Mono.Cecil.ModuleDefinition]::ReadModule("$Managed\Assembly-CSharp.dll")
# Include next week's same weekday. Do not change the separate modulo-7 index.
$schedule=$a.GetType('AvatarBigScreenTimer').Methods | Where-Object Name -eq ComputeNextTime
$bound=@($schedule.Body.Instructions | Where-Object {$_.OpCode.Code -eq 'Ldc_I4_7' -and $_.Next.OpCode.Code -eq 'Blt_S' -and $_.Previous.OpCode.Code -eq 'Ldloc_2'})
if($bound.Count -ne 1 -or $bound[0].Next.Operand.Offset -ne 0x80){throw 'Unexpected weekly alarm loop'}
$bound[0].OpCode=$op::Ldc_I4_8
# With a corrupt mask (no valid days), omit the alarm instead of inventing a
# timestamp using the current wall clock. Valid masks always return in the loop.
$tail=$bound[0].Next.Next
if($tail.OpCode.Code -ne 'Ldarga_S' -or $tail.Next.Operand -ne 7 -or $tail.Next.Next.Operand.Name -ne 'AddDays' -or $tail.Next.Next.Next.OpCode.Code -ne 'Ret'){throw 'Unexpected alarm fallback'}
$tail.OpCode=$op::Ldsfld;$tail.Operand=$schedule.Body.Instructions[2].Operand
$tail.Next.OpCode=$op::Nop;$tail.Next.Operand=$null;$tail.Next.Next.OpCode=$op::Nop;$tail.Next.Next.Operand=$null
$tray=$a.GetType('SystemTray').Methods | Where-Object Name -eq BuildMenu
foreach($entry in $tray.Body.Instructions){
 if($entry.OpCode.Code -ne 'Ldstr'){continue}
 switch($entry.Operand){
  'Quit MateEngine' {$entry.Operand='退出桌宠'}
  '✔ Hide App from Taskbar' {$entry.Operand='✔ 从任务栏隐藏'}
  '✖ Show App in Taskbar' {$entry.Operand='✖ 在任务栏显示'}
 }
}
# Localize newly created entries only. Never rewrite a saved label or a schedule.
foreach($row in @(@('OnAddAlarm','Alarm','闹钟'),@('OnAddTimer','Timer','计时器'))){
 $add=$a.GetType('SettingsHandlerBigScreen').Methods|Where-Object Name -eq $row[0]
 $title=@($add.Body.Instructions|Where-Object {$_.OpCode.Code -eq 'Ldstr' -and $_.Operand -ceq $row[1]})
 if($title.Count -ne 1){throw 'Alarm title callback changed'}
 $title[0].Operand=$row[2]
}
$walk=[Mono.Cecil.ModuleDefinition]::ReadModule("$Managed\ChaosPose.dll")
$reset=$a.GetType('SettingsHandlerButtons').Methods|Where-Object Name -eq OnResetClicked
$ret=@($reset.Body.Instructions|Where-Object {$_.OpCode.Code -eq 'Ret'})
if($ret.Count -ne 1 -or $ret[0].Previous.Operand.Name -ne 'SaveToDisk'){throw 'Settings reset callback changed'}
$hook=$walk.GetType('ChaosPose').Methods|Where-Object Name -eq ResetWalkDefaults
$il=$reset.Body.GetILProcessor();$il.InsertBefore($ret[0],$il.Create($op::Call,$a.ImportReference($hook)))
Save-UiModule $a 'Assembly-CSharp';$walk.Dispose()
# UniWindow normally only counts visible pixels. Ask about the existing clock
# hotspot just before choosing native click-through. Keep its own hit-test
# enable/disable preferences, window styles and all non-clock locations intact.
$k=[Mono.Cecil.ModuleDefinition]::ReadModule("$Managed\Kirurobo.UniWindowController.dll")
$p=[Mono.Cecil.ModuleDefinition]::ReadModule("$Managed\ChaosPose.dll")
$fn=$k.GetType('Kirurobo.UniWindowController').Methods | Where-Object Name -eq UpdateClickThrough
$target=@($fn.Body.Instructions | Where-Object {$_.OpCode.Code -eq 'Ldfld' -and $_.Operand.Name -eq 'onObject' -and $_.Next.OpCode.Code -eq 'Stloc_0'})
$hook=$p.GetType('ChaosPose').Methods | Where-Object Name -eq ClockWindowHit
if($target.Count -ne 1 -or !$hook.IsStatic -or $hook.Parameters.Count -ne 1 -or $hook.ReturnType.FullName -ne 'System.Boolean'){throw 'Unexpected clock window input hook'}
$il=$fn.Body.GetILProcessor();$il.InsertAfter($target[0],$il.Create($op::Call,$k.ImportReference($hook)))
# Preserve the point held by the user across per-monitor window resizes.
# Store dimensions on each handle. UniWindow's OnDrag keeps its original rules
# for modifiers, fullscreen and window sitting. A resize can arrive after the
# last pointer motion, so check on Update and on release, too.
$move=$k.GetType('Kirurobo.UniWindowMoveHandle');$ctl=$k.GetType('Kirurobo.UniWindowController')
$fields=@{};foreach($field in $move.Fields){$fields[$field.Name]=$field}
$getSize=$ctl.Methods|Where-Object Name -eq get_windowSize
$getCursor=$ctl.Methods|Where-Object Name -eq get_cursorPosition
$putPos=$ctl.Methods|Where-Object Name -eq set_windowPosition
$resize=$p.GetType('ChaosPose').Methods|Where-Object Name -eq ResizeDrag
$begin=$move.Methods|Where-Object Name -eq OnBeginDrag
$first=@($begin.Body.Instructions|Where-Object {$_.OpCode.Code -eq 'Stfld' -and $_.Operand.Name -eq '_grabOffset'})
if($first.Count -ne 1 -or $getSize.ReturnType.FullName -ne 'UnityEngine.Vector2' -or $resize.Parameters.Count -ne 8 -or $move.Fields.Name -contains '_kaesiDragSize'){throw 'Unexpected UniWindow drag fields'}
$dim=[Mono.Cecil.FieldDefinition]::new('_kaesiDragSize',[Mono.Cecil.FieldAttributes]::Private,$getSize.ReturnType)
$move.Fields.Add($dim);$fields[$dim.Name]=$dim
$il=$begin.Body.GetILProcessor();$next=$first[0].Next
$il.InsertBefore($next,$il.Create($op::Ldarg_0));$il.InsertBefore($next,$il.Create($op::Ldarg_0))
$il.InsertBefore($next,$il.Create($op::Ldfld,$fields['_uniwinc']));$il.InsertBefore($next,$il.Create($op::Callvirt,$getSize))
$il.InsertBefore($next,$il.Create($op::Stfld,$dim))
$fix=[Mono.Cecil.MethodDefinition]::new('KaesiDragResize',[Mono.Cecil.MethodAttributes]::Private,$k.TypeSystem.Void)
$move.Methods.Add($fix);$il=$fix.Body.GetILProcessor();$ret=$il.Create($op::Ret)
foreach($getter in @($getSize,$getCursor)){
 $il.Emit($op::Ldarg_0);$il.Emit($op::Ldfld,$fields['_uniwinc']);$il.Emit($op::Callvirt,$getter)
}
foreach($field in '_avatarAnimator','_hasSitParam'){$il.Emit($op::Ldarg_0);$il.Emit($op::Ldfld,$fields[$field])}
foreach($field in '_kaesiDragSize','_grabOffset','_dragTarget','_dragVel'){$il.Emit($op::Ldarg_0);$il.Emit($op::Ldflda,$fields[$field])}
$il.Emit($op::Call,$k.ImportReference($resize));$il.Emit($op::Brfalse,$ret)
$il.Emit($op::Ldarg_0);$il.Emit($op::Ldfld,$fields['_uniwinc']);$il.Emit($op::Ldarg_0);$il.Emit($op::Ldfld,$fields['_dragTarget'])
$il.Emit($op::Callvirt,$putPos);$il.Append($ret)
foreach($method in 'Update','EndDragging'){
 $fn=$move.Methods|Where-Object Name -eq $method
 $guard=@($fn.Body.Instructions|Where-Object {$_.OpCode.Code -eq 'Ldfld' -and $_.Operand.Name -eq '_isDragging'})
 if($guard.Count -ne 1){throw "Drag guard changed in $method"}
 $branch=$guard[0].Next;$il=$fn.Body.GetILProcessor()
 if($branch.OpCode.Code -eq 'Brtrue_S'){$anchor=$branch.Operand}
 elseif($branch.OpCode.Code -eq 'Brfalse_S'){$anchor=$branch.Next}
 else{throw "Unexpected drag branch in $method"}
 if($anchor.OpCode.Code -ne 'Ldarg_0'){throw 'Drag stack changed'}
 $il.InsertBefore($anchor.Next,$il.Create($op::Ldarg_0));$il.InsertAfter($anchor,$il.Create($op::Call,$fix))
}
Save-UiModule $k 'Kirurobo.UniWindowController';$p.Dispose()
