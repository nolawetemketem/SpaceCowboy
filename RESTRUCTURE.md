# Restructure Plan

Goal: a project you can build on slowly, by yourself, in the editor. Scenes, prefabs and assets hold the content; code is the behavior layer. These are the lessons from SpaceCowboy Arcade, applied here.

## Rules (the Arcade lessons)

- **Content in the editor, not in code.** Maps, the bunker, ships, effects and UI are scenes and prefabs. Nothing builds them at Play.
- **No generators.** Each map is baked into its scene once, then the generator code is deleted. Maps are edited by hand from then on.
- **Small scene managers, no big game manager.** Each scene has its own manager. It still runs when an optional part is removed, and it logs one clear error when a required part is missing.
- **Tuning lives in component fields.** Change it in the Inspector or in the script. There are no ScriptableObject settings assets.
- **Input lives in an Input Actions asset.** Active Input Handling is set to the Input System only, so the deprecated Input Manager is gone.
- **Folders by feature.**
- **Minimal comments.** One-line summaries and short tooltips.
- **Kept as they are:** the look (Toon, ink, sky, haze), Palette, and every game mode.

## Decisions

| Question | Choice |
|---|---|
| Scenes | Self-contained: a Home scene, plus one full scene per map |
| Generators | Bake each map into its scene once, then delete the generators |
| UI | uGUI prefabs, including the floating TV (same TV, same fly-in and fly-out) |
| Modes kept | Training, Dogfight, Capture the Flag, Race |
| Folders | By feature (below) |
| Procedural/, Sketches/, RandomizeObjectsWithinRectangle.cs | Left alone |
| Git | Work on main, no commits unless you ask |
| Bots | Roster now, input later (below) |

## Bots (temporary)

- **Bot Craft prefab:**
  - It holds the fighter model, Damageable, ShipDestruction, ShipWeapon and BotPilot.
  - The colors and difficulty are Inspector fields.
  - BotPilot keeps its current kinematic flying.
- **Roster:** one component in each map scene.
  - It holds the seats (you and the bots), the teams and the spawn points, and it does all spawning and respawning.
  - Modes ask it who the enemies are and where each seat spawns.
  - The bot count lives here.
  - With no Roster in the scene, the mode still runs, just without bots.
  - It replaces TrainingBots, the seating in Match and the bot code in Race.
- **Goal:** BotPilot's Race-only `course` hook becomes a goal point that any mode can set (done; Capture the Flag still to do).
  - Race: the next gate.
  - Capture the Flag: the enemy flag, or home while carrying it.
  - Dogfight and Training: no goal, so the bots hunt.
- **Later:** add a craft input interface, so bots, or online players, fly HoverCraft through the same controls as you. Do this once a mode is chosen.

## Target layout

```
Assets/
├─ Scenes/Home.unity      bunker, home camera, home menu, lobby
├─ Maps/                  Desert, Simulator, Sky Island, The Sewer, Underground City
│                         each: baked geometry, ArenaMap and markers, mode objects, a Map Rig instance
├─ Prefabs/
│  ├─ Map Rig.prefab      sun and post-processing, camera, EventSystem, Player Craft, HUD, Floating TV, Roster, Fighters, MapManager
│  ├─ Home/               Bunker (with its Pad and Home Camera spots)
│  ├─ Craft/              Player Craft, Bot Craft, Fighters
│  ├─ UI/                 Home Menu, Floating TV, HUD, Results, Wipe, Controls Panel, Menu/ rows
│  └─ Effects/            explosion, bolts, beam, portal, shield
├─ Art/                   Maps/<map>/ baked meshes and textures, Home/, Atmosphere profile, Materials, Animations, UI, Fonts
├─ Input/Controls.inputactions   Flight and Menu maps; rebinding saved as overrides
└─ Scripts/
   ├─ Core/        Palette, MatchSetup (mode, size, map and fighter carried between scenes), Fighters, Fonts
   ├─ Craft/       Flight/, Input/, Damage/, Weapons/, Camera/
   ├─ Bots/        BotPilot, BotShip
   ├─ Modes/       Dogfight/, CaptureTheFlag/, Race/, Match
   ├─ World/       ArenaMap, Atmosphere, TimeOfDay, Haze; Bounds/ (PlayAreaSphere, PlayAreaTube)
   ├─ UI/          Hud, Results, Wipe, ControlsPanel; Menu/ (MenuScreen, HomeMenu, FloatingTv, rows)
   ├─ Scenes/
   │  ├─ Home/     HomeManager, Bunker, Lobby
   │  └─ Map/      MapManager (one script, used by every map scene)
   └─ Editor/      MapTools (New Map, build list)
```

## Flow

**Home.unity:** log on → TRAIN / LOCAL / ONLINE / CUSTOM → lobby map vote → the ship launches out of the bay.

**The wipe:** it covers the screen with the title card. The Wipe prefab is the only object that survives a scene load (DontDestroyOnLoad).

**Map scene:**
1. The map scene loads.
2. MapManager reads MatchSetup and turns on the chosen mode's object.
3. The wipe reveals the map.
4. The ship arrives (fly-in), then the countdown runs, then play starts.

**Back home:** the floating TV's MAIN MENU loads Home.unity.

## Phases

Each phase leaves the game playable, and I'll check each one in Unity before starting the next.

1. **Folders** (done 2026-12-05): the scripts are in the layout above. Each script kept its `.meta`, so scene links hold, and Unity compiles with no errors. A few temporary folders exist until later phases empty them:
   - `World/Generators/` holds the map generators until phase 4.
   - `Scenes/Prototype/` held SpaceCowboyGame until phase 5 (now gone).
   - Match sits in `Modes/` for now, because Dogfight and Capture the Flag share it.
   - The map list moved to `Core/Resources/Maps.txt`.
2. **Input** (done 2026-12-05):
   - `Assets/Input/Controls.inputactions` is the project-wide actions asset. It has a Flight map (each action has one keyboard binding and one gamepad binding) and a Menu map (Up, Down, Left, Right, Submit, Back, Pause, Next Tab, Previous Tab).
   - CraftInput and every menu read actions through the small `Controls` helper.
   - Rebinds are saved as binding overrides in one PlayerPrefs key.
   - ControlBindings is deleted, and Active Input Handling is set to Input System only, which takes effect when Unity restarts.
   - Comments are cut to one line across all scripts, which also did part of phase 6 early.
3. **Prefabs**, in small steps, each tested:
   - 3a (done 2026-12-05): Player Craft.
     - `Prefabs/Craft/Player Craft.prefab` holds the model under BankPivot, the hull and engine materials (`Art/Materials`), and Damageable, ShipWeapon, ShipDestruction and SpecialSlot.
     - The Fighters list is a component on the Game object.
     - The paint and add-component code is gone.
   - 3b (done 2026-12-05): Bot Craft, the Roster and the goal hook.
     - `Prefabs/Craft/Bot Craft.prefab` holds the model, a kinematic Rigidbody, Damageable (60 health), ShipWeapon (the bot gun tuning), ShipDestruction, BotShip and BotPilot. BotShip copies the materials per bot so it can wear its seat's color.
     - A **Roster** object in the scene holds the seats, teams and spawn points, and does all bot spawning and respawning. With no Bot Craft prefab set, the modes run with just you. Training, Match and Race all seat through it, and TrainingBots is deleted.
     - BotPilot's `goal` (a point, or null to hunt) replaces the race-only `course`; `quickTrigger` keeps the race's wider cone. Race sets the goal to the next gate.
     - Not done: the Capture the Flag goal. Only your ship can pick up a flag today, so a goal there needs bots able to carry flags first.
     - Fixed on the way: being wrecked just as you went home threw errors every frame.
   - 3c (done 2026-12-05): effects.
     - `Prefabs/Effects/`: Laser Bolt, Explosion Flash, Shield Bubble, Portal and Beam Cannon. `Prefabs/Effects/Resources/Ship FX` (the shared sparks) is loaded on first use.
     - Materials are in `Art/Materials/Effects`, and the bolt and portal ring meshes are in `Art/Meshes`.
     - The bolt's look (color, glow, light, length) lives on the Laser Bolt prefab; ShipWeapon has a single Bolt Prefab slot.
     - ShipDestruction takes the Hologram and Hologram Wire materials and the Explosion Flash. SpecialSlot takes the Shield Bubble, Ghost, Portal and Beam Cannon.
     - The prefabs don't depend on the model: the shield sizes itself to the ship's collider, the ghost goes on every part, and the hologram grid is still computed from whatever model the ship has.
   - 3d: the UI, one screen at a time.
     - Wipe (done 2026-12-06): `Prefabs/UI/Wipe.prefab` holds the panel, its amber and yellow edges, and the title card. Its Animator (`Art/Animations/Wipe/Wipe.controller`) plays four clips: Hidden, Cover, Covered and Reveal. To change the motion, edit the clips in the Animation window. Wipe.cs only sets the text, fires the Cover or Reveal trigger, and waits for the clip.
     - HUD (done 2026-12-06): `Prefabs/UI/HUD.prefab` holds the aim cursor (with its hit marker and streak ring), hurt glow, score, match clock, big countdown text, objective diamond and a Spy marker template. It's in Prototype, linked from the Game object.
       - The sprites are saved in `Art/UI` (Aim Cursor, Hit Marker, Streak Ring, Marker, Hurt Glow).
       - Hud.cs keeps the same methods for the modes, but now only moves and fills its parts. Every part is optional except Overlay.
     - Results (done 2026-12-06): `Prefabs/UI/Results.prefab`, nested in the HUD on top. It has the TV frame (`Art/UI/Menu Frame.png`), the title, subtitle and table, and real uGUI Buttons for PLAY AGAIN and MAIN MENU.
       - The scene's EventSystem handles input: arrows, d-pad or mouse hover move the selection, and Enter or A chooses. ResultsPanel just fills in the text and relays the clicks.
       - SelectOnHover (UI) makes hovering select a button, for every menu to reuse.
       - The EventSystem is now a scene object, not made at Play.
       - Hints are plain text (ARROWS, ENTER / A), since the saved fonts have no arrow or button symbols. The other menus do the same.
     - Controls Panel (done 2026-12-06): `Prefabs/UI/Controls Panel.prefab` holds the CUSTOM heading, the tab bar, one template Setting Row and one template Binding Row, RESET and BACK, the hint, and the Change Control box.
       - At Play, ControlsPanel copies the Setting Row once per sensitivity setting and the Binding Row once per Flight action. A VerticalLayoutGroup stacks the copies, and the templates stay hidden.
       - The rows are real Selectables: each setting is a Slider, each binding and bottom button is a Button, and the tabs are a TabBar.
       - The EventSystem handles moving, adjusting and choosing. ControlsPanel only reads Back, Pause and the tab keys, and runs the rebind.
       - RowHighlight (UI) holds each row's colors, normal and selected, in the Inspector. It's for the home menu to reuse.
       - Each menu screen nests its own copy of the Controls Panel prefab.
     - TV menus (done 2026-12-06): `Prefabs/UI/Home Menu.prefab` and `Prefabs/UI/Floating TV.prefab`, both in Prototype and linked from the Game object. StartMenu.cs is gone.
       - Every page is baked: a panel with a MenuPage (its hint line, its Back button or parent page) and Menu Row instances. Each row's On Click calls a public method on the menu (ShowPage, ChooseMode, ChooseSize, Train, OpenControls, Resume, MainMenu...), so labels, order and actions are edited in the prefab.
       - Shared row prefabs in `Prefabs/UI/Menu`: Menu Row, the Menu Row (Coming Soon) variant (dim colors, its click shakes it), and Fighter Card.
       - Only the lobby's map rows and the fighter cards are copied at Play, from one template each. The sizes page hides the size buttons a mode can't use.
       - MenuScreen (shared by HomeMenu and FloatingTv) switches pages, blinks the cursor, reads Esc / B, defers the first selection by a frame, and opens the Controls Panel. The EventSystem does the moving and choosing.
       - The Floating TV's drone body, thrusters, flames and embers are in the prefab, with materials in `Art/Materials/Floating TV` and the flame mesh in `Art/Meshes`. Its Animator (`Art/Animations/Floating TV`) plays Hidden, Enter, Hover and Leave: the clips move the Drone child and set Thrust; FloatingTv holds the root in front of the camera and scales the flames from Thrust.
       - Saved textures: `Art/UI/Menu Fade.png` (the home menu's left fade) and `Art/UI/Menu Arrow.png`. The code-built UI helper class is gone.
     - Saved for the rest of the UI: the TMP font assets in `Art/Fonts` (Oswald Bold, Courier Prime Bold, VT323), and the scanline and vignette textures in `Art/UI`.
   
   Each UI screen keeps its current look exactly, but its rows become real uGUI Buttons and Sliders that use Unity's built-in navigation. The fighter list becomes an Inspector list on a Fighters component, with one Player Craft prefab. Covered: all UI (floating TV, home menu, HUD, results, wipe, controls panel). Each script keeps only its behavior.
4. **Bake** (done 2026-12-06): every map's geometry is saved in its scene, with meshes, textures and materials in `Art/Maps/<map>/`. The bunker is `Prefabs/Home/Bunker.prefab` (assets in `Art/Home/`). The post-processing profile is `Art/Atmosphere/Atmosphere.asset`. The play-area shapes are components (PlayAreaSphere, PlayAreaTube). The generators, BarrierSphere, CloudLayer, TrainingArena and TexturePainter are gone.
   - Bake each map, the Simulator and the bunker into scenes.
   - Save the meshes, textures and materials as assets, and make the sky material and post Volume profile into assets.
   - Delete the generators (GeneratedShape, DesertTerrain, CityBlocks, FloatingIsland, RingTube, SimulatorRoom, Bunker build code, TexturePainter if unused).
5. **Scenes** (done 2026-12-06): Home.unity runs on HomeManager; every map scene has a Map Rig instance whose MapManager sets up the mode. `MatchSetup.Current` carries the choice; with none (Play pressed in a map scene) the map runs Training. The Wipe is a DontDestroyOnLoad singleton. Prototype.unity and SpaceCowboyGame.cs are gone. Tested: Home → Training → TV MAIN MENU → Home, lobby → CTF, Race and Dogfight, and Play straight from a map scene.
   - Kept on purpose: `Resources/Maps.txt`. MapTools rewrites it whenever a map is saved, so the lobby knows which maps have flag spots without loading them.
   - Mode objects (flag bases, race course) stay in each map scene, since every map places them differently.
   - Build Home.unity with HomeManager, and give each map scene a MapManager and its mode objects.
   - Add the MatchSetup hand-off and the cross-scene wipe.
   - Delete Prototype.unity, SpaceCowboyGame.cs and Resources/Maps.txt. The Build Settings list becomes the map list.
6. **Tidy** (done 2026-12-06): managers use Required / Optional / Tuning headers and tolerate missing optional parts. New Map makes a scene with the Map Rig, sky and lighting, ready to Play. README and DesignNotes point at the new flow.
   - Make the managers tolerant of missing parts, with Required / Optional / Tuning headers.
   - Cut every comment down to one line.
   - Update the README, DesignNotes and MapTools (or delete MapTools).

## Open for later

- Timeline and Cinemachine for the launch, arrival and wipe (Arcade uses them). For now, the existing code animation is kept and moved onto the prefabs.
