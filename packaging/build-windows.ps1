param([string]$PayloadPath)
$ErrorActionPreference='Stop'
$repoRoot=Split-Path -Parent $PSScriptRoot
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(-not(Test-Path -LiteralPath $compiler)){throw 'Missing .NET Framework C# compiler.'}
& $compiler /nologo /target:winexe /platform:x64 /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll ('/out:'+(Join-Path $repoRoot '款研.exe')) (Join-Path $PSScriptRoot 'KuanyanLauncher.cs')
if($LASTEXITCODE -ne 0){throw 'Launcher compilation failed.'}
Copy-Item -LiteralPath (Join-Path $repoRoot '款研.exe') -Destination (Join-Path $repoRoot '退出款研.exe') -Force
& node (Join-Path $repoRoot 'tool\build.mjs')
if($LASTEXITCODE -ne 0){throw 'Application build failed.'}
if($PayloadPath){
 $payload=(Resolve-Path -LiteralPath $PayloadPath).Path
 $release=Join-Path $repoRoot 'releases\latest'
 New-Item -ItemType Directory -Path $release -Force | Out-Null
 $source=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Installer.cs')).Replace('PAYLOAD_SHA256',(Get-FileHash -LiteralPath $payload -Algorithm SHA256).Hash.ToLowerInvariant())
 $generated=Join-Path $release 'Installer.generated.cs'
 [IO.File]::WriteAllText($generated,$source,[Text.UTF8Encoding]::new($true))
 & $compiler /nologo /target:winexe /platform:x64 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll ('/out:'+(Join-Path $release '安装款研.exe')) $generated
 if($LASTEXITCODE -ne 0){throw 'Installer compilation failed.'}
 $destination=Join-Path $release 'Kuanyan-data.tar'
 if(-not [String]::Equals($payload,$destination,[StringComparison]::OrdinalIgnoreCase)){Copy-Item -LiteralPath $payload -Destination $destination -Force}
 Copy-Item -LiteralPath (Join-Path $repoRoot '使用说明.txt') -Destination (Join-Path $release '安装说明.txt') -Force
 Write-Host "Installer files: $release"
}
