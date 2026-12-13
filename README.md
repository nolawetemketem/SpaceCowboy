# SpaceCowboy

An arena flight shooter with a late-'90s anime, space-western look, made in Unity 6 (URP). Agile fighters dogfight, capture flags and race across hand-built maps, in a world inspired by Cowboy Bebop.

## Progress Report

*Updated 2026-12-06*

### Work Completed

| Milestone | Date | What was built |
|---|---|---|
| Prototype | Oct 30 | Unity project, hovercraft prototype, desert training arena |
| Look | Nov 4 | Custom toon shader: flat cel bands, hard cool shadows, ink outlines |
| Flight | Nov 10 – 12 | Yaw/pitch/roll flight, boost, shooting with an aim cursor, remappable controls |
| Game systems | Nov 18 | Menus, lobby and map vote, matches, bots, four maps, HUD |
| Race mode | Nov 22 | Three-lap races with gates, boost rings and power-up targets |
| Restructure | Dec 6 | Editor-first project: Home and map scenes, prefabs instead of code-built content, Input System, folders by feature |

- **Game modes:** Training, Dogfight (free for all, 1v1, 3v3), Capture the Flag (1v1, 3v3) and Race (free for all, 1v1). Matches last 5 minutes and end on a results screen.
- **Fighters:** six fighters (Spy, Phantom, Hopper, Sniper, Tank, Racer), each with its own special, charged by a three-kill streak. You pick one from a grid of cards in the lobby.
- **Maps:** Desert, Sky Island, Underground City and The Sewer, plus the white-box Simulator for training. Each map is its own self-contained scene; the game starts in Home.unity. Race courses are laid out automatically on any of them.
- **Bots:** computer pilots fill empty seats. They chase, lead their shots, avoid walls, and in races follow the course and shoot targets for power-ups.
- **Look and feel:** a hazy, sun-bleached atmosphere: muted scenery against full-color ships, sun glare, bloom, film grain, a red Mars desert. The minimal HUD uses one color, amber. Ships explode into pieces and respawn as a wireframe hologram.
- **Settings:** sensitivity sliders and fully remappable keyboard and controller input, saved between sessions.

### Next Steps

**Short-term focus: iterate on game modes** to find the most fun framework for the mechanics that define this project: flight, shooting, specials and flying through rings. Dogfight, Capture the Flag and Race are experiments that put those mechanics in different frames. Each round is the same: playtest by hand, note what's fun, change one thing, and play again.

| Target | Goal |
|---|---|
| Now – mid-December | Iterate on game modes: playtest each with bots and friends, try changes to rules, scoring, maps and power-ups, and try blends of modes |
| Mid-December | Choose the framework (or blend) to build the full game around, and record why in the design notes |
| January | Polish the chosen framework: sound and music, unique fighter models, more maps, local split screen |
| Later | Online play with friends (choose a netcode approach), rendering optimizations |

### Project Screenshots

![Racing over the rooftops of Underground City](Docs/Screenshots/race-underground-city.png)
*Race mode, Underground City: amber gates mark the course, teal boost rings sit off the racing line, and yellow targets grant power-ups.*

![Racing over Sky Island inside its force-field sphere](Docs/Screenshots/race-sky-island.png)
*Sky Island: the floating island inside its see-through barrier sphere, with the cyan sky and hazy horizon.*

![Racing through the tube of The Sewer](Docs/Screenshots/race-the-sewer.png)
*The Sewer: racers and bots fly through a giant ring-shaped tunnel, chasing the next gate.*

## Working on the project

- Press Play in `Assets/Scenes/Home.unity` for the full game, or in any scene in `Assets/Maps` to fly that map in Training.
- New map: Space Cowboy ▸ Maps ▸ New Map… makes a scene with the Map Rig, ground, start spot, team spawns and flag spots.
- Ships, UI and effects are prefabs in `Assets/Prefabs`; tuning is in each component's Inspector fields. See RESTRUCTURE.md for the layout.
