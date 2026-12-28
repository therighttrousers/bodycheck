using BodyCheck.Core.Entities;
using BodyCheck.Core.Tasks;

namespace BodyCheck.Core.Scripts;

/// <summary>
/// The action target that runs a <c>Dialogue</c> control entity. It shows a title from a dialogue file, and requests a
/// cutscene until the dialogue ends, in which the dialogue's entities take part.
/// </summary>
/// <param name="presenter">The presenter that shows the dialogue.</param>
/// <param name="world">The world that the cutscene is requested from while the dialogue is shown.</param>
/// <param name="file">The dialogue file. It must contain <paramref name="title"/>.</param>
/// <param name="title">The title where the dialogue starts.</param>
/// <param name="entities">The entities that the dialogue is about, which the presenter receives unchanged.</param>
public sealed class DialogueRunner(
    IDialoguePresenter presenter, IScriptWorld world, string file, string title, IReadOnlyList<Entity> entities)
    : IActionTarget
{
    /// <summary>
    /// Shows the dialogue. Returns the task that finishes when the dialogue ends. Each call shows the dialogue
    /// again, queued after any dialogue that is already being presented or waiting. Calls are not joined.
    /// </summary>
    public async TickTask Show(ITick tick)
    {
        using IDisposable cutscene = world.RequestCutscene(new() { Participants = [.. entities] });
        await presenter.Show(tick, file, title, entities);
    }
}
