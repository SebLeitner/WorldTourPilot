# WorldTourPilot 0.5.0

Dein lokales Reisejournal für den Microsoft Flight Simulator 2020 unter Windows x64. Behalte alle Flüge, blättere durch Fotos und entdecke die nächste offene Etappe. Die Vorlage führt in 57 Flügen von München einmal um die Welt.

## Erster Start

1. Windows 10 ab Build 19041 oder Windows 11 verwenden. ZIP vollständig entpacken. Das vorgebaute Paket enthält die .NET-Laufzeit. Für den Quellcode zuerst das [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) installieren.
2. Für Live-Flüge die **native x64 SimConnect.dll** aus dem MSFS-2020-SDK verwenden. Der Installer sucht unter dem SDK-Umgebungswert MSFS_SDK und C:\MSFS SDK. Alternativ den Pfad angeben. Die Microsoft-Bibliothek ist nicht mitgeliefert. Im MSFS lässt sich das SDK über den Entwicklermodus beziehen.
3. Im entpackten Verzeichnis PowerShell öffnen und ausführen.

```powershell
.\setup.ps1 -AutoStart
```

Alternativ mit selbst gewähltem Datenpfad und DLL. Für eine vorhandene Reise den bisherigen Datenordner beibehalten oder zuvor vollständig bei beendeter App umziehen.

```powershell
.\setup.ps1 -SimConnect 'C:\MSFS SDK\SimConnect SDK\lib\SimConnect.dll' -DataDir 'D:\Flugreisen' -AutoStart
```

Ohne Autostart den Schalter weglassen. Zum Entfernen der Autostart-Verknüpfung im Windows-Ordner shell:startup den WorldTourPilot-Link löschen. Die Installation liegt unter %LOCALAPPDATA%\WorldTourPilot. Für den portablen Betrieb WorldTourPilot.exe direkt neben der nativen DLL ausführen. Beim Update das Programm über das Tray beenden und das neue Setup starten.

4. Beim ersten Start öffnet sich die Übersicht. Danach genügt ein Doppelklick im Tray. Standardadresse [127.0.0.1:18766](http://127.0.0.1:18766). Ist der Port belegt, sucht das Programm den nächsten freien. Die tatsächliche Adresse steht im Tray und im lokalen Log.
5. Optional unter Einstellungen die numerische SimBrief Pilot ID eintragen. Im [SimBrief-Konto](https://dispatch.simbrief.com/account) findest du sie. Vor dem Start einen neuen Flugplan generieren. Beim Planungslink Start, Ziel und A20N prüfen. Kein Login im Journal nötig.

## Unterwegs

Das Programm wartet im Tray, versucht alle fünf Sekunden eine Verbindung und liest etwa einmal pro Sekunde SimConnect-Daten. Ein Flug zählt erst nach drei Beobachtungen in der Luft und mehr als 15 ft über Grund. Ein Datenbankstand wird im Flug alle fünf Beobachtungen gespeichert. Geschätzte Zeiten basieren auf aktiver Echtzeit, auch bei Zeitbeschleunigung. Die Route wird ungefähr alle fünf Sekunden gespeichert. Pausen werden übersprungen.

Nach acht Bodensamples und weniger als 30 kt wird die Ankunft verbucht. Eine kurze Bodenberührung lässt den Flug offen. Änderungen der Kamerasicht, Start, Reiseflug, Anflug, Landung und markierte Orte können Fotos auslösen. Strg + Alt + F12 markiert ein zusätzliches Foto als Favorit. WorldTourPilot wechselt die Kamera nie selbst. Halte das MSFS-Hauptfenster sichtbar. Bei mehreren Simulatorfenstern die Bildquelle vor dem ersten langen Flug prüfen. Screenshots können eingeblendete Inhalte enthalten. Unter Einstellungen lassen sich Aufnahmen ganz deaktivieren.

Das Journal gleicht tatsächlichen Abflug und Ankunft mit jeder Reise ab. Wiederholungen bleiben im Flugbuch. Die erste offene Etappe erscheint im Dashboard und im Tray. Gleiche Start- und Zielorte können auch einen Trainingsflug der Reise zuordnen. Über die Flugdetailseite lässt sich diese Zuordnung lösen. Bei Bedarf in der Etappe den richtigen Flug nachträglich auswählen. Abbruch, unklare Position und größere Positionssprünge führen zu Unterbrochen oder Prüfen. Die App öffnet keine Rückfragen während des Flugs.

Die Flughafenkennung ist eine Schätzung über den nächsten Platz innerhalb von sechs Seemeilen. Bei nahen Nachbarplätzen, nicht erkannten Abstürzen, Teleports oder Verbindungsabbrüchen kann eine Korrektur nötig sein. Bei einem Neustart wird ein vorher offener Flug als unterbrochen erhalten. Es gibt keine automatische Zusammenführung. SimBrief wird über den [letzten OFP](https://developers.navigraph.com/docs/simbrief/fetching-ofp-data) ergänzt. Ein passender Plan wird nach der Landung als JSON archiviert. Bei mehreren Plänen für dieselbe Strecke ist die Zuordnung nicht eindeutig.

## Die Reise gestalten

- **Reisen** erlaubt mehrere Touren, Aktivierung, Sortierung und Änderung per ICAO-Paaren. Exportiere die Vorlage und importiere sie als Kopie, um alternative Wege zu planen. Beispiel für Bhutan ohne Paro ist VNKT VEGT. Australien nach Neuseeland geht auch über YSSY NZCH und NZCH NZWN. Die Datei Tours/Original.json enthält die unveränderte Vorlage.
- **Reiseführer** enthält ein Fotomotiv pro Vorlagenetappe. Monate und Blickrichtungen sind Anregungen. Die Seite wird aus der direkten Verbindung grob geschätzt. Hinweise erscheinen innerhalb von 35 NM. Für freie Touren lassen sich POIs über die JSON-Vorlage eintragen. Standorte sind Näherungen. Szenerie- und Suchlinks sind optional. Version, Preis und Kompatibilität beim Anbieter prüfen. Vor Gebirgsflügen insbesondere Paro und Queenstown im Simulator passende Verfahren vorab prüfen. Keine Navigationsunterlage.
- **Karte** zeigt die Übersicht lokal. Erst auf Anforderung lädt Leaflet Online-Kartenkacheln von OpenStreetMap. Deren Betreiber erhält dabei Verbindungsdaten und den Kartenausschnitt. Der Flughafenindex basiert auf OurAirports und wird bei fehlender Datei einmal heruntergeladen. Ohne Index stehen die mitgelieferten Flughäfen zur Verfügung.
- **Fotobuch** zeigt die aktive Reise mit bis zu vier Aufnahmen pro Flug. Titelbild, Favoriten und Außenansichten haben Vorrang. Der Druckdialog bietet unter Windows „Als PDF speichern“. Für farbige Karten den Hintergrunddruck aktivieren. Offline-HTML enthält die ausgewählten Bilder und Karten direkt. Große Bücher brauchen entsprechend Browser-RAM. Das Archiv ist ein Lesebuch. Alle Originale bleiben im Datenordner.
- **Netzwerk** ist anfangs ausgeschaltet. Für iPad oder PanelPilot im vertrauenswürdigen Heimnetz aktivieren und neu starten. Den angezeigten Zugangscode am zweiten Gerät eingeben. Der Code wechselt bei jedem Programmstart. HTTP ist unverschlüsselt, kein Portforwarding einrichten. Zugriff ermöglicht auch Bearbeiten. Firewall bei Bedarf nur im privaten Netz freigeben.

## Datensicherung

Standard unter Dokumente/WorldTourPilot oder im benutzerspezifischen Verzeichnis WORLDTOURPILOT_DATA. Database/journal.db enthält die SQLite-Daten, Photos die Originale, Thumbnails die Vorschauen, FlightPlans die Pläne und Tours die Vorlagen. Logs enthält lokale Diagnosemeldungen. Dateien aus dem Browser landen im gewählten Downloadordner. Die App hält bis zu 30 tägliche lokale Datenbanksicherungen vor. Bei Platzmangel insbesondere ältere Fotos und abgebrochene Vorbereitungen prüfen. Es gibt keine automatische Foto-Löschung.

Für eine vollständige Sicherung inklusive persönlicher Daten die App beenden und ein anderes Laufwerk verwenden.

```powershell
.\backup.ps1 -Destination 'E:\Reisesicherung'
```

Zur Wiederherstellung das ZIP bei beendeter Anwendung in einen leeren Datenordner entpacken und diesen mit -DataDir auswählen. Zum Wiederherstellen eines einzelnen Datenbankstands vorher die aktuelle Datei sichern und die gewählte Sicherung nach Database/journal.db kopieren. Ein lokales Datenbankbackup allein sichert keine Fotos.

## Entwicklung

```powershell
.\build.ps1
.\start.ps1
```

build.ps1 lädt Leaflet 1.9.4 mit SHA-256-Prüfung, führt die Ereignistests aus, veröffentlicht das eigenständige Windows-Paket in bin/win-package und holt die öffentliche Flughafenliste. Für eine isolierte Prüfung der Logik unter Linux, macOS oder Windows genügt das .NET 10 SDK.

```sh
dotnet run -p:Replay=true -- --test
```

Die Tests simulieren Positionsdaten. Sie prüfen keine reale MSFS-Verbindung, Windows-Aufnahme oder Live-SimBrief-Anmeldung. Zum Praxistest zunächst einen kurzen Flug mit Außenansicht, Pause und Landung durchführen, danach Strecke, Fotoquelle und Flugstatus kontrollieren. Diese Vorabversion dient ausschließlich der Flugsimulation.
