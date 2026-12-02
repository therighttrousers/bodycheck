using System;
using System.Linq;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Probes;

/// <summary>
/// A measurement program that prints what it measures. Most probes drive the player with a fixed sequence of inputs,
/// but some move bodies directly, or leave them to a robot or joint. Its class documents the question it answers and
/// how to read its output. Start one with <see cref="Probe.Start"/>.
/// </summary>
/// <remarks>
/// Run a probe by passing <c>--probe=</c> and its name after <c>--</c>, which makes it a user argument. Only builds
/// that define <c>TOOLS</c>, such as editor builds, accept the argument.
/// </remarks>
public interface IProbe
{
    /// <summary>Whether the probe has printed its last line. The game quits once this is true.</summary>
    public bool Done { get; }

    /// <summary>
    /// Advances the probe by one physics tick. Call it once per physics tick, before the world's own tick, because the
    /// player's controller reads <see cref="Input"/> during that tick. Probes that drive the player set it each tick.
    /// </summary>
    public void Tick(float gameDt);

    /// <summary>The input that the player receives in place of the keyboard. Defaults to no input.</summary>
    public PlayerInput Input => default;
}

/// <summary>
/// Creates the probe that the game runs for a name given after <c>--probe=</c>. The doc of each probe class
/// lists the names it answers to.
/// </summary>
public static class Probe
{
    /// <summary>
    /// Loads the test room for the probe named <paramref name="name"/>, and creates that probe. The probe's input is
    /// set as the player controller's <c>UserInputSource</c>, in place of the keyboard. The caller only needs to tick
    /// the probe once per physics tick, before the world's own tick (see <see cref="IProbe.Tick"/>).
    /// </summary>
    /// <remarks>
    /// Starting the seams probe sets the player's ground friction to zero for the rest of the run.
    /// </remarks>
    /// <param name="name">The probe's name, as given after <c>--probe=</c>.</param>
    /// <param name="load">Supply a function that loads a world into the scene and returns its node.</param>
    /// <returns>The probe, ready to tick.</returns>
    /// <exception cref="ArgumentException">No probe has the name.</exception>
    public static IProbe Start(string name, Func<World, WorldNode> load)
    {
        WorldNode Load(Room room) => load(new World(room));

        WorldNode world;
        IProbe probe;
        switch (name)
        {
            case "seams":
                world = Load(TestRoomLibrary.Seams);
                // Nothing may brake the sliding body, so the controllers stay off. Drag still applies.
                world.ControllersEnabled = false;
                // Friction would slow the body too, so only the seams and drag remain.
                Features.Set(Features.Current with { PlayerGroundFriction = 0 });
                GD.Print("Seam probe:");
                probe = new SeamProbe(world.Player, speed: Features.Current.PlayerTopSpeed);
                break;
            case "player":
                world = Load(TestRoomLibrary.Seams);
                GD.Print("Player probe:");
                probe = new PlayerProbe(world.Player);
                break;
            case "corner" or "corner-hold":
                world = Load(TestRoomLibrary.Corner);
                GD.Print($"Corner probe, {(name == "corner" ? "not pushing" : "pushing")} during the jump:");
                probe = new CornerProbe(world.Player, holdRight: name == "corner-hold");
                break;
            case "drop":
                world = Load(TestRoomLibrary.Corner);
                GD.Print("Drop probe:");
                probe = new DropProbe(world.Player);
                break;
            case "ride-robot" or "ride-platform":
                world = Load(name == "ride-robot" ? TestRoomLibrary.RobotRiding : TestRoomLibrary.PlatformRiding);
                GD.Print($"Riding probe, {world.World.Name}:");
                EntityKind carrier = name == "ride-robot" ? EntityKind.Robot : EntityKind.Platform;
                probe = new RidingProbe(world.Player, world.EntitiesOf(carrier).Single());
                break;
            case "landing":
                world = Load(TestRoomLibrary.Seams);
                GD.Print("Landing probe:");
                probe = new LandingProbe(world.Player);
                break;
            case "buffered-landing":
                world = Load(TestRoomLibrary.Seams);
                GD.Print("Buffered landing probe:");
                probe = new BufferedLandingProbe(world.Player);
                break;
            case "push":
                world = Load(TestRoomLibrary.RobotPush);
                GD.Print("Push probe:");
                probe = new PushProbe(world.Player, world.EntitiesOf(EntityKind.Robot).Single());
                break;
            case "run-off":
                world = Load(TestRoomLibrary.RobotRiding);
                GD.Print("Run-off probe:");
                probe = new RunOffProbe(world.Player, world.EntitiesOf(EntityKind.Robot).Single());
                break;
            case "carry":
                world = Load(TestRoomLibrary.Carrying);
                GD.Print("Carry probe:");
                {
                    var blocks = world.EntitiesOf(EntityKind.Block).ToList();
                    Entity carried = blocks.MaxBy(block => block.Position.Y)!;
                    Entity resting = blocks.MinBy(block => block.Position.Y)!;
                    Entity stacked = blocks.Single(block => block != carried && block != resting);
                    probe = new CarryProbe(world.Player, carried, resting, stacked);
                }
                break;
            case "wobble" or "offset-landing" or "tilted":
                world = Load(TestRoomLibrary.Carrying);
                GD.Print($"Wobble probe, {name}:");
                WobbleProbe.Case @case = name switch
                {
                    "wobble" => WobbleProbe.Case.Wobble,
                    "offset-landing" => WobbleProbe.Case.OffsetLanding,
                    _ => WobbleProbe.Case.Tilted,
                };
                probe = new WobbleProbe(world.Player, world.EntitiesOf(EntityKind.Block).MaxBy(block => block.Position.Y)!, @case);
                break;
            case "carry-checks":
                world = Load(TestRoomLibrary.Carrying);
                GD.Print("Carry checks probe:");
                {
                    var blocks = world.EntitiesOf(EntityKind.Block).OrderBy(block => block.Position.Y).ToList();
                    probe = new CarryChecksProbe(world.Player, carried: blocks[^1], stacked: blocks[1]);
                }
                break;
            case "joint-placement":
                world = Load(TestRoomLibrary.FloatingBlock);
                GD.Print("Joint placement probe:");
                probe = new JointPlacementProbe(world.EntitiesOf(EntityKind.Block).Single(), world.Player);
                break;
            case "phase":
                world = Load(TestRoomLibrary.Phase);
                GD.Print("Phase probe:");
                probe = new PhaseProbe(world.Player, world.PlayerController, world.EntitiesOf(EntityKind.Robot).First());
                break;
            default:
                throw new ArgumentException($"There is no probe named '{name}'.");
        }

        world.PlayerController.UserInputSource = () => probe.Input;
        return probe;
    }
}
