using System;
using System.Diagnostics;

namespace BodyCheck.State;

/// <summary>
/// Measures how long a game has been played, in real time. It reads a monotonic performance counter, so neither the
/// engine's time scale nor the frame rate changes what it measures. It starts stopped: run it while the game is
/// played, and stop it while the game is paused for the menu.
/// </summary>
public sealed class PlayClock
{
    private readonly Stopwatch _stopwatch = new();

    /// <summary>The play time before this clock was created, such as the play time of a loaded save.</summary>
    private readonly TimeSpan _before;

    /// <summary>Creates a stopped clock whose play time starts at <paramref name="before"/>.</summary>
    public PlayClock(TimeSpan before) => _before = before;

    /// <summary>The play time: the time this clock started from, plus the time it has run since.</summary>
    public TimeSpan PlayTime => _before + _stopwatch.Elapsed;

    /// <summary>Whether the clock runs. Setting it to the value it already has changes nothing.</summary>
    public bool IsRunning
    {
        get => _stopwatch.IsRunning;
        set
        {
            if (value)
            {
                _stopwatch.Start();
            }
            else
            {
                _stopwatch.Stop();
            }
        }
    }
}
