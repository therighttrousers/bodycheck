using System;
using System.Collections.Generic;

using BodyCheck.Core;
using BodyCheck.Core.Entities;
using BodyCheck.Core.Scripts;
using BodyCheck.Core.Tasks;

using GdUnit4;

using static BodyCheck.Tests.Exceptions;
using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

/// <summary>The suite tests the runners of the control entities, on a scheduler of their own, with no world.</summary>
[TestSuite]
public class RoutingTest
{
    /// <summary>One tick, in seconds, at 60 ticks a second.</summary>
    private const float Dt = 1f / 60;

    /// <summary>
    /// The scheduler that runs the tasks under test. It rethrows unhandled task failures out of its run, which fails
    /// the test.
    /// </summary>
    private TickScheduler _scheduler = new(Rethrow);

    /// <summary>The starts and ends of the targets' runs, in the order that they happened.</summary>
    private readonly List<string> _log = [];

    /// <summary>
    /// Gives each test a new scheduler and an empty log. gdUnit4 runs all of a suite's tests on one instance, so each
    /// test needs its own scheduler and log.
    /// </summary>
    [BeforeTest]
    public void Reset()
    {
        _scheduler = new TickScheduler(Rethrow);
        _log.Clear();
    }

    /// <summary>
    /// A target that logs when its run starts and ends, and runs for the given number of ticks between.
    /// </summary>
    private sealed class Target(string name, int ticks, List<string> log) : IActionTarget
    {
        public async TickTask Run(ITick tick)
        {
            log.Add($"{name} starts");
            await tick.Wait(ticks * Dt);
            log.Add($"{name} ends");
        }
    }

    /// <summary>A run call on a target of the given name, which runs for the given number of ticks.</summary>
    private Call CallOf(string name, int ticks) => new(new Target(name, ticks, _log), TriggerAction.Run);

    private void RunTicks(int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            _scheduler.Run(Dt);
        }
    }

    [TestCase]
    public void A_sequence_runs_each_step_when_the_one_before_has_finished()
    {
        var sequence = new SequenceRunner([CallOf("a", 2), CallOf("b", 1)]);

        TickTask run = sequence.Run(_scheduler.Tick);
        AssertThat(_log).ContainsExactly("a starts");

        RunTicks(2);
        AssertThat(_log).ContainsExactly("a starts", "a ends", "b starts");
        AssertThat(run.IsFinished).IsFalse();

        RunTicks(1);
        AssertThat(_log).ContainsExactly("a starts", "a ends", "b starts", "b ends");
        AssertThat(run.IsFinished).IsTrue();
    }

    [TestCase]
    public void A_sequence_runs_every_Run_alongside_any_in_progress()
    {
        var sequence = new SequenceRunner([CallOf("a", 2)]);

        sequence.Run(_scheduler.Tick);
        RunTicks(1);
        sequence.Run(_scheduler.Tick);
        AssertThat(_log).ContainsExactly("a starts", "a starts");
    }

    [TestCase]
    public void A_fanout_runs_its_steps_at_once_and_finishes_when_all_have()
    {
        var fanout = new FanoutRunner([CallOf("a", 2), CallOf("b", 1)]);

        TickTask run = fanout.Run(_scheduler.Tick);
        AssertThat(_log).ContainsExactly("a starts", "b starts");

        RunTicks(1);
        AssertThat(run.IsFinished).IsFalse();

        RunTicks(1);
        AssertThat(_log).ContainsExactly("a starts", "b starts", "b ends", "a ends");
        AssertThat(run.IsFinished).IsTrue();
    }

    [TestCase]
    public void A_trigger_touched_while_its_step_runs_starts_nothing()
    {
        var trigger = new TriggerRunner(CallOf("a", 2), SwitchOf(true));

        TickTask first = trigger.SetOff(_scheduler.Tick);
        RunTicks(1);
        // Setting it off again while its step runs returns the run already in progress.
        AssertThat(trigger.SetOff(_scheduler.Tick)).IsSame(first);
        AssertThat(_log).ContainsExactly("a starts");

        RunTicks(1);
        trigger.SetOff(_scheduler.Tick);
        AssertThat(_log).ContainsExactly("a starts", "a ends", "a starts");
    }

    [TestCase]
    public void A_trigger_that_is_off_starts_nothing_until_turned_on()
    {
        var trigger = new TriggerRunner(CallOf("a", 1), SwitchOf(false));

        AssertThat(trigger.SetOff(_scheduler.Tick).IsFinished).IsTrue();
        AssertThat(_log).IsEmpty();

        AssertThat(trigger.TurnOn(_scheduler.Tick).IsFinished).IsTrue();
        trigger.SetOff(_scheduler.Tick);
        AssertThat(_log).ContainsExactly("a starts");
    }

    /// <summary>
    /// Run again while its step runs, the once returns the run in progress, which finishes when the first run does. Run
    /// again after its step has finished, it finishes at once and runs nothing. Turned on, it runs its step again.
    /// </summary>
    [TestCase]
    public void A_once_turns_off_when_its_step_finishes_and_runs_again_once_turned_on()
    {
        var state = new Switch { IsOn = true };
        var once = new OnceRunner(CallOf("a", 2), () => state);

        TickTask first = once.Run(_scheduler.Tick);
        RunTicks(1);
        AssertThat(once.Run(_scheduler.Tick)).IsSame(first);
        // The once stays on while its step runs.
        AssertThat(state.IsOn).IsTrue();

        RunTicks(1);
        // It turns off when its step ends.
        AssertThat(state.IsOn).IsFalse();
        AssertThat(once.Run(_scheduler.Tick).IsFinished).IsTrue();
        AssertThat(_log).ContainsExactly("a starts", "a ends");

        // Turned back on, the once runs its step again.
        once.TurnOn(_scheduler.Tick);
        once.Run(_scheduler.Tick);
        AssertThat(_log).ContainsExactly("a starts", "a ends", "a starts");
    }

    /// <summary>
    /// A switch state whose on or off value the test sets directly. It stands in for a trigger's or a once's switch, as
    /// the game's state would contain it.
    /// </summary>
    private sealed class Switch : IGameState.ISwitchState
    {
        public bool IsOn { get; set; }
    }

    /// <summary>
    /// Returns a function that returns one switch state, set to <paramref name="isOn"/>, so a runner reads the same
    /// state each time.
    /// </summary>
    private static Func<IGameState.ISwitchState> SwitchOf(bool isOn)
    {
        var state = new Switch { IsOn = isOn };
        return () => state;
    }
}
