using BodyCheck.Core;
using BodyCheck.Core.Controllers;
using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Probes;

/// <summary>
/// Measures how the player and a robot move after the player starts aiming phase, which sets
/// <see cref="PlayerController.Phase"/>. The player climbs onto a bump beside the left robot's pen, and holds phase
/// aimed up. Releasing phase with the stick up throws it upward, and the player drifts left toward a ledge that only a
/// phase reaches. Run it with <c>--probe=phase</c>, which loads <c>TestRoomLibrary.Phase</c>.
/// </summary>
/// <remarks>
/// The player stands for 30 ticks, then runs left, jumping from the ground while it is left of x = 10.7, until it
/// stands above 4 tiles. It then holds phase with the stick up until <see cref="PlayerController.Phase"/> is set, which
/// the probe calls the grab. On the tick after the grab, the probe lets go of phase and keeps the stick up, and then
/// runs left. The probe prints both bodies' positions at the grab, then every 10 ticks after it. Each line gives the
/// positions, velocities, and whether the player is on the ground. The probe is done 120 ticks after the grab, or after
/// 600 ticks if there is none.
/// </remarks>
public sealed class PhaseProbe : IProbe
{
    private readonly Entity _player;
    private readonly PlayerController _controller;
    private readonly Entity _robot;
    private int _tick;
    private int _phaseTick = -1;

    /// <summary>Supply the player, the player's own controller, which reports the phase aim, and the robot.</summary>
    public PhaseProbe(Entity player, PlayerController controller, Entity robot)
    {
        _player = player;
        _controller = controller;
        _robot = robot;
    }

    public bool Done => _tick > 600 || (_phaseTick >= 0 && _tick > _phaseTick + 120);

    public PlayerInput Input { get; private set; }

    public void Tick(float gameDt) => Input = NextInput();

    private PlayerInput NextInput()
    {
        int t = _tick++;
        Vector3 p = _player.Position;

        if (_phaseTick >= 0)
        {
            if ((t - _phaseTick) % 10 == 0 || t == _phaseTick + 1)
            {
                GD.Print($"  {t - _phaseTick,3} ticks after: player {p.X:F2}, {p.Y - _player.HalfSize.Y:F2} (feet), " +
                    $"velocity {_player.LinearVelocity.X:F2}, {_player.LinearVelocity.Y:F2}, on ground {_player.OnGround}; " +
                    $"robot {_robot.Position.X:F2}, {_robot.Position.Y:F2}, velocity {_robot.LinearVelocity.X:F2}, {_robot.LinearVelocity.Y:F2}");
            }
            // On the tick after the grab, let go of phase and keep the stick up. Then run left.
            return t == _phaseTick + 1 ? new PlayerInput(0, 1, false) : new PlayerInput(-1, 0, false);
        }

        // Stand for 30 ticks first.
        if (t < 30)
        {
            return default;
        }

        // Run left, and jump from the ground, until the player stands above 4 tiles.
        if (!(_player.OnGround && p.Y > 4))
        {
            return new PlayerInput(-1, 0, JumpHeld: p.X < 10.7f && _player.OnGround);
        }

        // The grab is the first tick on which the controller has a phase aim.
        if (_controller.Phase is not null)
        {
            _phaseTick = t;
            GD.Print($"Grabbed at tick {t}: player {p.X:F2}, {p.Y:F2}; robot {_robot.Position.X:F2}, {_robot.Position.Y:F2}");
        }
        return new PlayerInput(0, 1, false, PhaseHeld: true);
    }
}
