# Space Cowboy

![Racing through The Sewer](Docs/Screenshots/race.jpg)

## Short Project Description

Space Cowboy is an arcade flight game about agile starfighters, made in Unity 6. You live in a bunker in space, launch your ship to other worlds, and compete there in races, dogfights and capture the flag, against bots or with up to four friends in split screen. The look is a late-'90s anime space western inspired by *Cowboy Bebop*: flat cel shading, ink outlines, hazy air and a glowing amber interface.

| | |
|---|---|
| **Engine** | Unity 6 (6000.3.30f1), Universal Render Pipeline, C# |
| **Modes** | Training, Race, Dogfight, Capture the Flag |
| **Players** | 1–4 in local split screen, with bots in the empty seats |
| **Input** | Keyboard or controller, fully remappable |

## Video Demonstration

[![Watch the demo](Docs/Screenshots/home.jpg)](Docs/Video/space-cowboy-demo.mp4)

**[Watch the 3-minute demo](Docs/Video/space-cowboy-demo.mp4)**: the bunker menu, Training, Race, split-screen Dogfight and Capture the Flag. It was captured in the running game with a scripted autopilot at the controls. It has no audio, because the game doesn't have sound yet.

## Images

| | |
|---|---|
| ![The bunker and main menu](Docs/Screenshots/home.jpg) | ![Training in the Simulator](Docs/Screenshots/training.jpg) |
| *The bunker: home and main menu* | *Training in the Simulator, with boost rings and targets* |
| ![Split-screen dogfight](Docs/Screenshots/dogfight-split-screen.jpg) | ![Capture the Flag](Docs/Screenshots/capture-the-flag.jpg) |
| *Two-player split-screen Dogfight* | *Capture the Flag in The Sewer* |

---

# Report

## Introduction

Space Cowboy began as a space-western sports game, in which hovercraft pushed a ball into a goal. It has since become a competitive flight game about agile ships that can move in any direction.

Three goals guided it:

- **Make flying feel good.** Clean, responsive movement was the first priority, and everything else is built on it.
- **Bring people together.** It should be easy to pick up and play with friends, while leaving room to get better.
- **Build a world with character.** The look and tone come from *Cowboy Bebop*, especially Ed, a playful young technologist who experiments, breaks things and keeps learning. The game is inspired by the show and doesn't retell its story.

## Methodology

I built the game in stages, playing each one before adding the next.

| Date (2026) | Stage | What was built |
|---|---|---|
| Oct 30 | Prototype | A hovercraft in a desert arena |
| Nov 4 | Look | Custom toon shader: flat light bands, hard shadows, ink outlines |
| Nov 10–12 | Flight | Pitch, yaw and roll, shooting with an aim cursor, remappable controls |
| Nov 18 | Game systems | Menus, lobby, matches, bots, maps and HUD |
| Nov 23 | Race mode | Laps, boost rings and targets that give power-ups |
| Dec 1 | World | The bunker menu, and launches and arrivals between maps |
| Dec 6 | Architecture | Content moved out of code and into Unity scenes and prefabs |
| Dec 12 | Polish | Split screen, momentum and gravity, gun heat, easier targets |

**Flight.** The ship is a physics body. Its wings hold it up by airspeed, so slowing down makes it sink, climbing costs speed and diving gains it. Each map sets its own gravity.

**Game modes as experiments.** Race, Dogfight and Capture the Flag share the same flying, shooting, rings and specials. Putting those pieces in different frames was a way to find out which one is the most fun.

**Fighters.** There are seven: Spy, Phantom, Hopper, Sniper, Tank, Racer and Hacker. Each has its own special, charged by destroying three ships or targets in a row.

**Look.** The shaders are written for this project, and every color comes from one shared palette. Scenery is slightly faded, so ships, rings and targets stand out.

**Structure.** The home scene and each map are separate scenes with a small manager. Ships, effects and menus are prefabs that can be edited in the Inspector.

More detail is in the [design notes](DesignNotes.md), the [restructure plan](RESTRUCTURE.md) and the [mood board](SpaceCowboy-MoodBoard.pdf).

## What I Learned and Achieved

- **A complete, playable loop.** The game runs from the menu to a lobby, a launch, a match, results and back home, in four modes, with bots and split screen.
- **Game feel comes from tuning.** Momentum, gravity, turning speed and camera lag all affect each other, and small changes to any of them changed how the ship felt to fly.
- **Building a visual style in code.** I went from a first toon shader to a full look with outlines, haze, glow and holograms.
- **Structure matters as a project grows.** Early on, code generated most of the content, which made it hard to edit by hand. Moving it into scenes and prefabs made the game easier to keep building.
- **Players find what the developer can't.** Watching people play showed me problems I had stopped noticing, and led directly to changes in the game.

## Audience Response and Feedback

I shared the game in a class presentation, where people got to play it. They were **immersed and engaged in the flying and the competition**. They wanted to play, and saw it as something that could be expanded.

| What I heard or saw | What I took from it | Status |
|---|---|---|
| **The pitch controls confused some players.** Pushing up tips the nose down, and pulling down raises it. Others who had played flying games, and *GTA 6* in particular, said it made sense. | I agree with the second group: this is the convention for flying games, so I'm keeping it. Both directions can be remapped. | Kept |
| **Aiming felt inaccurate.** Players felt they were hitting targets while their shots passed underneath, which was a bad experience for them. | What you see has to match what you hit. A likely cause is the camera, which sits above the ship: a cursor lined up with a nearby target can still mean a shot that passes below it. | To fix |
| **Targets were elusive and punishing.** Players who couldn't destroy a target in time ran into it, which halted the game. | Going for a target shouldn't be punished. Targets now break in **one shot**, and also **break when you fly into them**, so you keep your speed. | Changed |

The target change was the most useful lesson. The punishment fell on players who were doing what the game asked of them, so removing it kept the race moving and made targets worth chasing.

**Next steps:** fix the aim, introduce the pitch controls to new players, add sound and music, give each fighter its own model, and add online play.

---

# Running the Project

1. Install **Unity 6000.3.30f1** with Unity Hub.
2. Clone this repository and open the folder in Unity Hub. The first import takes a few minutes.
3. Open `Assets/Scenes/Home.unity` and press **Play**.

You can also press Play in any scene in `Assets/Scenes/Maps` to fly that map in Training.

### Controls

| Action | Keyboard | Controller |
|---|---|---|
| Nose down / up | W / S | Left stick up / down |
| Turn | A / D | Left stick |
| Accelerate | Space | RT |
| Brake, reverse | C | LT |
| Roll | Left / right arrows | Right stick |
| Quick 90° roll | Z / X | D-pad left / right |
| Fire | Enter | A |
| Special | E | X |
| Reset ship | R | View |
| Menu | Esc | Menu |

To change them, go to **Custom › Sensitivity & Controls**.

### Current limits

- Matches use The Sewer, and Training uses the Simulator. Desert, Sky Island and Underground City are in the project but switched off in the menus for now.
- **Online** is on the menu but isn't built yet.
- All fighters share one ship model.
- There is no sound in the game yet. The FMOD Studio project in [`FMOD/spacefighter`](FMOD/spacefighter) holds the work in progress, including engine, motor, jet and atmosphere events. It was made in FMOD Studio 2.04 and isn't connected to Unity yet, because the Unity project uses the FMOD 2.02 plugin.
