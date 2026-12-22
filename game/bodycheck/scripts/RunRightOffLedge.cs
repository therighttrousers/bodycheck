using BodyCheck.Core;
using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Tasks;
using BodyCheck.Core.WorldData;
using BodyCheck.Music;
using BodyCheck.State;

using Godot;

namespace BodyCheck.Scripts;

/// <summary>
/// Starts the call with the Voice. The player runs right until they leave a ledge, in a cutscene that lasts until they
/// land, or until <see cref="RunOffLedgeTimeout"/> has passed if they never leave the ledge. The call's music cuts in
/// at its intro, and plays until the player starts to hear the Voice's third plea, which
/// <see cref="TheCallBeat.PleasHeard"/> counts. It plays an accent as each of the first two pleas starts, and the
/// call's ending as the third starts.
/// </summary>
/// <remarks>
/// The call's music ends with the ending's cue, which advances to the area's music by itself. The area plays the same
/// stream, so the director lets the ending play out after the script ends. The script ends at the third plea, before
/// the player can reach a save point, because a scripted event must not span a save point.
/// </remarks>
/// <param name="gameState">The game's state, whose story counts the pleas.</param>
/// <param name="musicCues">The event cues, for the call's music.</param>
public class RunRightOffLedge(GameState gameState, MusicCues musicCues) : IScript
{
    /// <summary>
    /// The game seconds that the run may take. A run and fall take about 1.5 game seconds, so the timeout ends the
    /// cutscene early only when the player can't run off the ledge, instead of leaving it open forever.
    /// </summary>
    private const double RunOffLedgeTimeout = 2;

    /// <summary>Runs the script.</summary>
    public async TickTask Run(IScriptWorld world)
    {
        // The Call's audio stream is the same as the area's.
        var stream = GD.Load<AreaMusic>(AreaMusic.Path).StreamOf(Area.Outside);
        using MusicCues.Handle music = musicCues.Push(new(stream, "Intro"));
        await RunOffLedge(world);

        TheCallBeat call = gameState.Story.TheCall;
        await world.Tick.While(() => call.PleasHeard < 1);
        music.Change(new(stream, "Accent1"));
        await world.Tick.While(() => call.PleasHeard < 2);
        music.Change(new(stream, "Accent1"));
        await world.Tick.While(() => call.PleasHeard < 3);
        music.Change(new(stream, "Accent2"));
    }

    /// <summary>
    /// Makes the player run right until they leave the ledge, then waits until they land or the time is up. Requests a
    /// cutscene while it runs.
    /// </summary>
    private static async TickTask RunOffLedge(IScriptWorld world)
    {
        using var cutscene = world.RequestCutscene(new() { Letterbox = true });
        double endTime = world.Tick.Time + RunOffLedgeTimeout;
        bool InTime() => world.Tick.Time < endTime;

        PlayerEntity player = world.Player;
        PlayerController controller = world.PlayerController;

        // Run right, as the player's input, until they leave the ground.
        controller.ScriptedInput = new PlayerInput(XAxis: 1);
        await world.Tick.While(() => player.OnGround && InTime());

        // Set no input, so the player falls without steering. The camera's lead to the right hints that they should go
        // right next. Their input returns when the cutscene ends.
        controller.ScriptedInput = new PlayerInput();
        await world.Tick.While(() => !player.OnGround && InTime());
    }
}
