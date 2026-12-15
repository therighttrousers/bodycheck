# 083: Showing damage and health

Status: open. The signal faults for damage, hazard respawns, death, loading a saved game and starting from the title screen are settled and built (§2, §5), and so is continuous damage from lasers, with its sustained fault and the health bar's flicker (2.16, 2.17, 3.6, 5.2). Still open: what health is (§1), how a hit shows on the body (2.1), and how health and healing show on the body and in sound (§3, §4).

## Context

The inciting event (2026-12-12) was carving a first piece out of issue #137, damage and health. The issue asks for basic visuals, a HUD or health bar or a more ambient indicator, NPC health bars, and basic audio, such as an electrical buzz or pop. It also states a principle: show every change of the game's state in two ways visually and one way aurally. Advanced visuals and audio get an issue of their own, so what is chosen here must not prevent them.

Neil (2026-12-12): show damage and health diegetically where possible. At 320x240, a diegetic display of health is unlikely to be precise or quick to read. Smoke rising from the player, for example, gives only a rough idea of health, and takes a couple of seconds to read. So the HUD or overlays will probably be needed as well, but whatever isn't diegetic should be unobtrusive.

Constraints:

- A tile is 16 pixels, so the player, 0.8 by 1.8 tiles, is about 13 by 29 pixels. Its eyes are a few pixels each.
- The palette has 256 colours, with dither.
- Everything that moves has eyes ([high-level design](../designs/high-level-design.md#art-direction)), so eyes are something the player and every NPC share.
- The HUD already shows a save by playing an animation that an artist edits, and hides the element when it ends (`079`).

Two things are shown: damage, an event that lasts an instant, and health, a state that lasts. Healing, which starts after a delay standing still, is a change of the state that the player waits for.

## 1. What health is

- [ ] 1.1 Is health a few whole units, or a continuous amount? Options:

  - (a) A few whole units, such as 4. A hit costs at least one. A beam costs one for each interval it touches. Healing restores one at a time.
  - (b) A continuous amount, which each display shows at a few levels.

  (a) makes every display exact, even at low resolution, because each state looks different from the next. (b) allows finer tuning of damage, but a display at a few levels hides changes smaller than a level.

## 2. Damage

- [ ] 2.1 How is a hit shown? Candidates:

  - A burst of sparks, or an electrical arc, from where the hazard touched the body.
  - A flash of the body, for two or three frames, in one of the palette's light colours.
  - A pause of the game for a few ticks, a hit-stop.
  - A pop or a buzz, as the issue proposes.

  Leaning (Claude): sparks and a flash, with a pop. That is two ways visually and one aurally, all of them on the body that was hit, so they work for NPCs too.

- [ ] 2.2 How is the move to a hazard respawn shown (`080 §3.3`)? Candidates: the player breaks up into dither and disappears, the camera cuts, and the player forms again from dither at the hazard respawn. The dither is already part of the look, so this costs little art.

  The effect has two jobs: to tell the player that something bad happened, and to distract the player from the discontinuity of the move so that it is easier to accept.

- [~] 2.3 A fault of the hardware that the game pretends to run on, over the whole screen, at the hazard respawn. Neil (2026-12-13) proposed a fault in the VGA cable. The colour pass is already named for VGA's Mode X, so the fault is in the fiction's own hardware. A loose VGA cable shows faults that a player of the 1990s will recognise:

  - A colour pin (1 to 3) loses contact, and the picture loses its red, green or blue.
  - Horizontal sync (pin 13) is lost, and the scanlines shift sideways and tear into slanted bands.
  - Vertical sync (pin 14) is lost, and the picture rolls, with the black bar of the blanking interval rolling through it, until the monitor locks again.
  - A poor cable rings, and a faint copy of the picture appears a few pixels to the right.

  Neil: almost any full-screen effect that is moderately large disrupts visual processing enough to cover the move. It needn't hide the move completely to work.

  Players will see it often, so it must be short, and it must still read as a sign of damage once the joke is familiar.

- [x] 2.4 Where is the fault applied? After everything in the game's viewport, including the HUD and the menus, at the window's resolution. It simulates the monitor's signal, so the palette's limit of 256 colours doesn't apply to it, and its shifts needn't be whole pixels of the game's image. Neil (2026-12-13): "The 256-color rule doesn't apply to simulating the hardware it was running on."

- [x] 2.5 The fault runs in real time, not game time, so a pause doesn't freeze it partway through.

- [x] 2.6 A colour pin doesn't flicker. It drops partway through the fault and stays dropped until the fault ends; a second pin may drop after an interval. Flicker over the whole screen is the part most likely to affect photosensitive players. Neil remembers that in practice a pin flickered only while the cable was jiggled.

- [ ] 2.7 Which faults, in which combination and order? A debug key triggers each of several candidates, from realistic to over the top, to choose from by eye. The fault isn't yet connected to hazards.

  Neil's reactions to the first seven candidates (2026-12-13):

  - Dropped pins alone suit a hazard respawn. Only one pin should drop, or two close together: two drops spaced 0.25 seconds apart look deliberate. A little more jitter helps.
  - A full vertical roll, with the picture wrapping around, is too disorienting, alone or with other faults. A milder loss of vertical sync is worth keeping for combinations: the picture drifts slowly by an eighth to a quarter of the screen, then snaps back at the end.
  - Lost horizontal hold is very disruptive but not disorienting. It should be part of the respawn after death.
  - The jitter of "bad contact" suits a hazard respawn, without its roll.
  - "Unplugged" is over the top, but may suit the respawn after death.
  - A shorter, milder degauss suits damage that doesn't move the player, perhaps with jitter and streaks of interference.
  - "Meltdown" shows what the shader can do, but is too much to use.

  Neil likes that every fault is the same shader with different parameters, because it makes each fault easy to tune.

- [ ] 2.8 Faults for every respawn, not only the hazard respawn. Neil (2026-12-13): the first frames of a world are janky. For example, the robots are in T-poses for a frame or two. A fault at the first spawn, and at the respawn after death, would cover them. So the candidates are grouped by event:

  - Damage that doesn't move the player: a short, mild degauss.
  - A hazard respawn: one dropped pin, or two close together, with jitter, and perhaps a slow vertical drift.
  - The respawn after death: lost horizontal hold, perhaps leading into "unplugged".
  - The first spawn in a world: the monitor locking onto a new signal. The picture starts black, appears torn, and settles.

  Neil's reactions to the candidates for each event (2026-12-13):

  - "Hazard: one pin" is an excellent hazard respawn. Two pins are too many for one.
  - The slow drift of "hazard: drift" is close to the loss of vertical sync that Neil remembers. It belongs with the hazard respawn, because the fault after death already stretches the picture.
  - "Death" is right for the respawn after death, but it should start before the move: see 2.11.
  - "Damage" still has too much degauss, and its streaks of interference are distracting.
  - "First spawn" doesn't suit a restored game. The start of a new game needs no fault, because it will pan down onto the world from a sunset.

- [~] 2.9 The hazard respawn drops one pin, with jitter, perhaps with the slow vertical drift. It lasts `PlayerRespawnInvulnerability`, so that it shows how long the player is invulnerable. The fault runs in real time and the invulnerability in game time, so the fault lasts the invulnerability divided by `GameplaySpeed`.

- [x] 2.10 A dropped pin means a respawn. Damage that doesn't move the player drops no pin.

- [~] 2.11 The fault at death is in two parts, with the move between them. Neil (2026-12-13): the player dies, and the monitor fails while showing where the player died, with the player frozen in place (a death pose can come later). Horizontal hold is lost, a pin drops, and the picture collapses to a horizontal line. The line stays while the player moves to the respawn. Then the picture expands from the line, and the pins come back one at a time through jitter, showing the player somewhere safe. The second part, the recovery, also suits loading a saved game, where nothing precedes it. The first part's last state stays on the screen until the second part plays, and the second part drops the same pins.

- [x] 2.12 How strong is the fault for damage? Candidates: the degauss at a third of the strength of "damage", with small streaks; or at a quarter of it, with no streaks.

  Neil (2026-12-14): a third, with streaks, is too much. A quarter, without streaks, may be strong enough, but 0.35 seconds is too long. The next candidate lasts 0.25 seconds. Damage needs to be felt, but the player is often in the middle of something difficult, so the fault mustn't distract for long.

  Settled (2026-12-14): "damage", the degauss at a quarter of the strength, for 0.25 seconds. Neil expects to tune it.

- [x] 2.13 The hazard respawn is "hazard respawn": one pin, with jitter, for as long as the player is invulnerable. The slow vertical drift was close, but Neil liked it less than he hoped. Neil first kept its candidate, so that the simulator could still show a loss of vertical sync, then dropped it (2026-12-14), because nothing will use it. The shader still rolls the picture, as "meltdown" shows.

- [x] 2.14 The fault at death is "death" then "recovery" (2.11). "Recovery" is also the fault at loading a saved game.

- [x] 2.15 "Meltdown" stays, as a showcase of the shader. Neil: it may suit the end of the credits, or a transition between menus.

- [x] 2.16 Continuous damage, such as a laser burning the player, needs a fault that plays for as long as the damage lasts, and that may grow stronger the longer it lasts. Options:

  - (a) Play the short fault for damage again at each hit. The damage arrives in intervals, so the fault pulses.
  - (b) A sustained fault: the game sets its strength on every tick while the damage lasts, and the fault dies away over a quarter of a second once the strength falls to zero. Its strength may grow with the time since the damage started.

  Leaning (Claude): (b). A pulse at every interval of a beam would be distracting, and the strength gives one place to tune how much continuous damage is felt.

  Settled (2026-12-14): (b). The first try at it is the "damage" degauss without its fade, at a strength the game sets on every tick, from 0 to 1. A quarter looks like "damage". Toward full strength, the jitter grows and short streaks of interference appear. The fault dies away from full strength in a quarter of a second. A debug key shows it while held, with a strength that grows from a quarter to full over 3 seconds.

  Neil's tuning (2026-12-14): near full strength the fault is too severe. Capping the strength at 0.5 was easier than scaling down every part of the fault. The strength grows from 0.25 to 0.5 over `RobotLaserFireTime`, the time that a robot's laser fires, the streaks fade in between 0.4 and 0.5, and the wobble is a third of what it was.

- [x] 2.17 Health is whole units (`080`), and a hit costs at least one, but the sustained fault grows with continuous damage. Options (Neil, 2026-12-14):

  - (a) Track the time under continuous damage apart from health. The fault's strength comes from that time, and health still falls a unit at a time, such as one for each interval that a beam touches (1.1 a).
  - (b) Make health continuous.
  - (c) Divide health into more units, so that a beam can cost a unit more often.

  Leaning (Claude): (a). It keeps every display of health exact, as 1.1 argues, and the fault needs only the time under damage, not health. (b) and (c) change health for the sake of one display.

  Decision (Neil, 2026-12-14, issue #314): (a). `Health` counts `ContinuousDamageTime`, the time under continuous damage without a break, and takes a unit each time it reaches a multiple of `PlayerContinuousDamageInterval`, 0.5 seconds. A robot fires for 0.75 seconds, so a whole burst costs a unit, as a spike does, and a player that escapes within 0.5 seconds loses nothing. The time returns to 0 on a step without the damage, and an invulnerable player counts none. The fault's strength is `SustainedStrengthAfter` that time. Continuous damage also restarts the wait before healing.

  Two beams on the player at once took only one unit, because they shared one time. Neil: two robots that fire on the player should take 2 units, whether they fire together or staggered. So `Health` times each source of continuous damage separately, and the world passes the robot that fires as the source. `ContinuousDamageTime` is the longest source's time, for the fault, and `ContinuousDamageSources` counts the sources, for the bar.

  A unit lost to continuous damage plays no "damage" fault (Neil): the sustained fault already shows the beam, and a pulse at each unit is what 2.16 rejected. So `PlayerDamaged` is raised only for hits, and continuous damage raises nothing. Continuous damage that brings health to 0 raises `PlayerDied`, as spikes do.

## 3. Health

- [ ] 3.1 How does health show on the body? Candidates:

  - (a) The eyes. Their colour, brightness or flicker changes with health. The eyes are where a player looks, and every NPC has them, so the same rule shows everyone's health. A few pixels can show 3 or 4 states by colour.
  - (b) A strip of lights on the body, one segment per unit of health. It is exact if units are few, but each segment may be a single pixel. The models would need it.
  - (c) Sparks or smoke, more often as health falls. It is slow to read, as Neil says, but it adds to the others.
  - (d) The animation, such as a stutter in the walk. It shows only while the body moves, and it doesn't change the physics.

- [ ] 3.2 How does health sound? Candidates: a hum or a servo whine that rises as health falls; a chime when health is full again.

- [ ] 3.3 What shows health precisely, outside the world? Candidates:

  - (a) A battery on the HUD, a 3D model in the style of the 1980s like the cassette, with one cell per unit of health. It appears when health changes, stays while health is low or healing, and fades away at full health. An animation decides when it shows, as for the cassette.
  - (b) A small bar over the body that changed, shown for a short time after each change. The same bar serves NPCs, which the issue asks for.
  - (c) An overlay over the whole image at low health, such as compression artefacts, a shift of the palette, or noise. It is hard to miss, so it suits only health that is nearly gone.

  (a) is in a corner, so it is unobtrusive, but it is far from where the player is looking. (b) is where the player is looking, and it is the same for the player and NPCs, but it covers part of the world.

- [ ] 3.4 Which combination? Leaning (Claude): the eyes (3.1 a) as the display on the body, for the player and NPCs alike. The battery (3.3 a) shows the player's health precisely, and only when it matters. A hum (3.2) shows that health is low. The issue's advanced visuals, such as an aura when almost dead or compression artefacts, add to these later.

- [x] 3.5 What shows health until 3.1 to 3.4 are settled? Neil (2026-12-14): a placeholder health bar on the HUD, issue #312. It has two purposes: to make playtesting possible, and to start the visuals toward where they should end up. It needn't be final.

  Options for its look, which Claude drew as mockups: (a) an LED bar graph in a riveted bezel; (b) the slanted segments of a vacuum fluorescent display (VFD) behind smoked glass, in a chrome frame with a cut corner; (c) a battery with cells, as in 3.3 (a). Each puts a display of the 1980s in a segmented frame of the 1990s. Neil noted that the swagger of 1990s games, which push cool-looking things at the player, may conflict with his wish for minimal and diegetic displays, although it doesn't rule them out.

  Decision (Neil): (b), the VFD. It has one segment per unit of maximum health, and unlit segments stay faintly visible, as on a real display, so the bar shows the maximum, and an upgrade makes it longer. It is in the upper-left corner, in an undithered layer, and always shown. Whether it stays on the screen always is left for later. Showing it always would make an upgrade of maximum health feel more rewarding, which would encourage exploring. `Play` passes health and maximum health to the HUD every frame.

  Claude first drew the bar in code. Neil then made it a scene of images, because editing it visually matters: a `TextureProgressBar` draws only the frame, for its nine-patch stretch, and two `TextureRect`s tile the unlit and the lit segments over it. The script only sets their widths.

- [x] 3.6 How does the bar show continuous damage? Leaning (Neil): health stays in whole units, and the rightmost lit segment flickers under continuous damage. It is a kind of leniency: if the player escapes quickly enough, it takes no damage at all. This waits for laser damage, with 2.16, 2.17 and 5.2.

  Built (2026-12-14, issue #314): the rightmost lit segments are lit and unlit in turn, for 62 milliseconds each, in real time, one for each source of continuous damage on the player (2.17). Under two beams, two segments flicker, which shows that the player will lose 2 units (Neil). The flicker is on one small segment, not the whole screen, so 2.6's concern doesn't apply to it.

## 4. Healing

- [ ] 4.1 How does the player know that healing has started, how far it has got, and that it has finished? Candidates: the battery appears and fills cell by cell; the eyes brighten a step at a time; a tone rises; a chime and a flash of the eyes when health is full.

## 5. How the simulation tells the game

- [x] 5.1 (Changed by 5.4.) How does the game learn that the player was damaged or moved to a hazard respawn? Before this, `WorldNode.ApplyHazards` raised only `PlayerDied`. Options:

  - (a) More events on `WorldNode`, beside `PlayerDied`.
  - (b) An interface that the simulation declares and the game implements, as `IAssetLibrary` is, with a method for each thing that happens.
  - (c) More `EntityCue`s, raised on the player and read by the game as `CueSounds` reads them.

  Decision (Neil, 2026-12-14): (c). Damage and a hazard respawn happen to an entity, so they are cues, and the same cues can give the player its sounds. An interface suits assets, which the game must supply, but a reaction to a cue may be nothing, and one interface would gather unrelated reactions into one implementation. The game maps each cue to a fault in a `switch` expression with no default branch, so the compiler requires a decision for every cue. `Damaged` can be raised on any entity with health. `HazardRespawned` is raised only on the player.

- [x] 5.2 Continuous damage is state that the game reads every frame, not a cue, because something that lasts as long as a stage is driven by the stage (`035 §6.1`). The state is the player's `Health.ContinuousDamageTime` and `Health.ContinuousDamageSources` (2.17). A robot's `Laser` names the entity that its beam hits, and the world damages the player while a firing beam hits it.

- [x] 5.3 Death and loading a saved game need no new signal, because the game already rebuilds the world for both. The faults for them, and freezing the world while "death" plays, are left for a later change.

- [x] 5.4 Which moments are cues, and which are events on the world? With 5.1 built, every cue on the player reached both the player's `CueSounds` and the game's mapping to faults, and each filtered out what it didn't present. Neil (2026-12-14): a cue such as `HazardRespawned` reaches `CueSounds` although no sound in the player's scene will ever answer it, and sounds that go with a fault belong with `MonitorSignal`.

  Decision (Neil): moments are split by who presents them. A cue names a moment that the entity's own scene presents, such as a sound or particles from the body, and it can apply to any entity. A moment that only the game reacts to is an event on `WorldNode`, beside `PlayerDied`: `PlayerDamaged` and `PlayerHazardRespawned`. The cues `Damaged` and `HazardRespawned` are removed. A `Damaged` cue will return when the body has a sound or particles for damage. How an entity's scene receives its cues, and how `CueSounds` finds a cue's sound, are issue #311.

- [~] 5.5 How do death and loading a saved game show their faults (5.3)? Built this way (Claude, 2026-12-14), for Neil to review:

  - At 0 health, the world freezes the player where it died, for as long as the world lasts, as Neil asked in 2.11. The rest of the world keeps running. A new game mode that pauses the whole world seemed unnecessary, because the death's fault lasts half a second, and the player is what the eye follows.
  - On `PlayerDied`, `Play` plays "death", and rebuilds the world on the first physics tick after the fault stops playing, so the latched line is on the screen during the rebuild. The monitor's signal reports whether a fault is playing or latched, so the fault's length is stated only once.
  - `Play` plays "recovery" whenever it builds a world at a save point, or while a fault is latched. The first covers loading a saved game, and the second covers a death in a world with no save point, which is rebuilt at its `PlayerStart`. A new game starts at the `PlayerStart` with no fault, because it will pan down onto the world from a sunset (2.8).
  - Continuous damage is left for when lasers deal damage. This record is the hand-off for it: 2.16, 2.17 and 5.2.

- [x] 5.6 Names (Neil, 2026-12-14). A fault that stays on its last state until the next fault plays *latches*: `SignalFault.Latches` and `MonitorSignal.IsLatched`. "Hold" was too vague, and it collides with the CRT's horizontal and vertical hold. "Persist" already means saving here (`065`). The pins that a fault drops are `ColorPins`, because the shader also simulates the sync pins. `SignalState.ChannelGains` and `ColorPins.Channels` name the gain of each colour channel. `SignalFault.SustainedStrengthAfter` gives the strength after a time under damage, so that it isn't confused with `MonitorSignal.SustainedStrength`, the strength now.

- [x] 5.7 Does the title screen show a fault when the player presses Start? Decision (Neil, 2026-12-14): it plays "death", and switches to the play scene once the fault has latched on its line. The play scene doesn't continue it. A saved game shows "recovery", as every load does. A new game shows no fault, as 5.5 states, so its picture appears at once after the line. Carrying the latched fault and its pins into the play scene would need a hand-off between the scenes, and a new game will start with a pan down from a sunset (2.8) instead.
