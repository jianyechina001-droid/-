$ErrorActionPreference='Stop'
$appRoot=[IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\')
$node=Join-Path $appRoot '.ai-runtime\node\node.exe'
if(Test-Path -LiteralPath $node){& $node (Join-Path $appRoot 'tool\stop-browser.mjs')}
$allowed=@('node','python','ollama')
foreach($process in (Get-Process -Name $allowed -ErrorAction SilentlyContinue)){
 try{$exe=$process.Path;if($exe -and $exe.StartsWith($appRoot+'\',[StringComparison]::OrdinalIgnoreCase)){Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue}}catch{}
}
