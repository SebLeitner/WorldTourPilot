# WorldTourPilot 0.7.1

Dein lokales Reisejournal für den Microsoft Flight Simulator 2020 unter Windows x64. Behalte alle Flüge, blättere durch Fotos und entdecke die nächste offene Etappe. Die Vorlage führt in 57 Flügen von München einmal um die Welt.

## Startdiagnose 0.7.1

Bei manuellem Start öffnet sich die Übersicht auch bei laufender Instanz. Der Windows-Autostart über setup.ps1 verwendet --tray. Bei Startproblemen im entpackten Ordner Diagnose.cmd öffnen. Der Bericht enthält lokale Pfade und Fehlertexte. Er bleibt auf dem PC. Das Startprotokoll liegt unter %LOCALAPPDATA%\WorldTourPilot\Logs\startup.log, ersatzweise unter %TEMP%\WorldTourPilot\Logs.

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

## SimBrief sofort aktualisieren

Unter „Freier Flug“ auf **SimBrief → Jetzt aktualisieren** klicken. Ohne laufenden Flug erscheint eine Vorschau. Am Boden und unterwegs übernimmt WorldTourPilot einen neuen passenden Plan sofort. Solange der Startplatz unbekannt ist, erscheint der Plan als Vorschau. Die erste Bodenposition vor dem Abheben und ein nachträglich geladener Flughafenindex lösen den Abgleich erneut aus. Fehlt der Platz im Index, können SimBrief-Koordinaten innerhalb von sechs Seemeilen die Bodenposition bestätigen. Beim Start des Programms mitten im Flug wird die Vorschau nicht als bestätigter Abflug gewertet. Bei einem Fehler bleibt der zuletzt übernommene Plan erhalten. Die automatische Abfrage am Boden bleibt aktiv. Die Übernahme aktualisiert das Journal und SkyView. Flugsimulator, MCDU und Tankinhalt bleiben unverändert.

## Flight Recorder · 0.7.0

Starte WorldTourPilot vor dem Rollen. Auf der Übersicht erscheint bei Bewegung **REC**. Die Aufnahme beginnt bei etwa 0,6 kt oder beim Einstieg in einen laufenden Flug. Erst ein bestätigter Flug wird im Flugbuch verknüpft. Bei der Ankunft nach dem Ausrollen beendet der Rekorder die Aufnahme unter 1 kt mit gesetzter Parkbremse oder nach etwa zwei Minuten Stillstand. Ein langer Halt beim Rollen kann die Aufnahme vorzeitig beenden. Im Flugbuch die Seite nach dem Parken neu öffnen.

Die Abtastung richtet sich nach der Simulatorzeit und der verfügbaren Bildrate. Ziel sind 20 Hz am Boden ab 40 kt und in der Luft unter 2.500 ft AGL, 1 Hz nach einer Minute ruhigen Reiseflugs über 5.000 ft AGL und sonst 5 Hz. Zu wenige Frames und Zeitbeschleunigung reduzieren die Auflösung. Der Ordner Recordings enthält pro Flug eine WTP1-Datei mit komprimierten Blöcken von etwa fünf Sekunden. Bei Abbruch können die letzten Sekunden fehlen. Die täglichen SQLite-Sicherungen enthalten nur das Journal. backup.ps1 sichert auch den gesamten Ordner Recordings. Beim Löschen einer Aufnahme bleiben bereits exportierte CSV-Dateien und ältere Backups erhalten.

Im Flugbuch einen neuen Flug öffnen. Messreihe auswählen und mit dem Schieberegler oder einer Ereignismarke zur gewünschten Stelle springen. Die Marken sind Schätzungen. Der Bericht nimmt die letzte Bodenberührung, die Vertikalgeschwindigkeit unmittelbar davor und die höchste gemessene G-Kraft der ersten Sekunde. Die Ausrollstrecke endet unter 30 kt. Wenn Bahnkoordinaten, Flugzeugposition und Richtung zusammenpassen, wird die Entfernung entlang der Bahn ab der versetzten Schwelle geschätzt. Die lokale OurAirports-Tabelle deckt nur einen Teil der Bahnen ab. Nur für die Simulation.

### Kurztest mit Sky Dolly unter Windows

1. Einen kurzen Testflug mit dem A32NX einschließlich Start, Landung und Parkbremse machen. REC prüfen. Die Aufzeichnung läuft ohne Sky Dolly.
2. Im Flugbuch den Testflug öffnen und den Landebericht prüfen. „Landung“ wählen. Der Export enthält bis zu fünf Minuten vorher und zwei Minuten danach. „Start“ enthält bis zu 90 Sekunden vorher und drei Minuten danach.
3. Für den optionalen Startknopf Sky Dolly so entpacken, dass die Datei unter `%USERPROFILE%\Tools\SkyDolly\SkyDolly.exe` liegt. Auf dem Simulator-PC über localhost oder 127.0.0.1 „Exportieren & Sky Dolly starten“ wählen. WorldTourPilot pausiert die Flugerkennung und öffnet den Explorer mit der CSV im Ordner Exports. Der Startknopf, die Replay-Umschaltung und das Löschen sind nur am PC verfügbar. Für andere Installationsorte „CSV herunterladen“ wählen und vor dem Abspielen den Replay-Modus von Hand einschalten.
4. Eine separate MSFS-Sitzung mit demselben Flugzeug laden, gegebenenfalls das Online-Flugnetz verlassen. Sky Dolly versetzt das Flugzeug beim Abspielen. In Sky Dolly den CSV-Import mit dem Format **Flight Recorder** wählen und die CSV laden. Wiedergabe starten und den Anflug, Fahrwerk und Klappen aus der Außenansicht kontrollieren.
5. Nach der Wiedergabe erst MSFS ins Hauptmenü zurückbringen, dann in WorldTourPilot „Flugerkennung fortsetzen“ drücken. Der Replay-Modus gilt bis zum Ausschalten oder Neustart der App.

Die 43 Spalten orientieren sich am [CSV-Importer](https://github.com/till213/SkyDolly/blob/main/src/Plugins/Flight/Import/CsvImport/src/FlightRecorderCsvParser.cpp). Sky Dolly importiert manuell. Das tatsächliche Zusammenspiel mit MSFS 2020 und FBW ist noch zu testen. Flugzeuginterne Systeme und Animationen können abweichen. Alte Reiseeinträge enthalten keine hochauflösende Aufnahme.

## Unterwegs

Das Programm wartet im Tray, versucht alle fünf Sekunden eine Verbindung und liest für die Flugerkennung etwa einmal pro Sekunde SimConnect-Daten. Ein Flug zählt erst nach drei Beobachtungen in der Luft und mehr als 15 ft über Grund. Ein Datenbankstand wird im Flug alle fünf Beobachtungen gespeichert. Geschätzte Zeiten basieren auf aktiver Echtzeit, auch bei Zeitbeschleunigung. Die Route wird ungefähr alle fünf Sekunden gespeichert. Pausen werden übersprungen.

Nach acht Bodensamples und weniger als 30 kt wird die Ankunft verbucht. Eine kurze Bodenberührung lässt den Flug offen. Änderungen der Kamerasicht, Start, Reiseflug, Anflug, Landung und markierte Orte können Fotos auslösen. Strg + Alt + F12 markiert ein zusätzliches Foto als Favorit. WorldTourPilot wechselt die Kamera nie selbst. Halte das MSFS-Hauptfenster sichtbar. Bei mehreren Simulatorfenstern die Bildquelle vor dem ersten langen Flug prüfen. Screenshots können eingeblendete Inhalte enthalten. Unter Einstellungen lassen sich automatische Fotos deaktivieren.

Das Journal gleicht tatsächlichen Abflug und Ankunft mit jeder Reise ab. Wiederholungen bleiben im Flugbuch. Die erste offene Etappe erscheint im Dashboard und im Tray. Gleiche Start- und Zielorte können auch einen Trainingsflug der Reise zuordnen. Über die Flugdetailseite lässt sich diese Zuordnung lösen. Bei Bedarf in der Etappe den richtigen Flug nachträglich auswählen. Abbruch, unklare Position und größere Positionssprünge führen zu Unterbrochen oder Prüfen. Die App öffnet keine Rückfragen während des Flugs.

Die Flughafenkennung ist eine Schätzung über den nächsten Platz innerhalb von sechs Seemeilen. Bei nahen Nachbarplätzen, nicht erkannten Abstürzen, Teleports oder Verbindungsabbrüchen kann eine Korrektur nötig sein. Bei einem Neustart wird ein vorher offener Flug als unterbrochen erhalten. Es gibt keine automatische Zusammenführung. SimBrief wird über den [letzten OFP](https://developers.navigraph.com/docs/simbrief/fetching-ofp-data) ergänzt. Ein passender Plan wird nach der Landung als JSON archiviert. Bei mehreren Plänen für dieselbe Strecke ist die Zuordnung nicht eindeutig.

## Die Reise gestalten

- **Reisen** erlaubt mehrere Touren, Aktivierung, Sortierung und Änderung per ICAO-Paaren. Exportiere die Vorlage und importiere sie als Kopie, um alternative Wege zu planen. Beispiel für Bhutan ohne Paro ist VNKT VEGT. Australien nach Neuseeland geht auch über YSSY NZCH und NZCH NZWN. Die Datei Tours/Original.json enthält die unveränderte Vorlage.
- **Reiseführer** enthält ein Fotomotiv pro Vorlagenetappe. Monate und Blickrichtungen sind Anregungen. Die Seite wird aus der direkten Verbindung grob geschätzt. Hinweise erscheinen innerhalb von 35 NM. Für freie Touren lassen sich POIs über die JSON-Vorlage eintragen. Standorte sind Näherungen. Szenerie- und Suchlinks sind optional. Version, Preis und Kompatibilität beim Anbieter prüfen. Vor Gebirgsflügen insbesondere Paro und Queenstown im Simulator passende Verfahren vorab prüfen. Keine Navigationsunterlage.
- **Karte** zeigt die Übersicht lokal. Erst auf Anforderung lädt Leaflet Online-Kartenkacheln von OpenStreetMap. Deren Betreiber erhält dabei Verbindungsdaten und den Kartenausschnitt. Der Flughafenindex basiert auf OurAirports und wird bei fehlender Datei einmal heruntergeladen. Ohne Index stehen die mitgelieferten Flughäfen zur Verfügung.
- **Fotobuch** zeigt die aktive Reise mit bis zu vier Aufnahmen pro Flug. Titelbild, Favoriten und Außenansichten haben Vorrang. Der Druckdialog bietet unter Windows „Als PDF speichern“. Für farbige Karten den Hintergrunddruck aktivieren. Offline-HTML enthält die ausgewählten Bilder und Karten direkt. Große Bücher brauchen entsprechend Browser-RAM. Das Archiv ist ein Lesebuch. Alle Originale bleiben im Datenordner.
- **LAN ist direkt aktiv**, auch beim ersten Start nach dem Update von 0.5. Geräte im privaten IPv4-Netz können das Journal samt Fotos und Filmen ohne Passwort sehen und bearbeiten. Kein Portforwarding einrichten. HTTP ist unverschlüsselt. Einstellungen bleiben über die Loopback-Adresse am PC erreichbar. Dort lässt sich das LAN wieder abschalten. Die Windows-Firewall nur im privaten Netz freigeben. Die SkyView-Adressen für weitere Bildschirme werden unter Einstellungen angezeigt.

## SkyView und automatische Filme

Starte WorldTourPilot vor dem Flug und lass es im Tray laufen. Für Flugdaten und Aufnahmen muss kein Browser geöffnet sein. Die App sucht die native DLL zunächst im Programmverzeichnis, bei der lokalen Installation und im SDK. Im Tray öffnet **SkyView** die [Passagieranzeige](http://127.0.0.1:18766/passenger). In PanelPilot dieselbe URL eintragen, auf dem iPad statt 127.0.0.1 die LAN-Adresse des Rechners verwenden.

- Die App protokolliert etwa alle fünf Sekunden Position, Höhe, Kurs, Geschwindigkeit über Grund, Außentemperatur, Simulator-UTC und Kalendertag, Ansichtsphase und Ortsmeldungen. Der Sonnenstand wird daraus näherungsweise berechnet. Die SkyView-Karte nutzt lokal eingebettete Natural-Earth-Daten. Route und Ziel kommen vor der Landung aus dem passenden SimBrief-Plan, sofern verfügbar. Die Restzeit ist eine grobe Schätzung mit direkter Distanz und aktueller Geschwindigkeit.
- Unter Flugbuch den Flug öffnen und **SkyView · Wiedergabe** wählen. Zeitregler, Pause, Geschwindigkeit von 1× bis 120× und Vollbild funktionieren auch für freie Flüge. Bei Flügen aus 0.5 steht nur die gespeicherte Spur zur Verfügung.
- Nach einer erkannten Ankunft wartet die App auf das Ankunftsfoto oder maximal 90 Sekunden. Sie startet Edge oder Chrome unsichtbar mit einem temporären Profil. Das Flugbuch bleibt unabhängig vom Video verfügbar. Der Export erfordert einen aktuellen Browser mit H.264-WebCodecs. Fehlende Filme werden beim nächsten Start erneut versucht. Keine Browser-Anmeldung oder zusätzliche Videosoftware nötig.
- Unter Exports entsteht automatisch ein stummer H.264-Zeitraffer in 1920 × 1080 mit 24 Bildern pro Sekunde und 30 oder 48 Sekunden Dauer. Der Film enthält bis zu sechs automatisch ausgewählte Einzelbilder aus dem MSFS-Hauptfenster. Ohne Fotos bleibt die animierte Karte. Das ist keine fortlaufende Aufnahme der Simulatoransicht. Eine manuelle Ausgabe in 4K ist bei passendem Browser und Encoder über localhost möglich. Der Videolink in SkyView unterstützt die Wiedergabe auch im Netzwerk.
- SimBrief-Links übergeben das öffentliche FBW-A32NX-Profil, D-ASTI und 2 t Extra Fuel. „Freier Flug“ lässt beide Flughäfen offen.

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
