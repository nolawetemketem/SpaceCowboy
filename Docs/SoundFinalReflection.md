# Space Cowboy: Sound Design Final Reflection

@Nolawe Temketem · Dec 21, 2026

## Project overview

For this project, I designed the sound for my game, Space Cowboy. The work covers the bunker, the fighter engine, weapons, impacts, wrecks and race mode music. My goal was for audio to tell the player what is happening, where it is happening and how the ship is behaving.

## Sound sources

The sound set falls into four groups, each with a different job.

- **Environment:** bunker sounds that establish the space.
- **Ship:** dynamic fighter engine audio and the wreck sound when the fighter explodes.
- **Combat:** bullet sounds and impact sounds for collisions.
- **Music:** a score for race mode.

I implemented the audio with FMOD, integrated into Unity.

I pulled many of the sound effects from Freesound and edited them in FL Studio until they fit the world of the game. I synthesized others myself in FL Studio using the Serum 2 synthesizer, including the jet component of the fighter engine and some of the other engine sounds. The race music combines my own trumpet performance with a backing track, described in the creative decisions section. The Freesound clips are credited to their original creators.

To build the jet sound, I started with a sine wave in Serum 2. I layered several of them at different pitches, which creates dissonance and a wobble as the waves interfere with each other. I then shaped the result with EQ and rendered it as an audio clip, ready to import into FMOD.

## DSP

I did much of the mixing in FMOD, combining and balancing different audio clips.

The fighter engine is driven by FMOD parameters, one of the main ones being RPM. RPM is mapped to the linear velocity of the fighter’s Unity Rigidbody. As the fighter moves faster, RPM rises and FMOD’s AutoPitch changes the engine pitch. I chose this so the player can hear changes in speed.

I also used EQ and some compression on certain one-shots, such as the weapon and impact sounds, to keep them consistent in the mix. I cut some low frequencies to leave space for the music.

I also edited the engine sounds in FL Studio's Edison audio editor. I made loops of certain engine sounds so they could be reused, with each loop starting and ending on a zero sample and with matching waveforms at both ends, so the repeat has no click or seam.

## Spatial design

I spatialized sound effects, including impacts and wrecks, so the player can hear where events happen in relation to themselves. This turns sound into gameplay information, including for events outside the camera view.

I achieved this by attaching a spatializer to these events in FMOD. In Unity, I used FMOD Studio Event Emitters on the objects that make sounds and a Studio Listener to mark the player’s point of hearing, so each event is positioned relative to the listener. FMOD’s spatializer effect makes these sounds pan by direction and get quieter with distance. The race music is not spatialized and plays in normal stereo, so it stays steady as a background layer while the effects move around the player.

## Creative decisions

I treated sound as feedback first and atmosphere second. The engine is dynamic because a single unchanging loop would not communicate changes in flight. Impacts, which are collisions, and wrecks, which happen when the fighter explodes, each have their own audio so players can tell these events apart.

Artistically, I wanted sounds that fit the world of the game. For race mode, I chose jazzy music with some swing, which gives the space cowboy setting a loose, stylish feel and sets race mode apart from the rest of the game.

The race track is part original composition. I performed the trumpet myself, over a backing track called “C-Jam Blues - Backing Track / Play-along” by QGVideos, a 115 bpm jazz track in C. The backing track is third-party material and is credited to its creator, QGVideos. I did the trumpet performance and the mix.

I mixed the trumpet with the backing track in FL Studio. I used a parametric EQ with a radio-style setting on the trumpet so it sits inside the mix as if it were played live with the band, instead of sitting on top of it.

The project draws on sound design, dynamic audio, spatial audio, FMOD middleware and implementation, and original composition and studio-recorded audio from the course.

## Technical challenges

The hardest part of the project was learning to use FMOD. I hit several walls along the way.

First, I struggled to organize all the fighter sounds in one place. Second, I had to learn when a sound should be a one-shot and when it should be dynamic audio. That decision shaped how I built the engine, which became a parameter-driven event, while the bullets and impacts work as one-shots. Third, I had to work out how to use FMOD and Unity together efficiently, including how to organize the project.

Working through these problems is the area that went beyond my earlier coursework. I moved from basic playback to building adaptive audio with middleware. To solve the organization problem, I built the fighter sound from four separate component events: a jet, an engine, a motor and an atmosphere layer and tuned each one until it sounded good on its own. I then combined them into a single meta event, so the whole fighter could be controlled from one place. The atmosphere component is currently toggled off.

## Evaluation

The project’s strength is its range: environment, ship, combat and music each have a clear role in the game. Together they make player actions and their results easier to hear.

With more time, I would add more variations to frequently repeated sounds and refine the mix during heavy combat. I would also test with new players on both headphones and speakers, to check that they can locate impacts.

I was the only tester. I tested the game repeatedly by playing it myself, which means I haven’t yet checked how other players hear it. That is the biggest gap in my process.
