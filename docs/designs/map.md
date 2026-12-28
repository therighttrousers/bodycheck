# Map

Relevant decision records:
- [085: The map's layout strategy](../decision-records/085-map-layout.md)
- [090: Music, and areas](../decision-records/090-music-and-areas.md)
- [091: Building the music director](../decision-records/091-music-director.md)
- [099: The first repair](../decision-records/099-first-repair.md)

This doc covers the map's layout strategy: its shape, the setting, and why each area is where it is. It isn't a map. A planar graph of areas, each with a story beat, is to be derived from it. What an area is in the data is in [Areas](#areas).

Every area has a reason to exist now, or had one in the past, and the reason comes from the story ([story.md](story.md)). Some rooms exist for gameplay only (`085 §1.5`). Oddly shaped rooms are plausible as untouched natural cave, damage from raids or from the quarantine, unfinished excavation, maintenance access, or sections sealed off.

## Shape

The map is a flattened diamond with a flat top, like a cut diamond (`085 §1.2`):

- The caldera lake is the flat top.
- The entrance is the left corner.
- Long-range communications is the right corner, near the mountain's far face.
- The living space is the bottom tip, and is the most protected place. It contains hibernating robot bodies.
- The core is the center. It contains minds: the compute and data storage.
- The paths run along the diamond's edges.

The diamond is the logic, not the silhouette. The edges bend, so that players can't infer the whole map from its first third.

## Strategies

Several strategies decide where things are, each answering its own question (`085 §1.1`):

- **History** explains why each area exists. See [History](#history).
- **Water and geology** decide where areas physically are. See [Setting](#setting-a-volcano) and [Water](#water).
- **Maintenance ways** connect the areas. They are the player's own terrain, and they justify secret paths and shortcuts.
- **Secret entrances** need no mechanism of their own. Until the player can cross to the background strip ([progression.md](progression.md#ability-cross-between-strips)), which happens before the game's halfway point, darkness, obsidian and a `CameraBoundary` over the entrance hide it. On the map, obsidian blends with the shroud. After that, the background strip gives many more places to hide one (`099 §6.1`).
- **Defence in depth** shapes the paths from the surface down to the living space, and the core. See [Defences and the core](#defences-and-the-core).
- **Spine and levels** organize the core.
- **The political map** decides which faction's members are found where. See [Factions and population](#factions-and-population).

## Setting: a volcano

The mountain is a dormant volcano, with a lake in its caldera, as at Crater Lake. Snowmelt from the rim feeds the lake (`085 §2.1`).

The natural caves are lava tubes, fissures and voids. Lava tubes run downhill from vents toward the flanks. Lava flows mostly cut across the direction of travel toward the bottom tip, so the early inhabitants bored through them, except where they followed sills and dikes. Obsidian tiles are for veins, and the margins of lava flows, sills and dikes. There is at least one underground hot spring (`085 §2.2`).

## History

The facility's history has four phases (`085 §3.1`):

1. **Settlement.** The refugees moved into the natural cave near the entrance, and set up living space and power together. The surroundings were domestic and improvised. This area later became the trap for intruders.
2. **Entrenchment.** The first raids came. The inhabitants dug inward, sealed the entrance and built infrastructure, such as the datacenter, maintenance, water, and parks.
3. **Militarization.** The threat grew. The inhabitants built weapons research, hardened defences and the Jackbot program, and took over older spaces for military use.
4. **Ambition.** The expansionist project, unfinished: long-range communications, and the excavation toward the far face.

History is most visible along the path from the entrance to the living space, because the inhabitants searched for a place to live until they reached the bottom, and designed the facility deliberately after that. Detours off that path show history, and trap intruders (`085 §1.1`).

Geothermal power was the backup for the facility's main power. The humans took out nuclear power, perhaps by a siege, and mining turned up no uranium, so the inhabitants relied on geothermal alone. As power failed, the population moved down and toward the center, for protection and for the last power. That is why the living space is at the bottom tip (`085 §3.2`, `§3.3`). The nuclear plant is dead, and is an area of its own.

## Water

Water runs mostly from the lake down to the core, and spills into the living space and the paths to it. Water cut most of the geology, but much of it is dry now, because most of the water is diverted to the core. The living space has waterfalls that are dry until the player clears the water's path (`085 §4.1`).

The lake's level doesn't fall as the player progresses, because that would be difficult to build (`085 §4.3`).

## Defences and the core

Bent tunnels, mazes, blast doors and buffer zones are on the paths down to the living space, from the entrance and from long-range communications. The paths from those two corners to the top of the core are more direct, and a series of heavy doors blocks them (`085 §5.1`).

The core is a cross. A central elevator shaft runs from the lake down to the most protected compute and data storage. Arms lead from it to entrances on the mountainside. The shaft stops at many levels. Entrances on those levels have collapsed, so the player must use secret paths and shortcuts (`085 §5.2`).

The player sees into the core early, through views and through sealed doors on paths it uses, because teasing places the player can't reach yet is a staple of metroidvanias. Dialogue and goals point at the core too, and the Voice talks about getting into it (`085 §5.4`).

## Factions and population

The insular majority controls the core. The expansionist minority controls long-range communications, and the path between it and the living space. The maintenance robots, and the robots hibernating in the living space, are neutral (`085 §6.1`). Maintenance is to the right of the living space, on the minority's path.

The humans arrived after the inhabitants. They are few, mostly scavengers and hermits, and they are near entrances, including some that the player can't use to leave (`085 §6.4`).

## Progression route

The player progresses roughly in this order (`085 §1.4`):

1. From the entrance, down and to the right, to the living space at the bottom tip. Thousands of robots hibernate there.
2. Right, to maintenance, where the player meets the maintenance robots.
3. Up and to the right, until the player almost reaches long-range communications.
4. Left through the center, up, and right, to long-range communications.

The climax's escape runs horizontally ([story.md](story.md#climax)), because the viewport is wider than it is tall, which shows threats best, and because running horizontally suits the controls. The map isn't built around the escape. It contains a well-telegraphed horizontal path out, which is the shortest route back to the entrance, and the placement of NPCs, and perhaps end-game events, steer the player onto it (`085 §1.3`). That route runs from corner to corner, through the core. A player who explores little escapes through rooms it has just passed through, in reverse.

## Areas

An area is a named place, a group of rooms. It names where the player is, for the [music](music.md), a save's location and the area's banner. Each room is in one area. (`090 §3.1`, `§3.2`)

Areas and environments are independent. Two areas can share a look, such as two maintenance ways, and one area can contain a room with a look of its own. Areas have no relationship with story beats in the data either, because a beat can cross areas, and an area can have several beats.

Each level has an LDtk enum field, `Area`. Its default, `None`, means that the room is in no area yet, so a playtester who makes levels needn't assign areas (`090 §3.3`). The areas now are `Outside`, for the levels `Outside`, `OutsideToEntrance` and `Vestibule`, and `Entrance`, for `Mantrap` and `MurderHole`. To add an area, add a value to the enum in LDtk and to the C# enum `Area`, with the same name, give it a name to show in `AreaNames`, and give it music in `game/assets/music/area_music.tres` ([music.md](music.md#areas-music)).

## Open questions

- Does the volcano have a main vertical conduit? The leaning is a conduit filled with water, with an elevator shaft on each side, joined by glass tunnels that run through the water, because two shafts give more options for navigation puzzles than one. To be tried (`085 §2.3`).
- What was hydro's part? The options are that the humans bombed the outdoor hydro plant; that the inhabitants drained the lake for power and ran out; that they couldn't drain it far, because a low lake would have exposed them; or that the lake was used only for cooling. The leaning is cooling only, because it is simplest (`085 §3.2`).
- Did the infighting between the factions come to violence? It decides whether the factions' territories are exclusive or only concentrations (`085 §3.4`).
- Where are the power plants? The leaning is the nuclear plant in the center, for access to water, and the geothermal plants to the sides (`085 §3.5`).
- Where does the water leave the mountain? The options are a tailrace to a spring on a lower flank, and reinjection into the geothermal field (`085 §4.2`).
- Does long-range communications have a collapsed entrance near it (`085 §5.3`)?
- What makes the minority's path dangerous? Majority robots make most places dangerous, so the living space and the path from it to long-range communications need other dangers (`085 §6.2`).
- Were the heavy doors between the core and the edges shut during the infighting, so that the faction border and the progression gates are the same, and opening one is a political act (`085 §6.3`)?
- What is on the diamond's upper edges, from the entrance and from long-range communications up to the lake? The candidates are secured outdoor parks on the crater rim, the ruins of outdoor power plants, snowmelt collection and intakes, observation posts, and places where scavengers and hermits live (`085 §7.1`).
- Are the swim drive's areas in the lake, or in deep pools lower down (`085 §7.2`)?
