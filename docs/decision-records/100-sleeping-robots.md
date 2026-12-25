# 100: Sleeping robots

Status: open. 1.3 and 3.3 are still to be settled.

## Context

The inciting event (2026-12-24) was building the robots that sleep and wake, for issue #143. `099 §2.1` decided that one piece of game state says whether the robots are awake. This record is about the rest: what that state is, what a sleeping robot is like, and what happens as it wakes. It takes up `099 §2.4`.

Neil built it, and then asked Claude to work out the reasons for each change. Reviewing the reasons found some of the bugs and open items below.

Goals:

- The player can walk past a sleeping robot, and sees it wake and walk into the playable area.
- Other entities can sleep and wake in the same way later.

Anti-goals:

- Telling robots apart before the story needs it.

## 1. The robots' disposition

- [x] 1.1 What is the state that wakes the robots?

  Decision (Neil): `RobotDisposition`, which is `Asleep`, `Awake` or `Attacking`. The values are in order, and each adds to the one before: an awake robot patrols, and an attacking one also uses its laser. It belongs to a new part of the game state, `Facility`, which is saved. A game starts with the robots asleep.

  It is a string to dialogue, which can't use C# enums, and a name that isn't a disposition is an error.

- [x] 1.2 What sets it?

  Decision (Neil): dialogue, which settles `099 §2.3`. The console by the west door sets it to `Awake`, for now.

- [ ] 1.3 Should the disposition be a set of capabilities, such as moving, attacking and chasing, instead of values in order?

  Values in order are enough while each adds to the one before. A robot that chases but doesn't attack, for example, wouldn't fit. The field in LDtk for robots that never attack (`099 §2.2`) isn't built yet, and may bear on this.

## 2. Sleeping and waking

- [x] 2.1 Where is a sleeping robot?

  Decision (Neil): one tile behind the playable area, at Z = -1, so that the player walks past it. It collides as usual there. The colliders of the tiles, door stops and triggers are 3 tiles deep, so that it has a floor to stand on.

  Each sleeping robot faces its own way, so that they don't look alike. The way is chosen from where the robot is, so it is the same each time the world is built.

- [x] 2.2 How does a robot wake?

  Decision (Neil): it stands up, walks forward to Z = 0 facing the camera, and then patrols. A new action, `WakeAction`, runs these stages, and moves the body. It is separate from `RobotController` so that lampflies (#379) and perhaps the player (#380) can use it. Its stage is a `WakeState`, which the walkers' animation tree reads. The player shares that tree, so its controller sets its `WakeState` to `Awake`.

  The tree can also run the stages backward. That is needed for now, because a robot must appear awake until the world's first tick (#383). Neil is keeping it after #383 is fixed, so that the tree reaches the right pose from any other.

- [x] 2.3 What happens if a block or the player is where a robot walks?

  Decision (Neil): the engine pushes the two apart. He tested it with a block at several positions, and the robot always pushes the block aside, gently.

  Neil had hoped that the robot would push the block as soon as they overlap. Claude measured why it doesn't. The engine separates two boxes along the axis on which they overlap least. As the robot arrives, that is Z, and neither body can move along Z, so nothing happens. Once they overlap more along Z than along X, the engine separates them along X. With the block's centre 0.6 tiles from the robot's, that is about halfway through the walk. With their centres in line, it is only after the robot has arrived and begun to patrol.

  Claude suggested moving the body to Z = 0 at the start of the walk, with only the model gliding forward. The overlap along Z would then be at its greatest at once. Neil rejected it: the late push is acceptable, and a body and its model should stay together, because letting them differ invites visual glitches. An example is a lampfly over a sleeping robot. Its model was at Z = -1 and its body wasn't, so the two models intersected on the floor.

- [x] 2.4 Does each sleeping robot get a pose of its own?

  Every robot sleeps in the first frame of `walk_push`, which is a placeholder. Neil had wanted a random frame for each robot.

  Decision (Neil): no. It isn't worth choosing random poses from a placeholder.

- [x] 2.5 Where is "behind the playable area"?

  Decision (Neil): Z = -1, for everything, with one definition in the code. Lampflies and background props move their bodies there too (#381), as 2.3 requires.

  This means that every room must draw its back tiles, or what is behind the playable area has no visible floor. Every environment's `Tiles` does that now.

- [x] 2.6 Where does the tuning of `WakeAction` belong?

  As first built, it is `WakeTuning.Robot`, in `WakeAction.cs`, and its values are constants, not features. The durations must suit the animations, but can't be read from them. Whether a thing sleeps or wakes in the playable area is a design decision.

  Decision (Neil): in `RobotController`, and not in `Features`. Changing a duration would only put the robot out of step with its animation. The other tunings are beside their actions because they mostly read features for that action. This one describes a robot, and `LampflyController` would describe a lampfly.

  How (Claude): the tuning has plain values, since functions are only needed to read features. It gives the entity's Z while asleep and while awake, in place of two booleans.

  Claude suggested giving the walk a speed instead of a duration, so that the walk cycle could follow it. Neil rejected it, because the walk already looks plausible.

- [x] 2.7 How does a lampfly wake?

  As first built, it took off as soon as it turned on, while its lights were still flickering.

  Decision (Neil), for #379: it uses `WakeAction`. It flickers on the ground for 0.5 seconds, then flickers for 1 second more while it rises. Neil first asked for 1 second on the ground and 0.5 seconds rising, and changed it after trying it, because he liked it a little better.

  How (Claude): it is `Waking` for 0.5 seconds, and its `Moving` lasts no time, because it sleeps and flies in the same strip. The rise is its ordinary flight, and has no set duration. Only the length of the flicker in `turn_on`, 1.5 seconds, sets when the flickering stops, so the 1 second isn't in the code.

## 3. What else meets a sleeping robot

- [x] 3.1 Can the player phase through something that is behind the playable area?

  As first built, it can. The search for a target covers a sphere around the player, which reaches Z = -1. The story doesn't let the player phase while the robots are asleep, but other sleeping things may come later, and so may lampflies at Z = -1.

  Decision (Neil): no. The target's body must overlap the player's along Z, as Claude suggested, since the player can't touch it otherwise. It isn't built yet: issue #386 is to do it.

- [x] 3.2 What happens to a robot's laser when the robot stops attacking?

  As first built, the laser wasn't updated unless the robot was attacking, so a beam that was on would have stayed on, and done damage, for as long as the robot didn't attack.

  Decision (Claude, during implementation): the laser always updates, but has no target unless the robot is awake and attacking. So a beam that is still aiming turns off within its `LoseTime`, and a shot that has locked is still fired.

- [ ] 3.3 What happens when a puzzle resets a robot that has woken?

  `ResetEntities` would move it back to Z = -1, still awake. No robot is reset yet. Issue #384 is to support resetting in Core, where this can be settled.
