using System;

using BodyCheck.Core;
using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Tasks;

namespace BodyCheck.Scripts;

/// <summary>
/// Waits until the player isn't frozen, makes them run right until they leave a ledge, then waits until they land. The
/// script requests a cutscene while it runs. The waits after the freeze are cancelled once <see cref="Timeout"/> has
/// passed, so the script ends then even if the player never leaves the ledge.
/// </summary>
public class RunRightOffLedge : IScript
{
    /// <summary>
    /// The game seconds the script may run after the freeze before its waits are cancelled. A run and fall take about 1.5 game seconds,
    /// so the timeout ends the script early only when the player can't run off the ledge. That releases the cutscene
    /// instead of leaving it open forever.
    /// </summary>
    private const double Timeout = 2;

    /// <summary>Runs the script. The cutscene it requests ends when the script ends.</summary>
    public async TickTask Run(IScriptWorld world)
    {
        using IDisposable cutscene = world.RequestCutscene(new() { Letterbox = true });

        PlayerEntity player = world.Player;
        PlayerController controller = world.PlayerController;

        // A frozen player doesn't act on input, and may not know yet that it stands on the ledge, so the run starts when
        // the freeze that follows a load ends. The freeze always ends, so this wait needs no timeout.
        await world.Tick.While(() => controller.IsFrozen);

        // Each wait below is cancelled once the time reaches endTime, which cancels this task, so Run finishes
        // cancelled. The using block still releases the cutscene.
        double endTime = world.Tick.Time + Timeout;
        ITick tick = world.Tick.Scoped(() => world.Tick.Time < endTime);

        // Run right, as the player's input, until they leave the ground.
        controller.ScriptedInput = new PlayerInput(XAxis: 1);
        await tick.While(() => player.OnGround);

        // Set no input, so the player falls without steering. The camera's lead to the right hints that they should go
        // right next. Their input returns when the cutscene ends.
        controller.ScriptedInput = new PlayerInput();
        await tick.While(() => !player.OnGround);
    }
}
