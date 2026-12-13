# Space Cowboy: Design Notes

Everything you've said about the game so far, in one place: your vision and scope docs from the web project, what you decided while we built the Unity version, and your newest ideas.

Last updated 2026-11-23.

## Current focus: find the most fun framework (2026-11-23)

**Short-term plan:** iterate on game modes to figure out which framework makes the mechanics you like about this project the most fun. The modes built so far are experiments, not the final game: Dogfight, Capture the Flag and Race each put the same pieces in a different frame.

**The pieces being tested** (all built, shared by every mode):
- Flight: yaw, pitch and roll, boost, speed and handling.
- Shooting: lasers with an aim cursor, leading shots.
- Specials: one per fighter, charged by a three-in-a-row streak.
- Rings and objectives: flying cleanly through rings, gates and goals.
- Maps: open sky (Sky Island), tight streets (Underground City), a closed loop (The Sewer).
- Bots, so a mode can be tried with a full lobby before friends are available.

**How to iterate:**
- Play each mode by hand, alone with bots and with friends, and note what's fun, what's flat and what's confusing.
- Change one thing at a time (rules, scoring, map, ring placement, power-ups, specials) and play again.
- Try mixes as well as the three modes, such as rings and races inside a fight, or flags with power-up targets.
- Keep what works and cut what doesn't; write each round's findings here.

**Questions to answer:**
- Is the fun in the fighting, the flying, or the two together?
- Which mode makes you want to play again straight away?
- Which mechanics feel essential, and which only add noise?
- What's the best match length, and how many players does a match need?
- Which framework best fits the social goal: bringing friends together, in person or online?

**Afterward:** pick the framework (or a blend) to build the full game around, then polish it: sound, music, unique fighter models, more maps, split screen and online play.

## The game

**New direction: a multiplayer, competitive arena shooter** with thematic and narrative elements. Agile spaceships fight each other and use abilities, in space, a sphere or a box. The goal is **capture the flag**; the ball and the 0-0 scoreboard have been removed from the game. Earlier notes below describe where the idea started, as a ball sport.

- **Shooting:** one system that can apply to many ships, each with its own weapon stats.
- **Aim:** a cursor showing where the bullets will go.

Where it started: a space-western sports game. You pilot a hovercraft and score on the other side's goal. It's a familiar ball-and-goal sport plus "my 10%": a late-'90s anime look, hovercrafts instead of cars, and a world Bebop fans will recognize, **inspired by, not copied from**, the anime.

- More playful than Rocket League, which takes a lot of practice to get into. Still skill-based, with fantasy mechanics: "not just cars pushing a ball."
- "Not rewriting the whole gaming experience": a familiar sport with a few distinguishing mechanics.
- Development has moved from the web prototype to Unity. The Unity game is now the main version.
- **Bigger goal:** this becomes your capstone, a complete game that brings your CS, graphics and creative skills together. You want to understand every part of the code.
- **Social goal:** "that social aspect, to bring people together."

## Who it's for

Anime fans, Cowboy Bebop fans especially, who want to play with friends, in person or online.

## Inspirations

- **Show:** Cowboy Bebop, especially Ed. Akira for the late-'90s anime look.
- **Gameplay:** Rocket League, Quidditch, Racket Rivals (Roblox), wings.io.
- **Shader:** Messenger (https://messenger.abeto.co).

## Why Ed

- Ed is a Black character, and Black representation in anime is rare. You connect with her.
- She's a young creative technologist who experiments, sometimes breaks things, keeps learning and has fun: "that's what technology should be about."
- She's the hope and lightness of a crew carrying trauma, someone whose impact you only fully feel once she's gone.
- In the show she pilots crafts with a controller, which ties directly to the core mechanic.
- Ed is the starting point, not necessarily the center of the whole project.

## Tone

**Playful and dark.** Ed's joy alongside the show's weight and melancholy. Bebop is a space western with serious moments; it feels real. Made with love for the anime and its fans.

## Look

**World shading:** keep Messenger's techniques and swap in a Bebop palette.
- Flat cel bands (2–3 light bands), not smooth gradients.
- Solid, hard-edged, cool-toned shadows.
- Ink outlines with slightly uneven thickness.
- Hand-drawn wobble and posterized edges (not built yet).
- Painterly textures (not built yet).
- Moodier and higher contrast than Messenger: warm neon against dusky space blues, film grain, a jazz-noir feel.

**Palette:** CRT black, amber, phosphor green, device teal, emoticon yellow, blush red, sunset red, and **deep dark purple** (one of your favorite colors). Purple is for dusk and night skies, shadows, and rim light on dark surfaces, so black reads as purple-black.

## Interface: Ed's tech

The world is space-western; the interface feels like Ed built it. Free, playful, chaotic, joyful.

- UI framed inside a chunky teal device, with rounded corners and speaker dots.
- CRT screens with glowing amber typewriter text, binary columns and green phosphor.
- Alert panels in bold condensed caps with big kanji.
- An LCD clock or readout.
- Floating yellow emoticons with black outlines and red blush, tilted and layered.
- Dense and a little chaotic, not neat and corporate.
- Fonts: Courier Prime, Oswald, VT323.

**Emoticon details:**
- Speech-bubble "chin": a sharp point with a flat, straight top edge running out sideways from the circle; the lower edge sweeps back into the circle.
- Eyes: a sideways comma: a solid black circle with a tapered curl arcing up and over, all one black shape.
- Grin: closed arched eyes with tapered ends, blush right under them, a wide D-shaped mouth with big white teeth.
- Smirk: the same comma eyes, two blush ovals, a small angular mouth.

**Full main menu (later):**
- Holographic and translucent, like the holograms in the show. Not a solid black screen.
- The menu floats over a real 3D world.
- Ed's paper pinwheel is mounted in that world, spinning in the wind behind the hologram, as a nod to her departure.
- Pinwheel look: handmade folded paper, four pink blades with lighter fronts and darker folded flaps, curled tips, a small pin, a thin pale stick. Spinning, it blurs into a soft purple-pink disc with a red streak cross.
- Menu on the left: mode select and start.

## Flying and handling

**New direction: an agile, omnidirectional spaceship.** You're imagining fights in space, inside a sphere or a box, with no fixed "down." It's less of a hovercraft now. Get this movement feeling right first, then build on it.

- The left stick (W/S on keyboard) pitches the nose: stick up is up, stick down is down. Mixed with left and right, it makes diagonals.
- Accelerate on the right trigger, decelerate on the left trigger, so you go forward and back with just those two, in any direction.
- That leaves the face buttons free for attacks, specials and gun abilities.
- **Quick flips on the right stick** (arrow keys on keyboard). Up and down rotate around the ship's own X axis; left and right rotate around its own Z axis. A flip is a set move that plays out in full, not a value you steer. A flick or tap is 90°. Holding it is 180°, and so is a double-tap.
- The right stick no longer moves the camera, because camera look doesn't add anything to the gameplay.
- **Roll and flips (2026-12-08):** on a controller, the right stick rolls continuously and fast (it settles on the nearest quarter turn when let go); the d-pad's left and right do the 90° roll flips (hold for 180°). Keyboard: left/right arrows roll, Z/X flip.
- **Gravity is the space's, not the object's (2026-12-08):** everything in a map feels its `gravity`: ships, wreck pieces (they used to fall at their own fixed pull, even in the zero-g Simulator; now they burst and float there, drifting slowly, then dissolve) and anything physics moves (`Physics.gravity` follows the map). New falling things should read the map's gravity too.
- **Momentum (2026-12-09):** let go of the throttle and the ship keeps flying: the wings hold it up by airspeed (full at `liftSpeed`), not by the throttle, so it only sinks and noses down as it slows. Air drag grows with speed² (like the Arcade version), so speed carries a long way (`airDrag`, `coastDrag`, `settleDrag`). Steering stays quick, but scales with speed: ×1.25 nearly stopped, ×0.65 at top speed, so fast turns are wider (`slowTurnBoost`, `fastTurnShare`); roll isn't affected.
- **No boost button (2026-12-08):** the player's boost (and its hidden cooldown) is gone; speed is the throttle, plus boost rings and the Racer's nitro.
- **Gun heat (2026-12-08):** no aim assist. Holding fire heats the guns (a ring round the cursor, teal to red); 7 s of nonstop fire overheats them: a forced 1.5 s stop (ring flashes), then they cool and you can fire again at any point. Bots share the same rule. Tune `heatLimit`, `coolTime`, `overheatPause` on ShipWeapon.
- **Gravity per map (2026-12-08):** each map's ArenaMap sets a heavy, arcade-style pull (Simulator 0, Sewer 9.81 = Earth, Underground City 30, Desert 45, Sky Island 60). The wings hold you by airspeed; slow down and you drop and the nose tips into a dive. Climbing costs speed, diving gains it; hard hits on scenery or the ground (falls too) do damage. The Hacker's Cyberattack jams nearby enemies' controls for 5 seconds.

The notes below are from the hovercraft version. The Space Flight checkbox on the HoverCraft component switches between the two.

Your #1 priority is that maneuvering feels clean.

**What you wanted the hovercraft to feel like:**
- Floaty, like a hovercraft floating in space, not a car.
- Easy-to-understand controls, on both keyboard and controller.
- Full X, Y and Z range of motion.
- A slight punishment for hitting things, without disorienting the player.
- Turning must not slow the craft down.
- Default forward speed should feel fast.

**Rise and fall (replaced the jump):**
- Hold Space to rise. The nose tilts up, so you can see the craft is climbing.
- Hold C to fall. This must feel like the jets cut out and gravity takes the ship, not like the ship pushing itself down.
- The drop should be quick, so you can adjust fast and do unique movements, without feeling crazy.
- The nose dips only very, very slightly while falling.

**Ship rules:**
- The ship never phases through the ground. If it hits the ground, it collides.
- No wing animation on turns; a jet doesn't do that. Braking opens the engines.
- **No flame or thruster effects.** Each plane model will be different, so effects like that don't belong on the shared craft.

**Camera:**
- Follows on its own, so the player never has to manage it.
- Keeps your lerp: the camera lags behind and catches up, which gives movement a dynamic feel.

**Craft stats:** one clean control scheme with a high skill ceiling. Each craft differs by stats (speed, power, agility, acceleration), for example heavier with more power, or lighter with less.

**Default controls (the player can remap all of these):**

| Action | Keyboard | Controller |
|---|---|---|
| Nose up / down | W S | Left stick |
| Turn | A D | Left stick |
| Accelerate | Space | RT |
| Brake, reverse | C | LT |
| Fire | Enter | A |
| Flip 90° | Tap an arrow key | Flick the right stick |
| Flip 180° | Hold or double-tap an arrow key | Hold the right stick |
| Reset ship | R | View |

## Ships and characters

- Each hovercraft is inspired by a Cowboy Bebop character and modeled on the show's crafts.
- Each craft has a **special** with a cooldown and an **ult** with a longer cooldown. Both should reflect the character.
- **Ed's craft:** light, agile, fast and slippery, with less power, matching her personality and build. Playful, inventive, a bit chaotic, joyful.
- **Ed's special idea:** hack or stun other players' crafts.

**New ability ideas (2026-11-09):** small, short abilities that differ by ship and personality:
- Invisibility
- Force field
- Speed boost
- Shockwave that stuns nearby ships

## Game modes

**Ball and goals (the original Training, since removed; the goals remain for capture the flag):**
- Solo practice with one craft, a ball, two goals and two separate goal counts.
- The ball respawns in the middle after a goal; the craft stays put.
- No walls in Training. R and B resets are for Training only; matches won't have them.

**Capture the flag (new idea, 2026-11-09):**
- Collect the flag by hitting or passing through a specific chamber or goal.
- To end the game, carry it through your own goal.
- If your ship is hit while carrying the flag, the flag can drop near the ship's body.
- Ships are destroyed in one hit.

The last two points come from a garbled part of your message ("the flag can fall half ear ship's body, as well as ensuring that ships one shot and destroyed"), so check they match what you meant.

**Match formats and play:** 1v1, 3v3, local split screen, and online with friends. A CPU opponent is possible, low priority.

## Arenas

1. **Desert (built first):** references Session 17, "Mushroom Samba": an abandoned field with posts as goals, cactuses, a watermelon stand, and a train. Your Unity desert packs add more variety than the web game's cactuses.
2. **Water:** hovercrafts skim over animated water.
3. **City:** evokes one of the anime's cities.

## Later ideas

- Wall climbing: the hovercraft sticks to and drives up steep slopes and walls, Rocket League style.
- Sideways rotation and flips.
- Design a HUD slot for abilities; the old "SPECIAL // COMING SOON" placeholder has been removed.
- **Maps and modes (built):** every map is a self-contained scene in Assets/Maps with a Map Rig (ship, camera, sun, HUD, floating TV, MapManager); the game starts in Home.unity. The original desert Training arena is the first map, Desert Training, unchanged. Each map has an ArenaMap that marks the player start, team spawns (1v1, 3v3), flag spots and the play area. Space Cowboy ▸ Maps ▸ New Map makes a ready-to-edit map; any scene saved in Assets/Maps appears on the menu by itself. To test a map, open its scene and press Play (it runs Training). (The menu has since moved to the bunker; see Menu and world flow.)
- **Matches (built, solo test):** LOCAL › DOGFIGHT (free for all, 1v1, 3v3) or CAPTURE THE FLAG (1v1, 3v3) › 5/10/15 minutes › map (capture the flag lists only maps with flags) › fighter. Dogfight: most kills when time's up wins (team total in 3v3), no flags. Capture the Flag: first to 3, else most captures at time, a tie goes to sudden death (next capture wins). Destroyed pilots respawn at their team's spawn points. The end screen flies in on Ed's floating TV (the winner as its title), showing every pilot's kills, deaths, K/D (and flags), with PLAY AGAIN or MAIN MENU. The other seats are computer pilots (see Bots below). A hard crash (over half top speed) drops a carried flag; a dropped flag can't be grabbed back for 2 seconds.
- **Fighters and specials (built):** SPY, PHANTOM, HOPPER, SNIPER, TANK, RACER, all on the same ship model for now. A 3-kill streak without dying charges your special; the SPECIAL button (X on a controller, E on the keyboard) uses it whenever you like; dying loses the streak and charge and cuts a running special short. Spy: enemies marked through walls, 30 s. Phantom: see-through ghost that flies through walls (not out of the map) and bullets miss, 30 s. Hopper: two linked portals (press, then press again for the exit), 30 s, team can use them. Sniper: one beam that destroys what it hits. Tank: rams destroy ships for 30 s, plus a shield equal to its health that lasts until shot away. Racer: a 30 s tank of nitro, hold to boost. Specials work in Training too (on the practice targets).
- **Capture the flag (built, solo test):** any map whose ArenaMap has both flag spots plays it. Each base is a big glowing ring (amber, teal) with its flag in the middle and a beam of light above. The rings float in open sky and their rims are solid: you have to fly cleanly through the middle. Taking their flag means towing their banner behind your ship on a rope, like a banner plane. Fly through your own ring to score, only while your own flag is home. Destroyed while carrying: the flag drops; your team touching it sends it home, the enemy can grab it, untouched it goes home after 15 s. R sends a carried flag home. The HUD shows the score as two bare amber numbers and a hollow diamond on where to go next, with no words. For now you're the only ship, on amber.
- **Capture the flag maps (basics):** Space Cowboy ▸ Maps ▸ Make Capture-the-Flag Maps builds them. Sizes: goals ~2000 apart, about 15 seconds at full speed. Sky Island: a big floating island above the clouds, a goal floating in the sky past each end, inside a see-through force-field sphere. Underground City: a rock dome over a placeholder block city, a flag at each end of the main street. The Sewer: you fly inside a giant ring-shaped tunnel, bases on opposite sides, two ways round. Their shapes (island, clouds, barrier, city, tube) build themselves from Inspector numbers.
- **Controls and settings (built):** two tabs, SENSITIVITY and CONTROLS, each fitting on one screen with no scrolling (switch with Tab, LB/RB, or a click). In game language rather than device language. Sensitivities run 0 to 10 and apply to every device: up/down, left/right, thrust, brake, and dead zone. On the CONTROLS tab, every mechanic can be remapped: select it, press the new key or controller input, confirm. If another mechanic already uses that input, the two swap. Esc and the controller's Menu button always open and close the page and can't be remapped. It's on the start menu and opens during Training. In Training it also has a MAIN MENU button that takes you back to the start menu. The game doesn't pause; the ship coasts while it's open. Everything is saved between sessions.
- **Destruction and respawn (built):** a destroyed ship or target bursts into pieces with a flash, the pieces fall and bounce on the ground, then each one turns to a hologram and disintegrates. The ship then returns as an LED-green wireframe of its own model: lines trace along the mesh's edges from corner to corner, starting under the ship, a faint glow fills in between them, and the real ship takes over as the grid fades. It can't be hit until it's solid. The camera never cuts: it glides from where you died to behind the respawned ship (FollowCamera Glide Seconds). Works for any model with Read/Write turned on in its import settings. Everything both effects need is made while the game loads, so neither stalls play. For testing, K blows up your ship in Training (editor and development builds only).
- Goal celebration effects and sound.
- Rendering optimizations: culling far-away and off-screen objects, level of detail.

## Open questions

**Capture the flag:**
- What exactly makes you lose the flag?
- Do destroyed ships respawn?
- Where are flags positioned?

**Abilities:**
- Are the new short abilities the same thing as each craft's special and ult, or a separate system?
- Which ability goes with which character?

**Bigger picture:**
- Which Bebop crafts come next (Spike, Jet, Faye, Ein?), and their specials and ults.
- Netcode approach for online play.
- Whether a public or commercial release should use original characters "inspired by" Bebop.

## Keep in mind

- Don't retell the anime's story.
- For a public release, draw original emoticons and text in the show's spirit. Don't trace or copy show frames.
- Avoid generic AI-app styling.

## Menu, lobby and HUD (2026-11-17)
- **Menu:** (superseded 2026-11-27 by the bunker home menu and the floating in-game menu; see Menu and world flow.)
- **Lobby:** after Local › mode › size, you're in a lobby. Every match is 5 minutes (no length choice). Three maps that fit the mode are up for a vote; choosing one is your vote (and means you're ready), and the counts show beside each. The match starts once everyone has voted, or when the 30-second countdown ends. The most votes wins, with ties settled by chance. The dummies vote by themselves after a few seconds. (Your fighter is picked in CUSTOM, before the lobby.)
- **HUD, minimal and almost wordless:**
  - No kill, special or flag pop-up messages.
  - The streak ring around the aim cursor fills a third per kill in a row. It pulses yellow when the special is ready and runs down while the special is going. It shakes red if you press Special too early.
  - Kills show through the red hit marker and the explosion.
  - The score and clock are bare amber numbers: yours bright, theirs dim. In sudden death the clock blinks a red 0:00.
  - One color: the HUD, the results table and every laser are amber. Team colors stay only on the ships, flags and rings, where they tell friend from enemy.
  - In capture the flag, a diamond marks where to go next.
- **Play area:** a map with walls (a barrier sphere or ring tube) is whatever's inside those walls. The play-area box only counts for open maps. This fixed the Phantom freezing on the flag maps.
- **Bots:** the empty seats are computer pilots (`BotShip` builds them, `BotPilot` flies them). Training has the same bots as a free for all: five of them, everyone against everyone, you included, with nothing scored. Each one chases the nearest enemy, leads its shots and fires in bursts. It breaks away rather than ramming, keeps off the ground and walls, and patrols when nobody's around. Bots are a bit weaker than you (7 shots/s, 6 damage, looser aim). They can't see a Phantom ghost. They never pass through walls or leave the map: before each step they check for walls and the map's edge and slide along instead (they're moved directly, not by physics). Near the edge they head for the nearest middle of the map (`ArenaMap.Inside`): the tube's middle line in The Sewer, not the donut's hole. They don't use specials or go for flags yet.
- **Getting hit:** the screen's edges flash red with each hit and stay faintly red while you're low. Health comes back (12/s) after 5 seconds without being hit. No health number.

## Look: hazy, sun-bleached air (2026-11-18)
- **Goal:** a bright day reads through the air itself: heat and humidity scatter the light, so the picture is hazy and faded, shadows are filled in, the sun glares and bright things bloom, like an old animated film shot through warm air.
- **Bleach:** everything that isn't tech loses about a third of its color (ground, rock, buildings, plants). Tech keeps full color so it reads against the scenery: ships, the menu screen, barriers (`Palette.TechToon`, the toon shader's `_Tech` switch). Signals (team colors, lasers, the HUD) aren't toon materials and keep their color too.
- **Haze:** two parts, both cartoon. (1) Haze clouds (`Haze.cs`): puffy cartoon cumulus of dust drifting low over each map's ground: toon-shaded with flat bands, ink outlines and soft lavender shadows, paler than the haze color. Each is one living shape (a ball pushed out into big rolling bulges plus slow noise, flattish bottom) that keeps churning. They drift on the wind and follow the ground's height; at the map's edge one shrinks away and puffs up again elsewhere. They're solid and bouncy: flying into one springs you back out (90% of the speed you hit it with, at least 35) and the cloud wobbles like jelly. It's a bump, not a crash (no flag drop, no ram). Their collider follows the changing shape (its rounded hull, updated twice a second). Bots steer around them like walls, lasers stop on them, and a fighter behind one is hidden from bots (`Haze.Hides`, checked in `BotPilot.CanSee`), so they're cover. (2) Distance haze on the scenery (`Toon.shader`, `ApplyHaze`): thick near the ground, thinning with height, so distant mesas fade and the air up high is clear. The sky is a plain gradient. Tune: cloud count, size, height and bob on `Haze`; `hazeStart`, `hazeEnd`, `dustHeight` in `Atmosphere.cs`.
- **Glare:** the sky draws the sun (or moon) where the main light comes from: a disc brighter than white with a wide glow, which the bloom spreads; faint lens flares come off it.
- **Film:** full contrast, a warm cast by day and a cool one at night, a light vignette and film grain.
- **Your ship:** a bold red hull with gunmetal engines, the strongest color on screen (bots never use red).
- **Mars:** the desert is red ochre and rust (dunes, crests, hollows, mesas), not yellow sand.
- **Where:** the sky and haze colors are `Palette.DaySky` and `Palette.NightSky` (overhead, above the horizon, horizon/haze, color cast); `Atmosphere.cs` (on the TimeOfDay object) holds the bright-day and night numbers; `GradientSky.shader` draws the sun; `Toon.shader` does the bleaching and shadow lift.

## Race mode (2026-11-22)
- **Menu:** LOCAL › RACE › free for all (you + 5 bots) or 1v1, then the usual lobby map vote. Any map but the simulator can host a race.
- **Update (2026-12-08):** races are on The Sewer only for now. Laps count by distance flown round the tube; the rings are optional: one kind, big orange, each a boost when you fly through. The teal boost rings and the in-order gates are gone. No objective marker in a race; the rings (orange) and drones (yellow) glow and light up the tube. Every ring in every map and mode glows (the Glow component, also on the Simulator's rings). Desert, Sky Island and Underground City are switched off for now (`Maps.Off`). (Points below about gates and the oval loop are the old design.)
- **Course:** laid out by the race itself on whichever map won the vote (`Race.cs`). The Sewer: 12 gates around the tube. Other maps: a 10-gate oval loop around the middle, as wide as the map allows, rising and dipping, each gate lifted clear of buildings and kept inside the walls. Three laps; the first gate is the start/finish line.
- **Gates:** amber rings flown in order; only counts flown through the right way. Your next gate glows, the one after is dim, the rest faint; the objective diamond points at your next gate.
- **Boost rings:** small teal rings off the racing line (alternating sides) between gates. Fly through for a kick (pushes like your boost without using it).
- **Targets:** yellow drones beside the course. Shoot one for a random power-up, used at once: NITRO (a long kick, teal edge flash), SHOCK (slows the racer just ahead to half speed, yellow; red flash if it hits you), SHIELD (blocks the next shock, amber). Leading, a shock becomes nitro. Targets come back after 8 s. Three in a row charge your fighter's special, like kills.
- **No fighting:** all racers are on one team, so lasers only hurt targets.
- **HUD:** place out of racers at the top (bright/dim), LAP n/3 under it; 3-2-1 countdown with everyone held still. The count starts only once the camera has finished swooping down behind your jet.
- **End:** when you finish (or after 7 minutes). Results show each racer's place, finish time (— if not finished) and best lap.
- **Update (2026-12-10):** one race mode, no sizes: LOCAL › RACE goes straight to the lobby, and the local players fill the grid's first seats, bots the rest (6 racers). The race ends once every racer (bots too) has finished, or after 7 minutes; a local player who finishes sees their place big for a moment and flies on. In split screen every player's view gets the results TV (copies read "P1 CHOOSES"), and only player 1's devices can pick PLAY AGAIN or MAIN MENU.
- **Which way (2026-12-10):** slight cues for each local racer: a small diamond over your next ring (the HUD's objective marker, pinned to the screen edge when it's behind you), and WRONG WAY blinking in red in place of LAP n/3 after you've faced back down the tube for 0.8 s.
- **Bots:** follow the gates, turn for a target ahead if the next gate isn't close, fire quickly at targets; a bot that misses a gate loops back behind it and comes through properly. They get boosts, nitro and shocks like you.

## Menu and world flow: you're a space cowboy (2026-11-27)
The game presents itself as a world: you live in space and travel to planets (maps) to compete with your jet. Sketches: start screen, launch, arrival.

- **Log on → the bunker.** A space bunker (hangar open to space) is home and the main menu. Full screen, not on the floating TV: the title and options on the left (TRAIN, LOCAL, ONLINE, CUSTOM), your ship parked on its pad on the right, space outside. The hangar is kept snug around the ship so the jet reads big. Built as a greybox in code for now; real art later.
- **CUSTOM:** everything about you and your ship, decided before you queue: which fighter (and its special/abilities), controls, and later anything else about the ship and the experience. The fighter pick moves out of the lobby.
- **Lobby:** map (planet) vote + countdown, in the bunker while your ship waits on the pad. No READY: being in the lobby means you asked for a game, so your vote is your ready; it starts once everyone's voted or the countdown ends. No fighter pick there any more.
- **Launch:** when the lobby's ready, the ship leaves the bunker and shrinks off into deep space; then a wipe.
- **Travel:** a hard-edged diagonal wipe (amber look) onto a bold retro title card naming the planet you're heading to, with a small loading pulse. It stays up until the planet has loaded.
- **Arrival:** a second wipe opens on the planet's start spot; your ship flies in to its place; then 3-2-1 and play.
- **Training:** a simulator: a white-box map, as if you're training in your ship's simulator. (Training in open space around the bunker is an idea to try later.)
- **Desert:** no longer the training area; it's a regular map (planet) for matches.
- **No SETTINGS (2026-11-27):** time of day isn't a player choice: it always follows the clock (day 6:00–18:00). Space (the bunker) is always in daylight. The simulator is lit like a bright room (indoors, below). Maps may get their own day/night later.
- **The floating TV menu = the in-game menu:** press Esc / Menu during play and Ed's screen rises in from below the view on its thrusters, hovers with RESUME, SENSITIVITY & CONTROLS and MAIN MENU, then launches up out of view when you leave it. The game keeps running behind it.
- **Built (framework, 2026-11-27):** the game starts at home in the bunker (Home.unity: the Bunker prefab, a greybox hangar far above every planet), with the full-screen home menu (Home Menu prefab, run by HomeManager). TRAIN / a match: the ship launches out of the bay and shrinks into space, the wipe and title card cover the screen while the planet loads (`Wipe.cs`), then the wipe opens on the start spot, the ship flies in on a curve and settles, then 3-2-1 (a race uses its own countdown). MAIN MENU (in-game or results) wipes back home. CUSTOM: FIGHTER (grid, saved) and SENSITIVITY & CONTROLS; no SETTINGS; the in-game menu is the floating TV. The lobby has the map vote and READY only. TRAIN goes to the Simulator map scene: a white grid room with blocks, pillars and rings, clear air (no haze), training bots. The desert is now the map "Desert", up for the vote like the rest.
- **Ground checks:** `ArenaMap.GroundBelow` takes the highest surface at or just under a spot, so a ceiling overhead (the simulator) is never mistaken for the ground. (It had pushed the camera and bots up against the simulator's ceiling.)
- **Camera and walls:** the follow camera never goes through anything solid: a wall, pillar, building or cloud between it and the ship pulls it in front (`FollowCamera.InFrontOfWalls`).
- **Arrival, smooth:** after the fly-in the ship is held perfectly still (out of the physics) through the 3-2-1, so neither it nor the camera jitters; it's handed to you on GO.
- **Bunker scale:** the hangar is half the earlier size around the ship (about 2.3 ship lengths wide, 1.1 tall), the pad just around the jet, and the home camera close in (about a quarter of the old distance).
- **Indoor maps (the simulator):** an ArenaMap can be `indoors`: it's lit like a bright, evenly lit room, with light from overhead (not the outdoor sun's angle), shadows lifted so nothing goes dark, and never night. The outdoor sun and the clock don't touch it.

## Local split screen (2026-12-09)
- **Split screen (optional, LOCAL only):** player 1 is whoever ran the menu into the lobby. Every other attached device (keyboard and mouse as one, each gamepad) can join with A / Enter and leave with B / Esc while the lobby counts down, up to 4 players and the mode's seats. The number who joined sets the split: 1 = the whole screen, 2 side by side, 3 with player 1 across the top, 4 in quarters. Each player has their own ship, camera, HUD and input; bots fill the rest. Training and CUSTOM are always one player. Capture-the-flag flags are carried by player 1 only (`HomeMenu`, `MapManager`, `CraftInput.UseOnly`).
- **Local lobby:** only the players vote (no bot votes); player 1 uses the menu, players who joined move with up/down and vote with A on their own device, and everyone picks their fighter with left/right (player 1's is saved as in CUSTOM) (`HomeMenu`, `Lobby`).
- **Race targets:** destroyed in 1 hit by anyone (`Damageable.hitsToKill`); they had been starting at 100 health by mistake.
- **Training course (2026-12-09):** every map in Training gets a loop of glowing orange boost rings round its middle (`trainingRings` on MapManager, 8) and glowing yellow targets (`trainingTargets`, 8) that light up what's near them. The map's own glowing rings (the Simulator's) boost too. A target takes 1 hit, or breaks when you fly into it (you pass straight through, Mario Kart style), gives the shooter or rammer nitro and comes back after 8 s (`Practice.cs`).
- **One ring look (2026-12-09):** every ring is the thin, bright kind (rim 2.2 thick, `CaptureTheFlag.RingThickness`): race and Training rings, the Simulator's own rings (mesh rebuilt, glow brightness 1.4) and the capture-the-flag goals (still in team colors).
- **Wipe (2026-12-09):** the parked wipe's diagonal edge peeking in at the screen's sides shows in the bunker only; in a map it's hidden except while sweeping across (`Wipe.cs`).
