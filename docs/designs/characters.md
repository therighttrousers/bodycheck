# Characters

Relevant decision records:
- [099: The first repair](../decision-records/099-first-repair.md)
- [100: Sleeping robots](../decision-records/100-sleeping-robots.md)

The player can phase through an NPC only if their bodies overlap along Z. So a player in the foreground strip can phase through every NPC there, but not through one in the background strip, such as a sleeping robot (`100 §3.1`).

## Class: turret

A turret is bigger than the player, and it weighs more than the player. Turrets cannot be moved. A turret needs line of sight to target. A turret that is not benign has red eyes.

Turret types are benign, laser and rocket. Benign turrets are useful for a tutorial about getting around with turrets, and the benign turret is the first turret type the player meets.

## Class: robot

A robot has about the player's size and about the player's weight. The player might be a robot. This is TBD and depends on the story.

A robot that is not benign has glowing red eyes. Robot types are benign, laser and rocket.

The robots start the game asleep. They sleep hunched over in the background strip, so a player in the foreground strip walks past them. The game state has one disposition for all robots, which is asleep, awake or attacking (`100 §1.1`). When it changes from asleep, every robot stands up, walks forward into the foreground strip, and begins to patrol. If something is in the way, the two are pushed apart (`100 §2.1`, `§2.2`, `§2.3`). Robots that never attack, whatever the disposition, are planned (`099 §2.2`).

On solid ground, an awake robot patrols slowly. A robot keeps facing the targets it has detected.

A robot needs line of sight to target, and it must be facing the player to target the player. It cannot target anything inside a 90-degree arc above it, or inside one below it.

## Class: rocket

Rockets fly in a straight line. They do splash damage to all characters.

## Type: benign

Benign NPCs can damage the player only by accident. An example is falling on the player, if we decide that falling on the player does damage.

## Type: laser

Laser NPCs fire a powerful directed beam at the player, and possibly at critters.

The timeline below is as tuned by playing so far. Each duration in it is a feature, named `RobotLaser*`.

- At 0 ms, the NPC stops moving, if it can move, and a thin laser appears. From here the thin laser follows the target, and it does no damage yet.
- At 1000 ms, the laser gets thicker and stops following the target. It still does no damage.
- At 1750 ms, the laser gets much thicker. From here it damages, on each tick, what it hits.
- At 2500 ms, the laser disappears (`RobotLaserFireTime`). The firing cooldown starts.
- At 3500 ms, the cooldown is done (`RobotLaserCooldownTime`). The cooldown is short enough that a robot can kill a player who stands still, because a longer one let the player heal between bursts.

After the cooldown, the NPC may fire again, go back to its normal patrol loop, and so on. The timeline should let the player avoid damage by jumping, and the window for that jump should be generous.

If the NPC loses sight of the target for 100 ms while the laser is following it, the NPC goes into firing cooldown. Once the laser has stopped following, it still fires, wherever the target has moved to.

An NPC that can move does not start aiming while in the air. If such an NPC is off the ground for 100 ms at any point in the timeline, it goes into firing cooldown. Being phased through, being thrown and falling are examples of leaving the ground. Being carried or pushed along the ground does not stop the laser, but it moves the NPC's beam.

So far, lasers are built for robots only, and damage only the player. Every robot fires at the player, but only while the robots' disposition is attacking. If the disposition changes while a laser is on, a thin laser turns off as if the robot had lost sight of the target, and a laser that has stopped following still fires (`100 §3.2`). The beam stops at the first tile or entity it hits. Its damage is continuous: see [progression.md](progression.md#damage).

A robot sees the player's center from a point between the robot's eyes. That point is where the `LaserOrigin` node of the robot's model is in the rest pose. It is fixed to the robot's body and sits ahead of the body, in the direction the robot faces. Because it comes from the rest pose, animation does not move it.

A robot sees the player only within 15 tiles. A robot faces neither way when it is in the air or overheated. Then it can see the player on either side.

Whenever a robot sees the player, even during cooldown, it stands still. Once the laser has stopped following, it does not turn, so that it faces the way it fires. Afterwards the robot patrols in the direction it faces.

## Type: rocket

Rocket NPCs fire rockets at the player. The timeline and targeting rules are TBD.

## Open questions

It is open whether the robots' disposition should be a set of capabilities, such as moving, attacking and chasing, instead of values in order (`100 §1.3`).

It is open whether moving an NPC along the ground should also stop its laser. Losing its footing already stops the laser. Phasing through a robot that is on the ground leaves the robot on the ground, so a locked beam still fires after such a phase. That felt weird the first couple of times it happened in play.

One option is to measure the position of the NPC's eyes relative to whatever it stands on, in that body's frame of reference. Under this option, the laser stops if the eyes move too far from where they were when aiming began, or if the NPC comes to stand on something else. Riding a platform and being carried would not stop the laser. A phase would stop the laser, because a phase moves the NPC instantly.

This is to be decided after playtesting.
