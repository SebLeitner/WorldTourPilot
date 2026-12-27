param([string]$SimConnect)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
foreach($ext in 'css','js'){
 $hash=if($ext -eq 'css'){'a7837102824184820dfa198d1ebcd109ff6d0ff9a2672a074b9a1b4d147d04c6'}else{'db49d009c841f5ca34a888c96511ae936fd9f5533e90d8b2c4d57596f4e5641a'}
 $file="wwwroot/leaflet.$ext"
 if(!(Test-Path $file)){Invoke-WebRequest -UseBasicParsing -Uri "https://unpkg.com/leaflet@1.9.4/dist/leaflet.$ext" -OutFile $file}
 if((Get-FileHash $file -Algorithm SHA256).Hash -ne $hash){throw 'Leaflet hash mismatch'}
}
dotnet run -p:Replay=true -- --test
if($LASTEXITCODE){throw 'Replay failed'}
dotnet publish -c Release -r win-x64 --self-contained true -o bin/win-package
if($LASTEXITCODE){throw 'Build failed'}
Copy-Item Diagnose.cmd,setup.ps1,start.ps1,backup.ps1,README.md,NOTICE.txt bin/win-package -Force
if($SimConnect){Copy-Item -LiteralPath $SimConnect -Destination bin/win-package/SimConnect.dll}
if(!(Test-Path bin/win-package/airports.csv)){
 try{Invoke-WebRequest -UseBasicParsing -Uri 'https://davidmegginson.github.io/ourairports-data/airports.csv' -OutFile bin/win-package/airports.csv}
 catch{Write-Warning 'Airport index will be downloaded on first launch.'}
}
