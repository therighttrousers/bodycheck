using BodyCheck.Core.Tasks;

namespace BodyCheck.Core.Scripts;

/// <summary>
/// A script that runs game logic over several ticks. A <c>Script</c> control entity runs one, for logic that wiring
/// control entities together can't express. A script may request a cutscene while it runs, but many request none. A
/// <see cref="IScriptLibrary"/> makes a new script for each run, and the script is dropped when its run finishes, so it
/// can store nothing between runs. It receives its entities through its one public constructor, as
/// <see cref="ScriptArguments"/> describes.
/// </summary>
public interface IScript
{
    /// <summary>Runs the script in the world. Returns the task that finishes when the script does.</summary>
    /// <remarks>
    /// Usually written as an <c>async</c> method. Request any cutscene in a <c>using</c> block, so the request is
    /// closed however the script ends.
    /// </remarks>
    TickTask Run(IScriptWorld world);

    /// <summary>
    /// Puts back what a finished run left in the world, such as an entity that it created or removed. Called when a
    /// world is built, if a run of the script has finished in this game, on a new script that receives the same
    /// entities. Override this in a script whose <see cref="Run"/> changes the world in a way that must last and that
    /// nothing else restores.
    /// </summary>
    /// <remarks>
    /// Every controller is ready by now, so the other entities are where the game state puts them. The change must be
    /// complete when this returns, and no time passes, so don't start tasks or request a cutscene. An earlier script's
    /// <see cref="Restore"/> may have removed an entity that this script receives.
    /// <para>
    /// It is called once, however many times the script ran. If the number of runs matters, or if something can undo
    /// what the script did, record that in the game state and read it here.
    /// </para>
    /// <para>
    /// A finished script can run again, in a world that this has already restored. For example, the game may be loaded
    /// partway through a <c>Sequence</c> that then starts again from its first step. So <see cref="Run"/> must check
    /// whether an entity already exists before it creates it.
    /// </para>
    /// </remarks>
    void Restore(IScriptWorld world)
    {
    }
}
