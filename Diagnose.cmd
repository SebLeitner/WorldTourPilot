@echo off
setlocal
title WorldTourPilot 0.7.1 - Startdiagnose
cd /d "%~dp0"
echo WorldTourPilot 0.7.1 - Startdiagnose
echo Bitte dieses Fenster offen lassen.
if not exist "WorldTourPilot.exe" (
  echo WorldTourPilot.exe fehlt. Bitte das komplette ZIP entpacken.
  pause
  exit /b 1
)
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $out=Join-Path $env:TEMP ('WorldTourPilot-Diagnose-'+(Get-Date -Format yyyyMMdd-HHmmss)+'.txt'); $start=Get-Date; $log=Join-Path $env:LOCALAPPDATA 'WorldTourPilot\Logs\startup.log'; $before=Get-Process WorldTourPilot -ErrorAction SilentlyContinue; $msg=@('WorldTourPilot 0.7.1',('Start: '+$start),('Ordner: '+$PWD),('Vorher aktiv: '+@($before).Count)); try { $p=Start-Process -FilePath (Join-Path $PWD 'WorldTourPilot.exe') -WorkingDirectory $PWD -PassThru; if($p.WaitForExit(8000)){$msg+=('Exitcode: '+$p.ExitCode); Start-Sleep 2}else{$msg+=('Prozess aktiv, PID '+$p.Id)} } catch {$msg+=$_.Exception.Message}; $msg+=@(Get-Process WorldTourPilot -ErrorAction SilentlyContinue | ForEach-Object {'Aktiv: '+$_.Id+' '+$_.Path}); if(Test-Path $log){$msg+=@(Get-Content -Encoding UTF8 $log -Tail 24)}; try{$msg+=@(Get-WinEvent -FilterHashtable @{LogName='Application';StartTime=$start;Level=2} -ErrorAction SilentlyContinue | Where-Object {$_.Message -match 'WorldTourPilot'} | Select-Object -First 2 -ExpandProperty Message)}catch{}; $msg | Set-Content -Encoding UTF8 $out; $msg; Write-Host ('Bericht: '+$out); Start-Process notepad.exe -ArgumentList ([string][char]34+$out+[char]34)"
pause
