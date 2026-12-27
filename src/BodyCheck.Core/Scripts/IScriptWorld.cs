using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Tasks;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Core.Scripts;

/// <summary>
/// The world that a script runs in. It adds to <see cref="IWorldView"/> the player's controller, which controllers
/// don't get, so only scripts can drive the player; requesting a cutscene; the world's tick; every entity by id; the
/// target of every entity's actions; and creating entities.
/// The simulation implements it. As with <see cref="IWorldView"/>, read its members each time they are needed, so that
/// what a script sees is current.
/// </summary>
public interface IScriptWorld : IWorldView
{
    /// <summary>
    /// The player's controller. Set its <see cref="PlayerController.ScriptedInput"/> to move the player from a script.
    /// The player acts on it only while a cutscene is requested.
    /// </summary>
    PlayerController PlayerController { get; }

    /// <summary>
    /// Requests a cutscene until the returned object is disposed. The game plays a cutscene while any cutscene request
    /// is open. Controllers first see the cutscene on the next tick, since the game's mode changes after the world's
    /// tick. Request it in a <c>using</c> block, so the cutscene ends when the caller ends, even if it fails.
    /// </summary>
    /// <param name="options">
    /// What the cutscene asks for, to be joined with the other requests' options by <see cref="CutsceneOptions.Join"/>.
    /// The default asks for no extra options.
    /// </param>
    IDisposable RequestCutscene(CutsceneOptions? options = null);

    /// <summary>The world's tick, which a script waits on to pass time.</summary>
    ITick Tick { get; }

    /// <summary>
    /// Every entity in the world that has a body, by id. An entity that has been removed stays until the end of the tick in which it
    /// was removed. Code that knows an entity only by its id, such as dialogue, uses this to find it.
    /// </summary>
    IReadOnlyDictionary<string, Entity> Entities { get; }

    /// <summary>
    /// Returns the target that runs the actions of the entity with id <paramref name="id"/>: a body's controller, or a
    /// control entity's runner. Returns null if the entity isn't in the world, or responds to no actions.
    /// </summary>
    IActionTarget? GetActionTarget(string id);

    /// <summary>
    /// Creates an entity and adds it to the world, ready to use: its controller is ready, and it has a state in the
    /// game state, restored from the save if the entity was saved before.
    /// </summary>
    /// <remarks>
    /// The entity isn't created again when the world is built again, such as when a saved game is loaded. If it should
    /// last, create it again in <see cref="IScript.Restore"/>, with the same id, so that it gets its saved state back.
    /// <para>
    /// Controllers can't create entities, because they run while the world steps its entities. Removing one is safe
    /// then, because the world does it at the end of the tick.
    /// </para>
    /// </remarks>
    /// <param name="config">
    /// The entity's configuration, in the world's coordinates. Its id must not be the id of any entity of the world's
    /// data, or of any other entity in the world, including one removed in this tick. So that a script that runs for
    /// several entities creates a different id for each, derive the id from the id of an entity that the script
    /// receives.
    /// </param>
    /// <param name="transform">
    /// Where the entity starts, in the world's coordinates. If null, it starts where its box places it, as an entity
    /// from a level does. Supply it here rather than moving the entity afterwards, because its controller sees where it
    /// starts, and its <see cref="Entity.InitialTransform"/> is recorded then.
    /// </param>
    /// <exception cref="ArgumentException">The id is in use, or the configuration is invalid.</exception>
    Entity CreateEntity(BodyConfig config, Transform3D? transform = null);
}
