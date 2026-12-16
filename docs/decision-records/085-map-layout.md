# 085: The map's layout strategy

Status: closed. 2.3, 3.2, 3.4, 3.5, 4.2, 5.3, 6.2, 6.3, 7.1 and 7.2 moved to the open questions of [map.md](../designs/map.md#open-questions). 3.6 moved to the open questions of [story.md](../designs/story.md#open-questions).

## Context

The inciting event (2026-12-15) was trouble with strategy-level decisions about the map. Neil can lay out individual rooms readily, but was unsure how areas connect and why. This record settles a layout strategy, not a map. Neil will later derive a planar graph of areas from it, assign each area a story beat, and use the graph to place rooms.

Goals:

- Form follows function. Each area, meaning a group of rooms with the same environment, has a reason to exist now, or had one in the past.
- The story supplies those reasons.
- The layout supports a metroidvania: loops, shortcuts, secret paths, and places the player can see before it can reach them.

Anti-goals:

- A map, or an abstraction of one. Those come later, from this strategy.
- Requiring every room to have a reason in the story. Some rooms exist for gameplay only.

Story facts that shaped the strategy, from Neil:

- The inhabitants are refugees from a conflict with humans. They expected a raid at any time, so the facility had to be well defended from outside. The threat was local, but they expected it to grow in scale and severity.
- The facility was originally a natural cave. Its entrance is on the side of a mountain.
- Some areas were repurposed. For example, the entrance was first living space and power generation together, and was later repurposed to confine intruders.
- Inspirations: Moria, Timpanogos Cave, Carlsbad Caverns, Crater Lake, nuclear bunkers, missile silos, Cheyenne Mountain and Stargate Command.

Claude offered five strategies, each a principle that decides where things are:

- (a) Defence in depth: the nearer something is to what the collective most needs to protect, the deeper it is and the more checkpoints guard it.
- (b) Strata of history: each area was dug in a phase of the conflict, and shows what the inhabitants feared then.
- (c) Water and geology: the cave's geology and the facility's water and utilities decide where functions are.
- (d) Spine and levels: one main artery, with areas off it behind checkpoints.
- (e) The map as the politics: who controls which areas expresses the factions, and maintenance ways run between them.

## 1. Strategy and shape

- [x] 1.1 Which strategies does the layout use?

  Decision (Neil): all five, each for its own question.

  - Strata of history (b) explains why each area exists. It is most visible in the first half of the game, along the path to the living space, because the inhabitants searched for a place to live until they reached the bottom, and designed the facility deliberately after that. Detours off that path are places to show history, and places to trap intruders.
  - Water and geology (c) decides where areas physically are.
  - Maintenance ways (e) connect the areas, and justify secret paths and shortcuts.
  - Defence in depth (a) shapes the paths from the surface down to the living space, and the core.
  - Spine and levels (d) organizes the core.
  - The political map (e) decides which faction's members are found where.

  Rationale (Claude): history carries the story best, and gives each section its own look. Geology suits a platformer, because it produces horizontal galleries joined by vertical shafts. Maintenance ways are the player's own terrain, which ties traversal to the player's purpose, care.

- [x] 1.2 What is the map's overall shape?

  Decision (Neil): a flattened diamond with a flat top, like a cut diamond.

  - The lake is the flat top.
  - The entrance is the left corner.
  - Long-range communications is the right corner, near the mountain's far face.
  - The living space is the bottom tip, and is the most protected place.
  - The core is the center. It contains the compute and data storage.
  - The paths run along the diamond's edges, and the spine and levels are in the core.

  Claude's critique, accepted: the diamond is the logic, not the silhouette. Straight edges would let players infer the whole map from its first third, so the edges bend.

- [x] 1.3 Must the map be built around the horizontal escape in the climax?

  The climax ([story.md](../designs/story.md#climax)) is an escape from long-range communications back to the entrance. It runs horizontally because the viewport is wider than it is tall, which shows threats best, and because running horizontally suits the controls and movement abilities better.

  Decision (Neil): no. In a metroidvania, the explored map is heavily interconnected by the end. The map need only contain a well-telegraphed horizontal path out. That path is the shortest route back to the entrance, and the placement of NPCs, and perhaps end-game events, steer the player onto it.

  Claude noted that a diamond's widest horizontal line runs from corner to corner through the center, so the shortest route out runs through the core, the majority's territory.

- [x] 1.4 In what order does the player progress through the shape?

  Decision (Neil): roughly this.

  1. From the entrance, down and to the right, to the living space at the bottom tip. The player finds thousands of robots hibernating there.
  2. Right, to maintenance, where the player meets the maintenance robots.
  3. Up and to the right, until the player almost reaches long-range communications.
  4. Left through the center, up, and right, to reach long-range communications.

  A player who explores little escapes through rooms it has just passed through, in reverse.

- [x] 1.5 May rooms exist for gameplay only?

  Decision (Neil): yes, some, though areas need a reason to exist. Claude listed reasons that make an oddly shaped room plausible: untouched natural cave, damage from raids or from the quarantine, unfinished excavation, maintenance access, and sections sealed off.

## 2. The setting: a volcano

- [x] 2.1 What is the mountain?

  Decision (Neil): a dormant volcano, with a lake in its caldera, as at Crater Lake. Snowmelt from the rim feeds the lake.

  Claude's critique, accepted: a volcano's caves are lava tubes, fissures and voids, not limestone dissolved by water, as at Carlsbad and Timpanogos. Lava tubes run downhill from vents toward the flanks.

- [x] 2.2 What does the geology add?

  Decision (Neil):

  - Obsidian tiles, for the margins of lava flows, lava tubes and sills.
  - Lava flows mostly cut across the direction of travel toward the bottom tip. So the early inhabitants had to bore through them, except where they found sills and dikes to follow.
  - Underground hot springs, at least one.

- [~] 2.3 Does the volcano have a main vertical conduit, and what is in it?

  Leaning (Neil), to be tried: a conduit filled with water, with an elevator shaft on each side, joined by glass tunnels that run through the water. Two shafts give more options for navigation puzzles than one.

## 3. History and power

- [x] 3.1 What are the phases of the facility's history?

  Decision (Neil): Claude's four phases.

  1. Settlement. The refugees moved into the natural cave near the entrance, and set up living space and power together. The surroundings were domestic and improvised. This area later became the trap for intruders.
  2. Entrenchment. The first raids came. The inhabitants dug inward, sealed the entrance and built infrastructure, such as the datacenter, maintenance, water, and parks.
  3. Militarization. The threat grew. The inhabitants built weapons research, hardened defences and the Jackbot program, and took over older spaces for military use.
  4. Ambition. The expansionist project, unfinished: long-range communications, and the excavation toward the far face.

- [~] 3.2 What powered the facility, and how was it lost?

  Decided (Neil): geothermal was the backup for the facility's main power. The humans took out nuclear power, perhaps by a siege, and mining turned up no uranium. The inhabitants then had to rely on geothermal alone.

  Options for hydro:

  - (a) The humans bombed the outdoor hydro plant.
  - (b) The inhabitants drained the lake for hydro power, and ran out.
  - (c) The inhabitants couldn't drain the lake far, because a low lake would have exposed them.
  - (d) The facility never used the lake for power, only for cooling.

  Leaning (Neil): (d), because it is simplest.

- [x] 3.3 Why is the living space at the bottom?

  Decision (Neil): as power failed, the population moved down and toward the center, for protection and for the last power. The bottom tip contains bodies, and the core contains minds.

- [ ] 3.4 Did the infighting between the factions come to violence?

  The factions split while the facility was isolated and starved of power. The facility broke down and shut down during the infighting and political intrigue. Whether it was violent decides whether the factions' territories are exclusive or only concentrations (§6.1).

- [~] 3.5 Where are the power plants?

  Leaning (Neil): the nuclear plant is in the center, for access to water, and the geothermal plants are to the sides. The nuclear plant is dead, and is an area of its own.

- [ ] 3.6 Does the player also bring nuclear fuel?

  An idea (Neil): the player brings nuclear fuel as well as high-density batteries.

## 4. Water

- [x] 4.1 Where is water?

  Decision (Neil): mostly from the lake at the top down to the core, and spilling into the living space and the paths to it. Water cut most of the geology, but much of it is dry now, because most of the water is diverted to the core. The living space has waterfalls that are dry until the player clears the water's path.

- [ ] 4.2 Where does the water leave the mountain?

  Water that reaches the bottom tip must drain, or the living space floods. Options from Claude: a tailrace to a spring on a lower flank, or reinjection into the geothermal field, as real geothermal plants do.

- [x] 4.3 Does the lake drain over time, as the player progresses?

  Decision (Neil): no. It would be difficult to build.

## 5. Defences and the core

- [x] 5.1 Where are the defences?

  Decision (Neil): bent tunnels, mazes, blast doors and buffer zones are on the paths down to the living space, from the entrance and from long-range communications. The paths from the entrance and from long-range communications to the top of the core are more direct, and are blocked by a series of heavy doors.

- [x] 5.2 How is the core laid out?

  Decision (Neil): as a cross. A central elevator shaft runs from the lake down to the most protected compute and data storage. Arms lead from it to entrances on the mountainside. The shaft stops at many levels. Entrances on those levels have collapsed, so the player must use secret paths and shortcuts. §2.3 may make the shaft two shafts.

- [ ] 5.3 Does long-range communications have a collapsed entrance near it?

  Long-range communications is close to the surface. The player may or may not find a collapsed entrance near it.

- [x] 5.4 How does the player learn about the core before reaching it?

  Decision (Neil): teasing places the player can't reach yet is a staple of metroidvanias, and the core is the most important one to tease. The map lets the player see into the core early, through views and through sealed doors on paths the player uses. Dialogue and goals also point at it. The Voice talks about getting into the core.

## 6. Factions and population

- [x] 6.1 Who controls which areas?

  Decision (Neil): the insular majority controls the core. The expansionist minority controls long-range communications, and the path between it and the living space, because the Voice had to reach the player somehow, and the minority is the faction most interested in extending the facility's reach. The maintenance robots, and the robots hibernating in the living space, are neutral. Maintenance is to the right of the living space.

  Claude noted that maintenance is then on the minority's path, which fits the Voice's claim that the player's guardrails are suppressed in the maintenance bay.

- [ ] 6.2 What makes the minority's path dangerous?

  Most places are dangerous because majority robots fill them. So the player gets respite in the living space and on the path from it to long-range communications, which needs other dangers.

- [ ] 6.3 Is opening a door between factions' territories a political act?

  Claude proposed that the heavy doors between the core and the edges were shut during the infighting, so that the faction border and the progression gates are the same thing. Neil: intriguing, but on the back burner. Since the majority's members are the ones that attack the player everywhere, the minority would be the faction that shut itself in, if the infighting came to violence (§3.4).

- [x] 6.4 Where are the humans?

  Decision (Neil): the humans arrived later. They are few, mostly scavengers and hermits. They are near entrances, including some that the player can't use to leave. For example, scavengers descend on ropes into an open cavern near the surface, and the player is taken over and used to kill them there.

- [x] 6.5 What does the player remember?

  Decision (Neil): nothing. Its memory of the facility was wiped. The Voice uses this to try to turn the player against humans.

## 7. Unassigned areas

- [ ] 7.1 What is on the diamond's upper edges?

  Nothing is assigned yet to the edges from the entrance up to the lake, or from long-range communications up to the lake. They are near the surface and the rim. Candidates from Claude: secured outdoor parks on the crater rim, the ruins of outdoor power plants, snowmelt collection and intakes, observation posts, and places where scavengers and hermits live.

- [ ] 7.2 Where are the swim drive's areas?

  The swim drive comes late ([progression.md](../designs/progression.md#upgrade-swim-drive)). Its areas could be in the lake, or in deep pools lower down.
