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
- **Cinemachine 3.1.4** (für die Follow-Kamera) — in `Packages/manifest.json`.
- **Input-Wrapper**: Aus `Assets/InputSystem_Actions.inputactions` wird per aktiviertem `generateWrapperCode` automatisch `Assets/_Project/Scripts/Player/GameInput.cs` (Namespace `Pitfall.InputControls`) generiert. Diese Datei nicht von Hand bearbeiten; sie regeneriert sich beim Reimport der `.inputactions`.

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

## Architektur & Struktur

Code unter `Assets/_Project/`, aufgeteilt über Assembly Definitions:

- **`Assets/_Project/Scripts/`** → asmdef `Pitfall.Gameplay` (referenziert `Unity.InputSystem`, `UnityEngine.UI` fürs HUD, `Unity.RenderPipelines.Universal.2D.Runtime` für `Light2D`-Effekte zur Laufzeit). Runtime-Code.
  - `Player/` — `PlayerController` (MonoBehaviour, Dynamic `Rigidbody2D`, velocity-gesteuert + `OverlapCircle`-Ground-Check) implementiert `IPlayerContext`. Die **State Machine** (`PlayerStateMachine` + States unter `Player/States/`) ist eine reine C#-Klasse, die nur auf `IPlayerContext` arbeitet — dadurch ohne Szene testbar. States bisher: `Idle · Run · Jump · Fall · Swing · Climb · Dead` (geplant: `Hurt`). `ClimbState` arbeitet (wie `SwingState`) kinematisch: rastet auf die Schacht-Mitte ein, vertikale Eingabe bewegt zwischen Ober-/Unterkante, Verlassen per Sprung, seitlichem Heraustreten oder Verlassen der Leiterzone.
  - `MovementMath`, `Pendulum` — reine, testbare Bewegungs-/Pendel-Mathematik (kein MonoBehaviour). `SwingState` nutzt `Pendulum` fürs Lianen-Schwingen: greift kinematisch, folgt dem Pendel, überträgt beim Loslassen die Tangentialgeschwindigkeit.
  - `World/` — `IVine`/`Vine` (Liane: Aufhängepunkt + Greifzonen-Trigger), `ILadder`/`Ladder` (Leiter: Schacht-Trigger + Ober-/Unterkante als Welt-Y), `LevelExit` (Zieltrigger am Levelende → `Reached`-Event).
  - `Collectibles/` — `Treasure` (einsammelbar: Trigger + "Player"-Tag → `Collected`-Event + Punkte, verschwindet) + `ExtraLife` (Power-Up: schreibt über `GameManager` Leben via `GameSession.AddLife` gut; an schwer erreichbaren, bewachten Orten platziert).
  - `UI/` — `HudController` (dünner View-Adapter: spiegelt `GameSession`-Events ins HUD — Leben/Score/Countdown/Schätze — und blendet die Game-Over-/Win-End-Screens ein; legacy `UnityEngine.UI.Text`) + `MainMenuController` (Spielen/Beenden) + `MenuButtons` (Neuversuch/**Weiter** [nächstes Level]/Hauptmenü auf den End-Screens — je nach Screen nur die passenden). UI-Buttons verdrahten sich zur Laufzeit (kein UnityEvent-Serialisieren im Setup).
  - `Visual/` — `ParallaxMath` (reine, testbare Parallax-Verschiebung) + `ParallaxLayer` (Ebene folgt der Kamera anteilig: 0 = Vordergrund, 1 = unendlich weit). Kosmetische Effekt-Komponenten (rein optisch, keine Spiellogik): `LightFlicker` (Feuerschein, `Light2D`-Intensität via Perlin), `GlowPulse` (atmendes Schatz-/Ziel-/Herz-Glühen), `Pulse` (Herz-Maßstab-Puls), `CollectibleBob` (Schweben/Drehen von Pickups), `FireflyWander` (Glühwürmchen, Lissajous, Dämmerung/Nacht).
  - `Hazards/` (Bat): `Bat` (Fledermaus, fliegt: horizontale Pendel-Patrouille + vertikaler Sinus, kinematisch, tödlich) auf Basis der reinen, testbaren `BatPath`-Flugbahn-Mathematik.
  - `Audio/` — `AudioManager` (dünner Adapter: Level-Musik-Loop + SFX via `PlayOneShot`, gekoppelt an `PlayerStateMachine.StateChanged` für Jump/Swing/Dead und `GameSession` für Collect/Won/GameOver/**Extra-Leben** [Leben steigt → 1-Up]; keine Spiellogik). Audio-Assets unter `Assets/_Project/Audio/` — `Music/` (`pitfall-main.mp3` = Hauptmenü, `pitfall-level.mp3` = Level) und `SFX/` (prozedural generierte Platzhalter-WAVs: jump/collect/death/swing/win/gameover/**powerup**, später austauschbar).
- **`Assets/_Project/Editor/`** → asmdef `Pitfall.Editor` (referenziert `Pitfall.Gameplay`, `Unity.Cinemachine`, `UnityEngine.UI`, `Unity.RenderPipelines.Universal.2D.Runtime` für `Light2D`). Editor-Tools:
  - **Prozedurale Sprites**: `PixelCanvas` (kleine, deterministische Pixel-Mal-API: Rect/Gradient/Ellipse/Triangle/Line/Speckle/Outline, y-up, Alpha-Blend) + `PlaceholderArt` (zeichnet & cacht alle Akteur-/Hintergrund-Sprites als PNG unter `Art/Generated/`: Spieler, Schatz, Herz, Bodenkachel, Fels, Skorpion, Schlange, Fledermaus, Krokodil+Maul, Flamme, Teer, Baumstamm, Levelziel-Totem, Himmel-Verlauf, Sonne/Mond, Hügel/Baum/Blatt-Silhouetten). Farbcode: Rot=Gefahr, Gold=Schatz/Ziel, Rosa+Ring=Extra-Leben, Gras-Oberkante=begehbar. Platzhalter, später ersetzbar.
  - **Level-Generator**: `LevelBuilder` (datengetrieben, verkettet Section-Archetypen entlang eines X-Cursors zu garantiert begehbaren Levels; nutzt `PlaceholderArt`-Sprites + themengerechte `Light2D`-Akzente; Geometrie hält Sprung-Grenzen ein) + `LevelCatalog` (die 10 Level-Sequenzen, monoton länger/schwerer) + `LevelsSetup` (`Tools → Pitfall → Setup All Levels`, erzeugt `Level1…Level10`). Section-Typen u. a. Intro, GapHops, Patrol, Logs, Vines, Rhythm (Feuer/Krokodil getaktet), TarCroc, Flyers (Fledermäuse), **Branch** (Ober-/Untergrund-Verzweigung: Lianen oben ODER Leiter→Tunnel→Leiter unten, münden zusammen), **Vault** (Extra-Leben-Tresor, bewacht), Final (Levelziel).
  - `VisualSetup` (themen-basierter Dschungel-Parallax Tag/Dämmerung/Nacht via `Theme` + 2D-Beleuchtung: lit-Material auf Welt-Sprites, Global-Light je Tageszeit, Akzent-Punktlichter mit Flackern/Glühen, nachts Glühwürmchen) und `AudioSetup` (legt den `AudioManager` mit Musik-/SFX-Source an; Clip-Asset-Referenzen per **direkter** Feldzuweisung via `AudioManager.EditorSetup`, da sie sonst beim SaveScene verloren gingen). `UiSetup` baut Canvas/EventSystem (mit `InputSystemUIInputModule` — Default-UI-Aktionen werden zur **Laufzeit** in `OnEnable` zugewiesen, nicht im Batch-Setup) / Texte / Buttons zentral; `MainMenuSetup` baut das Hauptmenü.
- **`Assets/Tests/EditMode/`** → asmdef `Pitfall.Tests.EditMode`. Reine Logik (State-Übergänge, MovementMath) mit Fake-`IPlayerContext`. PlayMode-Tests (physik-/szenenabhängig) folgen unter `Assets/Tests/PlayMode/`.
- **`Assets/_Project/ScriptableObjects/`** — datengetriebenes Tuning, z. B. `PlayerMovementConfig.asset` (Movement-Parameter, Coyote-Time, Jump-Buffer, „better gravity").
  - `Core/` — `GameSession` (reine Logik: Leben/Score/Countdown-Timer/gesammelte Schätze/Game-Over/Win — `CollectTreasure`, `ReachGoal`, `AddLife`, `WinOnAllTreasures` [bei Levels mit Ziel = false → Schätze nur Bonus], testbar) + `GameManager` (MonoBehaviour: Tod → Respawn, Timer ticken, Schätze + Extra-Leben buchen, `LevelExit` → Win, bei Game-Over/Win anhalten via `haltOnEnd`) + `IDamageable` + `SceneNavigator` (Szenenfluss: Load/Restart/Quit + 10-Level-Kette `LevelName(n)`/`LoadNextLevel`/`CurrentLevelNumber`/`HasNextLevel`, `LevelCount = 10`; setzt `Time.timeScale` zurück).
  - `Hazards/` — `Hazard`-Basis (Trigger + "Player"-Tag-Erkennung → `IHazard.Affect`, via `HazardTargeting`), `LethalHazard`, `DeathZone` (Sturz/Loch), `RollingLog` (rollend, durchlaufend), `Scorpion` (patrouilliert, kehrt um), `Snake` (ortsfest, tödlich, Sway), `TarPit` (tödlich, pulsierende Breite), `Bat` (Fledermaus, fliegt: `BatPath`-Pendel+Sinus, kinematisch). Zeitgesteuerte Gefahren erben von `CyclicHazard` (An/Aus über den reinen, testbaren `TimedToggle`; tötet auch beim Aktivieren während Überlappung, respawn-sicher): `Fire` (lodert auf), `Crocodile` (Maul öffnet). Bewegte/größenveränderliche Hazards nutzen einen kinematischen Rigidbody2D.
- **`Assets/_Project/Scenes/`** — **Mechanik-Playgrounds** (Entwickler-Referenz): `M1_Playground.unity` (Bewegung), `M2_Playground.unity` (Hazards/Tod/Respawn), `M3_Playground.unity` (Lianen-Schwingen), `M4_Playground.unity` (Untergrund: Loch + Leiter + Skorpion), `M5_Playground.unity` (Treasures + HUD), `M6_Playground.unity` (neue Hazards). **Die 10 echten Level** `Level1.unity … Level10.unity` — datengetrieben über `LevelBuilder`/`LevelCatalog` erzeugt (`Tools → Pitfall → Setup All Levels`): aufsteigende Länge (~60→320u) & Schwierigkeit, Ober-/Untergrund-Verzweigungen, Extra-Leben-Tresore (L3/5/7/9/10), Fledermäuse (ab L4), Tag/Dämmerung/Nacht-Optik, Parallax/Beleuchtung/Audio. `MainMenu.unity` — Hauptmenü (Spielen→Level1, Beenden, Menü-Musik); liegt als **Build-Index 0** (Startszene). Szenenfluss: Menü → Level1 → Win-Screen „Weiter" → Level2 → … → Level10 → „Durchgespielt"/Hauptmenü; Tod/Game-Over → „Neuer Versuch"/Hauptmenü; alles via `SceneNavigator`. **Nicht von Hand aufbauen**: per `Tools → Pitfall → Setup M1…M6 Scene` / `Setup All Levels` / `Setup Main Menu` (oder `Setup All Scenes`) bzw. `-executeMethod …Setup.Build`/`LevelsSetup.BuildAll` regenerieren. Die Level-Sections und Playgrounds verwenden die `internal`-Helfer aus `M1SceneSetup`, `M3SceneSetup` (Vine), `M4SceneSetup` (Ladder), `M5SceneSetup` (HUD/GameManager) wieder; Akteure/Boden kommen aus `PlaceholderArt`.

Prinzip: Spiel-/Übergangslogik bleibt von Unity-Typen entkoppelt (arbeitet auf Interfaces/POCOs), damit sie als schnelle EditMode-Tests prüfbar ist; MonoBehaviours sind dünne Adapter (Input lesen, Physik anwenden, Logik antreiben).

Geplante weitere Subsysteme: echte Grafik-/Animations-Assets statt der prozeduralen Platzhalter (`PlaceholderArt`), Tilemap-basierte Welt statt gestreckter Sprites, Ausbau des HUD (Anim/Feedback), level-übergreifende Persistenz (Score/Leben über die 10-Level-Kette), Speichern/Bestzeiten.

### Fallstrick: Asset-Referenzen in Editor-Setup-Scripts

Beim programmatischen Szenenaufbau im **Batch-Modus** geht eine **Asset**-Referenz, die über `SerializedObject.objectReferenceValue` gesetzt wird, beim `SaveScene` verloren (serialisiert als `fileID: 0` → null). Szenen-interne Referenzen und Werttypen funktionieren so dagegen. Lösung: Asset-Referenzen per **direkter Feldzuweisung** setzen (z. B. `PlayerController.EditorSetConfig(...)`, editor-only via `#if UNITY_EDITOR`, muss `public` sein, da das Setup-Script in der separaten Assembly `Pitfall.Editor` liegt).

## Roadmap (inkrementell, immer spielbar)

1. **M1** Bewegung: Laufen, Springen, Tilemap-Kollision, Kamera-Follow.
2. **M2** Erste Hazards: Löcher + rollende Baumstämme, Tod/Respawn, 3 Leben.
3. **M3** Lianen-Schwingen (Kern-Mechanik isoliert).
4. **M4** Untergrund-Ebene: Leitern, Tunnel, Skorpione.
5. **M5** Treasures + HUD: Sammeln, Score, Timer, Game-Over/Win.
6. **M6** Content & Polish: weitere Hazards, mehrere Level, 2D-Lights, Parallax, Audio.
7. **M7** ✓ Eigene Erweiterungen: 10 Level (aufsteigende Länge/Schwierigkeit, Ober-/Untergrund-Verzweigungen), Fledermaus-Gegner, Extra-Leben-Power-Ups (bewacht), prozedurale Themen-Sprites + verbesserter Dschungel-Parallax/Beleuchtung (Tag/Dämmerung/Nacht).
