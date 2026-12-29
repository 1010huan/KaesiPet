param([Parameter(Mandatory=$true)][string]$Managed)
# X3.3.0 Hotfix 1, after Integrate.ps1 and ReleasePatch.ps1. The build loads Mono.Cecil.
$ErrorActionPreference = 'Stop'
$op = [Mono.Cecil.Cil.OpCodes]
$path = Join-Path $Managed 'undream.llmunity.Runtime.dll'
$module = [Mono.Cecil.ModuleDefinition]::ReadModule($path)
$tmp = "$path.$([Guid]::NewGuid().ToString('N')).tmp"
try {
    $character = $module.GetType('LLMUnity.LLMCharacter')
    $awake = $character.Methods | Where-Object Name -eq 'Awake'
    $il = $awake.Body.GetILProcessor()
    $entry = $awake.Body.Instructions[0]
    # InitHistory is called by Awake. Turn off local slot saves/restores BEFORE it.
    # Keep the engine's JSON save slot and the in-memory prompt cache intact.
    foreach ($name in 'saveCache','debugPrompt') {
        $field = $character.Fields | Where-Object Name -eq $name
        if ($field.FieldType.FullName -ne 'System.Boolean') { throw "Unknown LLM flag $name" }
        $il.InsertBefore($entry, $il.Create($op::Ldarg_0))
        $il.InsertBefore($entry, $il.Create($op::Ldc_I4_0))
        $il.InsertBefore($entry, $il.Create($op::Stfld, $field))
    }

    # Keep the initial role card and its auto-creation, but log only a status message.
    $start = $character.Methods | Where-Object Name -eq 'Start'
    $prefix = $start.Body.Instructions | Where-Object { $_.OpCode.Code -eq 'Ldstr' -and $_.Operand -eq '[LLM] Character prompt loaded: ' }
    if (!$prefix -or $prefix.Next.OpCode.Code -ne 'Ldloc_1') { throw 'Unexpected prompt status' }
    $prefix.Operand = '[LLM] Character prompt loaded.'
    $cursor = $prefix.Next
    for ($n=0; $n -lt 9; $n++) {
        if ($n -eq 8 -and $cursor.Operand.Name -ne 'Concat') { throw 'Unexpected prompt preview' }
        $cursor.OpCode = $op::Nop
        $cursor.Operand = $null
        $cursor = $cursor.Next
    }
    if ($cursor.Operand.FullName -ne 'System.Void UnityEngine.Debug::Log(System.Object)') { throw 'Expected prompt status log' }

    # Both paths can print the complete conversation, including system instructions.
    # Consume only the argument to Log. Leave the actual request and error handling alone.
    foreach ($name in 'GenerateRequest','ChatRequestToJson') {
        $method = $character.Methods | Where-Object Name -eq $name
        $logs = @($method.Body.Instructions | Where-Object {
            $_.OpCode.Code -eq 'Call' -and $_.Operand.FullName -in @(
                'System.Void LLMUnity.LLMUnitySetup::Log(System.String)',
                'System.Void UnityEngine.Debug::Log(System.Object)')
        })
        if ($logs.Count -ne 1) { throw "Unexpected request logger in $name" }
        $logs[0].OpCode = $op::Pop
        $logs[0].Operand = $null
    }

    # Pass a separate context to the model, without rewriting the saved history.
    $compose = ($character.NestedTypes | Where-Object Name -like '<PromptWithQuery>d__*').Methods | Where-Object Name -eq MoveNext
    $compute = $compose.Body.Instructions | Where-Object { $_.Operand.Name -eq 'ComputePrompt' }
    $history = $compute.Previous.Previous.Previous.Previous.Previous.Previous
    if ($history.Operand.Name -ne 'chat' -or $history.OpCode.Code -ne 'Ldfld') { throw 'Unexpected prompt context' }
    $rules = [Mono.Cecil.ModuleDefinition]::ReadModule((Join-Path $Managed 'ChaosChatClear.dll'))
    try {
        $context = $rules.GetType('ChaosChatClear').Methods | Where-Object Name -eq 'InferenceContext'
        $il = $compose.Body.GetILProcessor()
        $il.InsertAfter($history, $il.Create($op::Call, $module.ImportReference($context)))
    } finally { $rules.Dispose() }

    # Remove only the three List.Add calls for the omitted desktop GPU binaries.
    # The existing GPU enable switch, Vulkan loader and CPU feature probes stay active.
    $arch = $module.GetType('LLMUnity.LLMLib').Methods | Where-Object Name -eq 'PossibleArchitectures'
    foreach ($name in 'cuda-cu12.2.0-full','cuda-cu12.2.0','hip') {
        $literal = $arch.Body.Instructions | Where-Object { $_.OpCode.Code -eq 'Ldstr' -and $_.Operand -eq $name }
        if (!$literal -or $literal.Previous.OpCode.Code -ne 'Ldloc_0' -or $literal.Next.Operand.Name -ne 'Add') {
            throw "Unexpected architecture selector for $name"
        }
        foreach ($i in $literal.Previous,$literal,$literal.Next) {
            $i.OpCode = $op::Nop
            $i.Operand = $null
        }
    }
    $module.Write($tmp)
} finally {
    $module.Dispose()
}
[IO.File]::Move($tmp, $path, $true)
