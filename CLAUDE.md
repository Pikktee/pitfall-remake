# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Projekt

Pitfall-Remake auf Unity-Basis. Ausrichtung (mit dem Nutzer abgestimmt):

- **Modernes 2D** — Side-Scroller mit Sprites, Animationen, Parallax, 2D-Beleuchtung (URP 2D Renderer).
- **Erweitertes Remake** — Original-Pitfall!-Mechaniken als Fundament (Laufen, Springen, Lianen-Schwingen, Ober-/Untergrund-Ebene, Hazards, Schätze, Timer/Score/Leben), darauf aufbauend eigene Level/Gegner/Inhalte.
- **Zielplattform: Desktop (PC/Mac)**, Tastatur + Gamepad über das Input System.

## Technik-Stack

- **Unity 6000.4.10f1** (Apple Silicon) — exakte Version in `ProjectSettings/ProjectVersion.txt`. Beim Öffnen mit dieser Version arbeiten.
- **URP 17.4.0** mit 2D-Renderer (`Assets/Settings/Renderer2D.asset`, `UniversalRP.asset`).
- **Input System 1.19.0** — Aktionen vordefiniert in `Assets/InputSystem_Actions.inputactions`. Kein altes `Input.GetKey`/`Input.GetAxis` verwenden.
- **2D-Toolset**: Animation, Aseprite-/PSD-Importer, SpriteShape, Tilemap (+Extras), Tooling.
- **Test Framework 1.6.0** (EditMode + PlayMode).
- **Cinemachine ist NICHT enthalten** — bei Bedarf (Follow-Kamera) via Package Manager nachinstallieren.

## Umgebungs-Eigenheiten (wichtig)

- **Rosetta 2 ist Pflicht.** Der macOS-Editor (auch arm64) startet ohne Rosetta 2 nicht — er hängt sonst still an einem unsichtbaren Dialog bzw. bricht headless sofort ab. Falls nötig: `softwareupdate --install-rosetta --agree-to-license`.
- **Projekt nicht über die Unity-Cloud anlegen lassen.** Beim Erstellen via Hub kann die Cloud-Registrierung (`cloudProjectId`) den lokalen Schreibvorgang blockieren (Symptom: Hub listet das Projekt, der Ordner existiert aber nicht). Headless-Erstellung umgeht das zuverlässig:
  ```
  "/Applications/Unity/Hub/Editor/6000.4.10f1/Unity.app/Contents/MacOS/Unity" \
    -createProject "<pfad>" \
    -cloneFromTemplate "/Applications/Unity/Hub/Editor/6000.4.10f1/Unity.app/Contents/Resources/PackageManager/ProjectTemplates/com.unity.template.2d-cross-platform-2d-6.1.3.tgz" \
    -batchmode -quit -logFile /tmp/unity.log
  ```

## Befehle

`UNITY="/Applications/Unity/Hub/Editor/6000.4.10f1/Unity.app/Contents/MacOS/Unity"`

- **Editor öffnen**: über Unity Hub, oder `"$UNITY" -projectPath .`
- **EditMode-Tests**: `"$UNITY" -runTests -batchmode -projectPath . -testPlatform EditMode -testResults /tmp/editmode.xml`
- **PlayMode-Tests**: `"$UNITY" -runTests -batchmode -projectPath . -testPlatform PlayMode -testResults /tmp/playmode.xml`
- **Logs lesen**: bei `-batchmode` immer `-logFile <pfad>` setzen und die Datei prüfen (sonst keine Ausgabe). Editor-Log sonst unter `~/Library/Logs/Unity/Editor.log`.
- **Builds**: bis ein Build-Script existiert, über den Editor (File → Build Profiles). CLI-Builds erfordern eine `-executeMethod`-Build-Routine — die ist noch nicht angelegt.

> Es kann immer nur **eine** Editor-Instanz pro Projekt laufen (Library-Lock). Vor CLI-Aufrufen sicherstellen, dass der Editor geschlossen ist.

## Git-Konventionen

- Getrackt werden `Assets/`, `Packages/`, `ProjectSettings/`, `.vscode/`. Ignoriert: `Library/`, `Temp/`, `Logs/`, `UserSettings/`, generierte `*.sln`/`*.slnx`/`*.csproj` (siehe `.gitignore`).
- **`.meta`-Dateien immer mitcommitten.** Jede Asset-/Ordner-`.meta` gehört zum jeweiligen Asset — fehlende Metas brechen Referenzen.
- Asset Serialization steht auf **Force Text**, Meta Files auf **Visible** → YAML-Diffs sind les-/mergebar.

## Geplante Architektur & Struktur

Code liegt unter `Assets/_Project/` (noch im Aufbau). Vorgesehene Aufteilung:

- `Scripts/Player/` — `PlayerController` (Dynamic `Rigidbody2D`, velocity-gesteuert + Raycast-Ground-Check) und eine **State Machine** (`Idle · Run · Jump · Fall · Swing · Climb · Hurt · Dead`). Jede Mechanik ist ein eigener State.
- `Scripts/World/` — zwei Tilemap-Ebenen (Oberfläche + Untergrund-Tunnel), Leiter-Trigger, Level-Aufbau.
- `Scripts/Hazards/` — Hazards über ein gemeinsames Interface (Baumstämme, Feuer, Teer/Treibsand, Löcher, Krokodile als bewegliche Plattformen, Schlangen, Skorpione).
- `Scripts/Core/` — `GameManager` (Score, Leben, Timer) als zentraler State, von der UI über Events entkoppelt.
- `Scripts/UI/` — HUD (Timer/Score/Leben), Pause, Game-Over/Win.
- `ScriptableObjects/` — datengetriebenes Tuning (Movement-Parameter, Hazard-/Treasure-Werte) zum Balancing ohne Code-Änderung.
- `Tests/EditMode/`, `Tests/PlayMode/` — reine Logik (Scoring, Timer, State-Übergänge) als EditMode, physik-/szenenabhängiges Verhalten als PlayMode.

Die signaturhafte **Lianen-Schwing-Mechanik** (Pendel via Pivot/`DistanceJoint2D`, Release überträgt Momentum) wird bewusst als isoliertes, testbares Modul gebaut.

## Roadmap (inkrementell, immer spielbar)

1. **M1** Bewegung: Laufen, Springen, Tilemap-Kollision, Kamera-Follow.
2. **M2** Erste Hazards: Löcher + rollende Baumstämme, Tod/Respawn, 3 Leben.
3. **M3** Lianen-Schwingen (Kern-Mechanik isoliert).
4. **M4** Untergrund-Ebene: Leitern, Tunnel, Skorpione.
5. **M5** Treasures + HUD: Sammeln, Score, Timer, Game-Over/Win.
6. **M6** Content & Polish: weitere Hazards, mehrere Level, 2D-Lights, Parallax, Audio.
7. **M7** Eigene Erweiterungen: neue Gegner/Power-ups/Level.
