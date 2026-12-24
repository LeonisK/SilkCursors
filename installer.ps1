# Build self-contained per-user MSI using Windows Installer, without downloaded tools.
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$work=Join-Path $PSScriptRoot ('build\msi-'+[Guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $work | Out-Null
$pkg='圣巢指针-1.2.1.msi'
Copy-Item -LiteralPath 'release\圣巢指针.exe' -Destination "$work\main.exe"
Copy-Item -LiteralPath 'release\使用说明.txt' -Destination "$work\help.txt"
Copy-Item -LiteralPath 'release\悬停试用.html' -Destination "$work\demo.html"
Copy-Item -LiteralPath 'build\main.ico' -Destination "$work\main.ico"
Push-Location -LiteralPath $work
try{
@"
.OPTION EXPLICIT
.Set CabinetNameTemplate=Silk.cab
.Set DiskDirectoryTemplate=.
.Set Cabinet=on
.Set Compress=on
.Set CompressionType=MSZIP
.Set MaxDiskSize=0
.Set MaxCabinetSize=0
.Set UniqueFiles=ON
main.exe AppFile
help.txt HelpFile
demo.html DemoFile
"@ | Set-Content -LiteralPath 'silk.ddf' -Encoding ascii
& "$env:SystemRoot\System32\makecab.exe" /V1 /F silk.ddf | Out-Null
if($LASTEXITCODE -or !(Test-Path -LiteralPath '.\Silk.cab')){throw "makecab failed"}
}finally{Pop-Location}
function Invoke-MsiMember($target,[string]$method,[object[]]$parameters=@(),[string]$flags='InvokeMethod'){
  try{ $target.GetType().InvokeMember($method,$flags,$null,$target,$parameters) }
  catch{
    Write-Host "MSI call failed at $method / $parameters"
    $rec=$engine.GetType().InvokeMember('LastErrorRecord','GetProperty',$null,$engine,$null)
    if($rec){Write-Host ($rec.GetType().InvokeMember('FormatText','InvokeMethod',$null,$rec,$null))}
    throw
  }
}
$engine=New-Object -ComObject WindowsInstaller.Installer
$db=Invoke-MsiMember $engine OpenDatabase @("$work\package.msi",3)
$gb=[Text.Encoding]::GetEncoding(936)
function Add-MsiStream($table,$name,$file){
   $sql='INSERT INTO ' + [char]96 + $table+[char]96 + ' ('+[char]96+'Name'+[char]96+','+[char]96+'Data'+[char]96+') VALUES (?, ?)'
   $view=Invoke-MsiMember $db OpenView @($sql)
   $record=Invoke-MsiMember $engine CreateRecord @(2)
   Invoke-MsiMember $record StringData @(1,$name) SetProperty
   Invoke-MsiMember $record SetStream @(2,"$work\$file")
   Invoke-MsiMember $view Execute @([object]$record)
   Invoke-MsiMember $view Close
}
[IO.File]::WriteAllBytes("$work\code.idt",[Text.Encoding]::ASCII.GetBytes(([Environment]::NewLine)*2+"936"+[char]9+"_ForceCodepage"+[Environment]::NewLine+[char]0))
Invoke-MsiMember $db Import @([string]$work,'code.idt')
$tables=Get-Content 'src\msi-tables.txt' -Raw
foreach($part in 'main.exe','help.txt','demo.html'){$tables=$tables.Replace("@$part@",[string](Get-Item "$work\$part").Length)}
foreach($t in ($tables.Trim() -split '\r?\n\r?\n')){
   $rows=$t -split '\r?\n';$name=$rows[2].Split('|')[0]
   for($i=3;$i -lt $rows.Count;$i++){if($rows[$i].Split('|').Count -ne $rows[0].Split('|').Count){throw "$name - invalid field count $($rows[$i])"}}
   $lines=($rows -join [Environment]::NewLine).Replace([char]'|',[char]9).Replace('~!', '|')+[Environment]::NewLine
   [IO.File]::WriteAllText("$work\$name.idt",$lines,$gb)
   Invoke-MsiMember $db Import @([string]$work,"$name.idt")
}
Add-MsiStream Icon Silk.ico main.ico
Add-MsiStream _Streams Silk.cab Silk.cab
$summary=Invoke-MsiMember $db SummaryInformation @(20) GetProperty
$fields=@{1=936;2='Installation Database';3='Silk Cursors';4='Silk Cursors';5='Installer, cursors';7='Intel;2052';9=([guid]::NewGuid().ToString('B').ToUpperInvariant());14=500;15=10;18='Windows Installer';19=2}
foreach($key in $fields.Keys){Invoke-MsiMember $summary Property @($key,$fields[$key]) SetProperty}
Invoke-MsiMember $summary Persist
Invoke-MsiMember $db Commit
[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($summary)
[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($db)
Copy-Item -LiteralPath "$work\package.msi" -Destination $pkg -Force
Get-FileHash -LiteralPath $pkg | Format-List Hash,Path
