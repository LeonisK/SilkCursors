param([string]$AtlasFolder)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$net="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
foreach($folder in 'build','release'){if(!(Test-Path $folder)){New-Item -ItemType Directory $folder | Out-Null}}
if($AtlasFolder){
    & "$net\csc.exe" /nologo /optimize+ /out:build\Pack.exe /r:System.IO.Compression.dll src\Pack.cs src\Common.cs
    if($LASTEXITCODE){throw 'Compiler error'}
    .\build\Pack.exe $AtlasFolder
    if($LASTEXITCODE){throw 'Failed to pack cursors'}
}
$refs=@("/nologo","/optimize+","/r:System.Drawing.dll","/r:System.IO.Compression.dll","/r:$net\WPF\WindowsBase.dll","/r:$net\WPF\PresentationCore.dll","/r:$net\WPF\PresentationFramework.dll","/r:System.Xaml.dll","/resource:build\pack.zip,pack.zip","/resource:build\small.zip,small.zip","/resource:build\medium.zip,medium.zip")
& "$net\csc.exe" @refs /define:QA /out:build\Check.exe src\Mock.cs src\Common.cs src\Theme.cs src\Check.cs
if($LASTEXITCODE){throw 'Test compiler error'}
.\build\Check.exe
if($LASTEXITCODE){throw 'Failed native validation'}
& "$net\csc.exe" @refs /target:winexe /win32icon:build\main.ico /out:release\圣巢指针.exe src\Common.cs src\Theme.cs src\App.cs
if($LASTEXITCODE){throw 'App compiler error'}
& "$net\csc.exe" @refs /out:build\Web.exe src\Common.cs src\Theme.cs src\Web.cs
if($LASTEXITCODE){throw 'Web compiler error'}
.\build\Web.exe
if($LASTEXITCODE){throw 'Web builder error'}
$preview = New-Object System.Diagnostics.ProcessStartInfo
$preview.FileName = (Resolve-Path 'release/圣巢指针.exe').Path
$preview.Arguments = '--preview'
$preview.UseShellExecute = $false
$proc = [Diagnostics.Process]::Start($preview)
$proc.WaitForExit()
if($proc.ExitCode){throw (Get-Content build\error.txt -Raw)}
Compress-Archive -LiteralPath 'release\圣巢指针.exe','release\悬停试用.html','release\使用说明.txt' -DestinationPath '圣巢指针-Windows.zip' -Force
& .\installer.ps1
