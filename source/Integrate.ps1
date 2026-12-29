$asm=[Mono.Cecil.ModuleDefinition]::ReadModule("$m\Assembly-CSharp.dll")
$helper=[Mono.Cecil.ModuleDefinition]::ReadModule("$m\ChaosMusic.dll")
. "$root\MusicHooks.ps1"
$pose=[Mono.Cecil.ModuleDefinition]::ReadModule("$m\ChaosPose.dll")
$form=[Mono.Cecil.ModuleDefinition]::ReadModule("$m\ChaosForms.dll")
$chat=[Mono.Cecil.ModuleDefinition]::ReadModule("$m\ChaosChatClear.dll")
function Get-Hook($module,$name,$target){$asm.ImportReference(($module.GetType($name).Methods|Where-Object Name -eq $target))}
$op=[Mono.Cecil.Cil.OpCodes]
$win=$asm.GetType('AvatarWindowHandler')
$fn=$win.Methods|Where-Object Name -eq LateUpdate
$il=$fn.Body.GetILProcessor();$head=$fn.Body.Instructions[0]
foreach($call in @((Get-Hook $pose ChaosPose Frame),(Get-Hook $form ChaosForms Step))){
 $il.InsertBefore($head,$il.Create($op::Ldarg_0));$il.InsertBefore($head,$il.Create($op::Call,$call))
}
foreach($pair in @(@('GetSeatWorldCurrent','Seat'),@('GetAutoTargetZ','Depth'))){
 $fn=$win.Methods|Where-Object Name -eq $pair[0]
 $il=$fn.Body.GetILProcessor()
 foreach($ret in @($fn.Body.Instructions|Where-Object {$_.OpCode.Code -eq 'Ret'})){
  $il.InsertBefore($ret,$il.Create($op::Ldarg_0));$il.InsertBefore($ret,$il.Create($op::Call,(Get-Hook $pose ChaosPose $pair[1])))
 }
}
$tr=$asm.GetType("AvatarMouseTracking")
$eye=$tr.Methods|Where-Object Name -eq DoEye
$il=$eye.Body.GetILProcessor();$head=$eye.Body.Instructions[0]
foreach($n in 'animator','leftEyeDriver','rightEyeDriver'){
 $il.InsertBefore($head,$il.Create($op::Ldarg_0))
 $il.InsertBefore($head,$il.Create($op::Ldfld,($tr.Fields|Where-Object Name -eq $n)))
}
$il.InsertBefore($head,$il.Create($op::Call,(Get-Hook $pose ChaosPose PauseGlassEyes)))
$il.InsertBefore($head,$il.Create($op::Brfalse,$head));$il.InsertBefore($head,$il.Create($op::Ret))
$ch=$asm.GetType('LLMUnitySamples.ChatBot')
foreach($pair in @(@("LateUpdate","Tick"),@("OnDisable","Hide"))){
 $fn=$ch.Methods|Where-Object Name -eq $pair[0]
 $il=$fn.Body.GetILProcessor();$first=$fn.Body.Instructions[0]
 $il.InsertBefore($first,$il.Create($op::Ldarg_0));$il.InsertBefore($first,$il.Create($op::Call,(Get-Hook $chat ChaosChatClear $pair[1])))
}
# Use the same standard UI clipping for chat text and background. Separate gradient
# materials fade dark glyphs into white before the bubble itself fades out.
$startChat=$ch.Methods|Where-Object Name -eq Start
$loading=@($startChat.Body.Instructions|Where-Object {$_.OpCode.Code -eq 'Ldstr' -and $_.Operand -eq 'Loading...'})
if($loading.Count -ne 1){throw 'Chat loading placeholder'}
$loading[0].Operand='正在加载本地对话…'
$il=$startChat.Body.GetILProcessor();$head=$startChat.Body.Instructions[0]
$il.InsertBefore($head,$il.Create($op::Ldarg_0));$il.InsertBefore($head,$il.Create($op::Call,(Get-Hook $chat ChaosChatClear ApplyPalette)))
foreach($name in 'aiMaterial','playerMaterial','aiTextMaterial','playerTextMaterial'){
 $material=$ch.Fields|Where-Object Name -eq $name
 if($material.FieldType.FullName -ne 'UnityEngine.Material'){throw "Unknown bubble material $name"}
 $il.InsertBefore($head,$il.Create($op::Ldarg_0));$il.InsertBefore($head,$il.Create($op::Ldnull));$il.InsertBefore($head,$il.Create($op::Stfld,$material))
}
$fn=$ch.Methods|Where-Object Name -eq onInputFieldSubmit
$call=$fn.Body.Instructions|Where-Object {$_.OpCode.Code -eq "Callvirt" -and $_.Operand.Name -eq 'Chat' -and $_.Operand.DeclaringType.Name -eq 'LLMCharacter'}
$call.OpCode=$op::Call;$call.Operand=Get-Hook $chat ChaosChatClear ChatWithRules
$call.Next.OpCode=$op::Call;$call.Next.Operand=Get-Hook $chat ChaosChatClear Observe
# Always release blockInput. Avoid re-selecting text or interrupting composition
# when a streamed reply finishes in the already focused chat field.
$allow=$ch.Methods|Where-Object Name -eq AllowInput
$unlock=@($allow.Body.Instructions|Where-Object {$_.OpCode.Code -eq 'Stfld' -and $_.Operand.Name -eq 'blockInput'})
$end=$allow.Body.Instructions[-1]
if($unlock.Count -ne 1 -or $unlock[0].Next.OpCode.Code -ne 'Ldarg_0' -or $end.OpCode.Code -ne 'Ret' -or $end.Previous.Operand.Name -ne 'ReActivateInputField'){throw 'AllowInput layout changed'}
$focus=$unlock[0].Next;$il=$allow.Body.GetILProcessor()
$il.InsertBefore($focus,$il.Create($op::Ldarg_0))
$il.InsertBefore($focus,$il.Create($op::Call,(Get-Hook $chat ChaosChatClear KeepFocusedDraft)))
$il.InsertBefore($focus,$il.Create($op::Brtrue,$end))
# Use the chat-specific field when the input bubble is created.
$inputCtor=$asm.GetType('LLMUnitySamples.InputBubble').Methods|Where-Object Name -eq CreateInputFieldObject
$token=@($inputCtor.Body.Instructions|Where-Object {$_.OpCode.Code -eq 'Ldtoken' -and $_.Operand.FullName -eq 'UnityEngine.UI.InputField'})
if($token.Count -ne 1){throw 'Chat input constructor changed'}
$token[0].Operand=$asm.ImportReference($chat.GetType('KaesiChatInput'))
foreach($name in 'SetText','CreateTextObject'){
 $method=$asm.GetType('LLMUnitySamples.Bubble').Methods|Where-Object Name -eq $name
 $setter=@($method.Body.Instructions|Where-Object {$_.Operand.FullName -eq 'System.Void UnityEngine.UI.Text::set_text(System.String)'})
 if($setter.Count -ne 1){throw "Chat text setter changed $name"}
 $il=$method.Body.GetILProcessor();$il.InsertBefore($setter[0],$il.Create($op::Call,(Get-Hook $chat KaesiChatInput Display)))
}
# For this subclass only, pass the UTF-16 halves from text composition to its
# virtual Append(char) before the legacy font check would drop them.
$ui=[Mono.Cecil.ModuleDefinition]::ReadModule("$m\UnityEngine.UI.dll")
$valid=$ui.GetType('UnityEngine.UI.InputField').Methods|Where-Object Name -eq IsValidChar
if($valid.IsStatic -or $valid.Parameters.Count -ne 1 -or $valid.Parameters[0].ParameterType.Name -ne 'Char'){throw 'Input validation changed'}
$il=$valid.Body.GetILProcessor();$old=$valid.Body.Instructions[0]
$il.InsertBefore($old,$il.Create($op::Ldarg_0))
$il.InsertBefore($old,$il.Create($op::Isinst,$ui.ImportReference($chat.GetType('KaesiChatInput'))))
$il.InsertBefore($old,$il.Create($op::Brfalse,$old))
$il.InsertBefore($old,$il.Create($op::Ldarg_1))
$il.InsertBefore($old,$il.Create($op::Call,$ui.ImportReference(($chat.GetType('KaesiChatInput').Methods|Where-Object Name -eq NeedsAlias))))
$il.InsertBefore($old,$il.Create($op::Brfalse,$old));$il.InsertBefore($old,$il.Create($op::Ldc_I4_1));$il.InsertBefore($old,$il.Create($op::Ret))
$ui.Write("$m\chat-field.tmp");$ui.Dispose();[IO.File]::Move("$m\chat-field.tmp","$m\UnityEngine.UI.dll",$true)
$asm.Write("$m\assembly.tmp");$asm.Dispose();$helper.Dispose();$pose.Dispose();$chat.Dispose();$form.Dispose()
[IO.File]::Move("$m\assembly.tmp","$m\Assembly-CSharp.dll",$true)
$lib='undream.llmunity.Runtime.dll'
$lm=[Mono.Cecil.ModuleDefinition]::ReadModule("$m\$lib")
$loader=$lm.GetType("LLMUnity.LibraryLoader").NestedTypes|Where-Object Name -eq Win32
$pin=($loader.Methods|Where-Object Name -eq LoadLibrary).PInvokeInfo
$pin.IsCharSetUnicode=$true;$pin.EntryPoint='LoadLibraryW';$pin.IsNoMangle=$true
$ty=$lm.GetType('LLMUnity.LLMCharacter');$awake=$ty.Methods|Where-Object Name -eq Awake
$il=$awake.Body.GetILProcessor();$head=$awake.Body.Instructions[0]
foreach($pair in @(@('playerName','user'),@('AIName','assistant'),@('save','ChaosQ24'))){
 $field=$ty.Fields|Where-Object Name -eq $pair[0]
 $il.InsertBefore($head,$il.Create($op::Ldarg_0))
 $il.InsertBefore($head,$il.Create($op::Ldstr,[string]$pair[1]))
 $il.InsertBefore($head,$il.Create($op::Stfld,$field))
}
$lm.Write("$m\llm.tmp");$lm.Dispose()
[IO.File]::Move("$m\llm.tmp","$m\$lib",$true)
