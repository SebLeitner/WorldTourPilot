param([string]$SimConnect,[switch]$AutoStart,[string]$DataDir)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if(!(Test-Path ./WorldTourPilot.exe)){
 if(!(Test-Path ./bin/win-package/WorldTourPilot.exe)){& ./build.ps1}
 Set-Location ./bin/win-package
}
if(Get-Process WorldTourPilot -ErrorAction SilentlyContinue){throw 'Bitte WorldTourPilot im Tray beenden.'}
$target=Join-Path $env:LOCALAPPDATA 'WorldTourPilot'
New-Item $target -ItemType Directory -Force | Out-Null
if((Get-Location).Path -ne $target){Copy-Item ./* -Destination $target -Recurse -Force}
if(!$SimConnect){
 foreach($sdk in @($env:MSFS_SDK,'C:\MSFS SDK')){
  if(!$sdk){continue}
  $candidate=Join-Path $sdk 'SimConnect SDK\lib\SimConnect.dll'
  if(Test-Path $candidate){$SimConnect=$candidate;break}
 }
}
if($SimConnect){Copy-Item -LiteralPath $SimConnect -Destination "$target\SimConnect.dll" -Force}
if(!(Test-Path "$target\SimConnect.dll")){Write-Warning 'Fuer Live-Fluege die native MSFS 2020 SDK SimConnect.dll nachinstallieren. Siehe README.'}
if($DataDir){
 $dir=(New-Item $DataDir -ItemType Directory -Force).FullName
 [Environment]::SetEnvironmentVariable('WORLDTOURPILOT_DATA',$dir,'User')
 $env:WORLDTOURPILOT_DATA=$dir
}
$shell=New-Object -ComObject WScript.Shell
function New-WorldTourLink([string]$folder){
 $link=$shell.CreateShortcut((Join-Path $folder 'WorldTourPilot.lnk'))
 if($folder -eq [Environment]::GetFolderPath('Startup')){$link.Arguments='--tray'}
 $link.TargetPath="$target\WorldTourPilot.exe"
 $link.IconLocation="$target\wwwroot\WorldTourPilot.ico,0"
 $link.WorkingDirectory=$target
 $link.Save()
}
New-WorldTourLink ([Environment]::GetFolderPath('Programs'))
if($AutoStart -or (Test-Path (Join-Path ([Environment]::GetFolderPath('Startup')) 'WorldTourPilot.lnk'))){New-WorldTourLink ([Environment]::GetFolderPath('Startup'))}
Start-Process "$target\WorldTourPilot.exe" -WorkingDirectory $target
