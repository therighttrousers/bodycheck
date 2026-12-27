using BodyCheck.Core.Entities;
using BodyCheck.Core.Tasks;

namespace BodyCheck.Core.Scripts;

/// <summary>
/// The action target that runs a <c>Script</c> control entity. It makes a script from its class name and runs it. Each
/// run is listed among the running scripts until it finishes. Runs can overlap, since there is no reentry policy: each
/// <see cref="Run"/> starts a run alongside any run in progress. Each run makes a new script, so runs share no state.
/// It records in the game state that a run has finished, so that a world built later can <see cref="Restore"/> what
/// the script did.
/// </summary>
/// <param name="library">Makes the script.</param>
/// <param name="className">The class of the script.</param>
/// <param name="entities">The entities the script receives, in the order its constructor receives them.</param>
/// <param name="world">The world the script runs in.</param>
/// <param name="running">Lists the scripts that are running.</param>
/// <param name="state">
/// Returns the entity's state in the game's state. The state is saved and outlives the world, so this is called each
/// time the state is needed.
/// </param>
public sealed class ScriptRunner(
    IScriptLibrary library,
    string className,
    IReadOnlyList<Entity> entities,
    IScriptWorld world,
    RunningScripts running,
    Func<IGameState.IScriptState> state) : IActionTarget
{
    /// <summary>Makes a new script and runs it. Returns the task that finishes when the script does.</summary>
    public async TickTask Run(ITick tick)
    {
        await running.Run(library.Create(className, entities), world);
        state().HasFinished = true;
    }

    /// <summary>
    /// Makes a new script and calls its <see cref="IScript.Restore"/>, if a run has finished in this game. Call this
    /// once for each world, after every controller is ready.
    /// </summary>
    public void Restore()
    {
        if (state().HasFinished)
        {
            library.Create(className, entities).Restore(world);
        }
    }
}
