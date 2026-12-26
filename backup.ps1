param([Parameter(Mandatory=$true)][string]$Destination)
$ErrorActionPreference='Stop'
if(Get-Process WorldTourPilot -ErrorAction SilentlyContinue){throw 'Bitte WorldTourPilot im Tray beenden.'}
$dir=$env:WORLDTOURPILOT_DATA
if(!$dir){$dir=Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'WorldTourPilot'}
if(!(Test-Path "$dir\Database\journal.db")){throw 'Kein Journal gefunden'}
$dest=(New-Item $Destination -ItemType Directory -Force).FullName
if($dest.StartsWith((Get-Item $dir).FullName,[StringComparison]::OrdinalIgnoreCase)){throw 'Bitte einen separaten Zielordner verwenden'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=Join-Path $dest ("WorldTourPilot-"+(Get-Date -Format yyyyMMdd-HHmmss)+".zip")
[IO.Compression.ZipFile]::CreateFromDirectory($dir,$zip)
Write-Output $zip
