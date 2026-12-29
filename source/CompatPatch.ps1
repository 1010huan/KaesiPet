param([Parameter(Mandatory=$true)][string]$Managed)
# The stock OnEnable binds a socket before the user's preferences are applied.
# Drive the listener on settings transitions instead, once per active component.
$ErrorActionPreference='Stop'
$path=Join-Path $Managed 'Assembly-CSharp.dll'
$asm=[Mono.Cecil.ModuleDefinition]::ReadModule($path)
$op=[Mono.Cecil.Cil.OpCodes]
$mc=$asm.GetType('AvatarMinecraftMessages')
$store=$asm.GetType('SaveLoadHandler')
$get=$store.Methods | Where-Object Name -eq get_Instance
$data=$store.Fields | Where-Object Name -eq data
$want=($store.NestedTypes|Where-Object Name -eq SettingsData).Fields|Where-Object Name -eq enableMinecraftMessages
$flag=$mc.Fields | Where-Object Name -eq enableMinecraftMessages
$bind=$mc.Methods|Where-Object Name -eq OnEnable
$close=$mc.Methods|Where-Object Name -eq SafeClose
$update=$mc.Methods|Where-Object Name -eq Update
$disable=$mc.Methods|Where-Object Name -eq OnDisable
if(!$want -or !$flag -or !$bind -or !$close -or !$update -or !$get -or !$disable -or !$data -or !$data.IsPublic -or !$get.IsPublic -or !$want.IsPublic -or !($bind.Body.Instructions|Where-Object {$_.Operand.DeclaringType.Name -eq 'UdpClient'})){throw 'Incompatible Minecraft settings or listener'}
$bind.Name='StartConfiguredListener'
$attempt=[Mono.Cecil.FieldDefinition]::new('listenerRequested',[Mono.Cecil.FieldAttributes]::Private,$asm.TypeSystem.Boolean)
$mc.Fields.Add($attempt)
$il=$disable.Body.GetILProcessor();$first=$disable.Body.Instructions[0]
$il.InsertBefore($first,$il.Create($op::Ldarg_0));$il.InsertBefore($first,$il.Create($op::Ldc_I4_0));$il.InsertBefore($first,$il.Create($op::Stfld,$attempt))
$il=$update.Body.GetILProcessor();$first=$update.Body.Instructions[0]
$off=$il.Create($op::Ldarg_0);$ret=$il.Create($op::Ret)
# One bind attempt per ON transition, even if the port is occupied. The original
# Update still drains queued events after OFF without displaying stale events.
function Add-McInstruction($ins){$il.InsertBefore($first,$ins)}
Add-McInstruction $il.Create($op::Call,$get)
Add-McInstruction $il.Create($op::Brfalse,$off)
Add-McInstruction $il.Create($op::Call,$get)
Add-McInstruction $il.Create($op::Ldfld,$data)
Add-McInstruction $il.Create($op::Brfalse,$off)
Add-McInstruction $il.Create($op::Call,$get)
Add-McInstruction $il.Create($op::Ldfld,$data)
Add-McInstruction $il.Create($op::Ldfld,$want)
Add-McInstruction $il.Create($op::Brfalse,$off)
Add-McInstruction $il.Create($op::Ldarg_0)
Add-McInstruction $il.Create($op::Ldc_I4_1)
Add-McInstruction $il.Create($op::Stfld,$flag)
Add-McInstruction $il.Create($op::Ldarg_0)
Add-McInstruction $il.Create($op::Ldfld,$attempt)
Add-McInstruction $il.Create($op::Brtrue,$first)
Add-McInstruction $il.Create($op::Ldarg_0)
Add-McInstruction $il.Create($op::Ldc_I4_1)
Add-McInstruction $il.Create($op::Stfld,$attempt)
Add-McInstruction $il.Create($op::Ldarg_0)
Add-McInstruction $il.Create($op::Call,$bind)
Add-McInstruction $il.Create($op::Br,$first)
Add-McInstruction $off
Add-McInstruction $il.Create($op::Ldc_I4_0)
Add-McInstruction $il.Create($op::Stfld,$flag)
Add-McInstruction $il.Create($op::Ldarg_0)
Add-McInstruction $il.Create($op::Ldfld,$attempt)
Add-McInstruction $il.Create($op::Brfalse,$ret)
Add-McInstruction $il.Create($op::Ldarg_0)
Add-McInstruction $il.Create($op::Call,$disable)
Add-McInstruction $il.Create($op::Br,$first)
Add-McInstruction $ret
# Keep the upstream Windows startup option separate. Never apply registry changes
# just because the settings UI was loaded. Only a user's toggle runs that path.
$st=$asm.GetType('SystemStartHandler')
$start=$st.Methods|Where-Object Name -eq Start
$load=$start.Body.Instructions|Where-Object {$_.Operand.Name -eq 'LoadFromSaveWithoutNotify'}
if(!$load -or $load.Next.OpCode.Code -ne 'Ldarg_0' -or $start.Body.Instructions[-2].Operand.Name -ne 'TryApplyRegistry'){throw 'Unexpected autostart initialization'}
$il=$start.Body.GetILProcessor()
while($load.Next.OpCode.Code -ne 'Ret'){$il.Remove($load.Next)}
$awake=$st.Methods|Where-Object Name -eq Awake
$il=$awake.Body.GetILProcessor();$head=$awake.Body.Instructions[0]
$il.InsertBefore($head,$il.Create($op::Ldarg_0));$il.InsertBefore($head,$il.Create($op::Ldstr,'KaesiPet'))
$il.InsertBefore($head,$il.Create($op::Stfld,($st.Fields|Where-Object Name -eq runKeyName)))
$quoted=$st.Methods|Where-Object Name -eq GetCurrentExecutablePathQuoted
$ins=$quoted.Body.Instructions
if($ins[3].Operand.Name -ne 'get_productName' -or $ins[6].Operand.Name -ne 'Combine' -or $ins[10].OpCode.Code -ne 'Brfalse_S'){throw 'Unexpected autostart path'}
$full=$asm.GetMemberReferences()|Where-Object FullName -eq 'System.String System.IO.Path::GetFullPath(System.String)'|Select-Object -First 1
$empty=$ins|Where-Object {$_.Operand.FullName -eq 'System.String System.String::Empty'}|Select-Object -First 1
$ins[3].OpCode=$op::Ldstr;$ins[3].Operand='..\启动卡俄斯.exe'
foreach($ix in 4,5){$ins[$ix].OpCode=$op::Nop;$ins[$ix].Operand=$null}
# A missing launcher should not silently register the raw engine executable.
$missing=$ins[10].Operand
if(!$empty -or !$full -or $missing.Operand.Name -ne 'GetCurrentProcess'){throw 'Unexpected autostart fallback'}
$missing.OpCode=$op::Ldsfld;$missing.Operand=$empty.Operand
$missing.Next.OpCode=$op::Stloc_2;$missing.Next.Operand=$null
$il=$quoted.Body.GetILProcessor()
while($missing.Next.Next.OpCode.Code -notin 'Leave','Leave_S'){$il.Remove($missing.Next.Next)}
$il.InsertAfter($ins[6],$il.Create($op::Call,$full))

$asm.Write("$path.mc");$asm.Dispose();[IO.File]::Move("$path.mc",$path,$true)
