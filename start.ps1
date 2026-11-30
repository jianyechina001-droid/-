$ErrorActionPreference='Stop'
$appRoot=$PSScriptRoot
$localPort=4175
if($env:KUANYAN_PORT){$localPort=[int]$env:KUANYAN_PORT}
$dataRoot=Join-Path $appRoot '.local-data'
New-Item -ItemType Directory -Path $dataRoot -Force | Out-Null
function Get-LocalInfo {
 $request=[Net.WebRequest]::Create("http://127.0.0.1:$localPort/api/portable-info")
 $request.Proxy=$null;$request.Timeout=1500
 $response=$request.GetResponse()
 try{$reader=New-Object IO.StreamReader($response.GetResponseStream());try{$reader.ReadToEnd()|ConvertFrom-Json}finally{$reader.Dispose()}}finally{$response.Dispose()}
}
try{
 $nodeExe=Join-Path $appRoot '.ai-runtime\node\node.exe'
 if(-not(Test-Path -LiteralPath $nodeExe)){throw 'Missing Node runtime; reinstall the complete package.'}
 $ready=$false
 try{$info=Get-LocalInfo;if($info.app -eq 'kuanyan-portable-v1' -and $info.installationPath -eq $appRoot){$ready=$true}else{throw 'A different installation is using this port.'}}catch [System.Net.WebException]{}
 if(-not $ready){
  $process=Start-Process -FilePath $nodeExe -ArgumentList ('"'+(Join-Path $appRoot 'tool\local.mjs')+'"') -WorkingDirectory $appRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $dataRoot 'server.stdout.log') -RedirectStandardError (Join-Path $dataRoot 'server.stderr.log') -PassThru
  $process.Id|Set-Content (Join-Path $dataRoot 'server.pid')
  for($attempt=0;$attempt -lt 90;$attempt++){Start-Sleep -Milliseconds 500;try{$info=Get-LocalInfo;if($info.installationPath -eq $appRoot){$ready=$true;break}}catch [System.Net.WebException]{};if($process.HasExited){break}}
 }
 if(-not $ready){throw 'Cannot start Kuanyan; see .local-data/server.stderr.log.'}
 if(-not $env:KUANYAN_NO_BROWSER){Start-Process "http://127.0.0.1:$localPort/"}
}catch{$_|Out-String|Set-Content -LiteralPath (Join-Path $dataRoot 'startup-error.log') -Encoding UTF8;exit 1}
