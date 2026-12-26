$ErrorActionPreference='Stop'
foreach($folder in @($PSScriptRoot,"$PSScriptRoot\bin\win-package","$env:LOCALAPPDATA\WorldTourPilot")){
 if(Test-Path "$folder\WorldTourPilot.exe"){Start-Process "$folder\WorldTourPilot.exe" -WorkingDirectory $folder;exit}
}
throw 'Bitte setup.ps1 ausfuehren.'
