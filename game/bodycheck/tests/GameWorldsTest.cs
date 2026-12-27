using System.IO;
using System.Linq;
using System.Threading.Tasks;

using BodyCheck.Core.Levels;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;
using BodyCheck.Dialogue;
using BodyCheck.Music;
using BodyCheck.Scripts;
using BodyCheck.State;
using BodyCheck.Visuals;

using GdUnit4;

using Godot;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>The suite builds the game's own worlds as they are played.</summary>
[TestSuite]
[RequireGodotRuntime]
public class GameWorldsTest
{
    /// <summary>
    /// Builds each world of the game's main project, and fires each of its triggers. So a route that fails when it
    /// runs fails here, not in play. Building each world validates that its dialogues name titles that their files
    /// contain, and that its scripts name scripts that exist. The node is added to the tree, and a physics frame
    /// awaited, because what a route runs may query the engine, as a door does.
    /// </summary>
    [TestCase]
    public async Task Builds_each_world_with_its_dialogues_scripts_and_routes_that_its_triggers_can_run()
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        string path = ProjectSettings.GlobalizePath("res://levels/main.ldtk");
        var dialogue = new DialogueBox();
        try
        {
            foreach (World world in LdtkReader.ReadWorlds(path, File.ReadAllText))
            {
                var state = new GameState(world);
                dialogue.GameState = state;
                var node = WorldNode.Build(world, state, new AssetLibrary(), dialogue: dialogue, scripts: new ScriptLibrary(state, new MusicCues()));
                dialogue.World = node;
                try
                {
                    // Each trigger in the world is built, and keyed by its Id.
                    AssertArray(node.Triggers.Keys).ContainsExactlyInAnyOrder(
                        world.Controls.OfType<ControlConfig.Trigger>().Select(trigger => trigger.Id));

                    tree.Root.AddChild(node);
                    // Wait a physics frame, so the world is running before its triggers are fired.
                    await tree.ToSignal(tree, SceneTree.SignalName.PhysicsFrame);
                    foreach (var trigger in node.Triggers.Values)
                    {
                        _ = trigger.Fire(node.Tick);
                    }
                }
                finally
                {
                    RoomRun.FreeAndFinalize(node);
                }
            }
        }
        finally
        {
            RoomRun.FreeAndFinalize(dialogue);
        }
    }
}
