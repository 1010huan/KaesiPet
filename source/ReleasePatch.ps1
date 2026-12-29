param([string]$Managed)
$ErrorActionPreference='Stop'
$op=[Mono.Cecil.Cil.OpCodes]
$a=[Mono.Cecil.ModuleDefinition]::ReadModule("$Managed\Assembly-CSharp.dll")
$ty=$a.GetType("AvatarFoodController")
$fn=$ty.Methods|Where-Object Name -eq ProbeAvatarNow
$old=$fn.Body.Instructions|Where-Object Offset -eq 0xdd
if($old.Operand.Name -ne 'op_Implicit'){throw 'Unexpected food hook'}
$valid=[Mono.Cecil.MethodDefinition]::new('IsLoadedRig', [Mono.Cecil.MethodAttributes]'Private,Static,HideBySig',$a.TypeSystem.Boolean)
$valid.Parameters.Add([Mono.Cecil.ParameterDefinition]::new(($ty.Fields|Where-Object Name -eq 'animator').FieldType))
$ty.Methods.Add($valid)
$il=$valid.Body.GetILProcessor()
$no=$il.Create($op::Ldc_I4_0)
$il.Emit($op::Ldarg_0);$il.Emit($op::Call,$old.Operand);$il.Emit($op::Brfalse_S,$no)
$il.Emit($op::Ldarg_0);$il.Emit($op::Callvirt,($a.GetMemberReferences()|Where-Object {$_.Name -eq 'get_isHuman' -and $_.DeclaringType.Name -eq 'Animator'}|Select-Object -First 1));$il.Emit($op::Ret)
$il.Append($no);$il.Emit($op::Ret)
$old.Operand=$valid
# Unity calls OnDisable when the component is first copied and while objects are torn down.
$exists=$valid.Body.Instructions[1].Operand
$hide=$a.GetType('AvatarHideHandler').Methods|Where-Object Name -eq SetHide
$head=$hide.Body.Instructions[0];$anim=$hide.Body.Instructions[1].Operand;$il=$hide.Body.GetILProcessor()
$il.InsertBefore($head,$il.Create($op::Ldarg_0));$il.InsertBefore($head,$il.Create($op::Ldfld,$anim))
$il.InsertBefore($head,$il.Create($op::Call,$exists));$il.InsertBefore($head,$il.Create($op::Brtrue_S,$head));$il.InsertBefore($head,$il.Create($op::Ret))
$quads=$a.GetType('AvatarWindowHandler').Methods|Where-Object Name -eq SetOtherQuadsActive
$target=$quads.Body.Instructions|Where-Object Offset -eq 0x15
$skip=$quads.Body.Instructions|Where-Object Offset -eq 0x2f
if($target.Operand.Name -ne 'get_activeSelf'){throw 'quad hook'}
$il=$quads.Body.GetILProcessor()
$il.InsertBefore($target,$il.Create($op::Dup));$il.InsertBefore($target,$il.Create($op::Call,$exists));$il.InsertBefore($target,$il.Create($op::Brtrue_S,$target));$il.InsertBefore($target,$il.Create($op::Pop));$il.InsertBefore($target,$il.Create($op::Br_S,$skip))
foreach($id in 'AvatarLibraryMenu','DeleteAIHistory','AISystemPromptBinder'){
 foreach($method in $a.GetType($id).Methods){
  foreach($i in $method.Body.Instructions){
   if($i.OpCode.Code -ne 'Ldstr'){continue}
   if($i.Operand -eq 'ZomeAI_prompt.txt'){$i.Operand='KaesiPet_Q2_prompt.txt'}
   elseif($i.Operand -eq 'ZomeAI'){$i.Operand='ChaosQ24'}
   elseif($i.Operand -in 'Zome','Yorshka'){$i.Operand=''}
  }
 }
}
$a.Write("$Managed\Assembly-CSharp.tmp");$a.Dispose()
[IO.File]::Move("$Managed\Assembly-CSharp.tmp","$Managed\Assembly-CSharp.dll", $true)
$lib='undream.llmunity.Runtime.dll'
$l=[Mono.Cecil.ModuleDefinition]::ReadModule("$Managed\$lib")
$fn=$l.GetType('LLMUnity.LLMCharacter').Methods|Where-Object Name -eq Start
if($fn.Body.Instructions[1].Operand -ne 'ZomeAI_prompt.txt'){throw 'Unexpected prompt hook'}
$fn.Body.Instructions[1].Operand='KaesiPet_Q2_prompt.txt'
$card=[IO.File]::ReadAllText((Join-Path (Split-Path $Managed -Parent) 'StreamingAssets\Kaesi_prompt.txt'))
if($card.Length -lt 200 -or $fn.Body.Instructions[5].Operand.Name -ne 'prompt'){throw 'Missing card'}
$fn.Body.Instructions[4].OpCode=$op::Nop
$fn.Body.Instructions[5].OpCode=$op::Ldstr
$fn.Body.Instructions[5].Operand=$card
$l.Write("$Managed\$lib.tmp");$l.Dispose()
[IO.File]::Move("$Managed\$lib.tmp","$Managed\$lib", $true)


