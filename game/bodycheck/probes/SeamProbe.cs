using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Probes;

/// <summary>
/// Measures how much speed a body loses to the seams between floor tiles, beyond the loss that drag accounts for. Run
/// it with <c>--probe=seams</c>, which loads <c>TestRoomLibrary.Seams</c>.
/// </summary>
/// <remarks>
/// <see cref="Probe.Start"/> removes ground friction and turns off the controllers, so only drag and the seams slow the
/// body. The probe waits 30 ticks for the body to settle, then gives it the player's top speed with an impulse, and
/// watches it slide for 180 ticks. It prints the distance slid and the final speed, the largest speed loss beyond drag
/// in one tick, the largest vertical displacement and speed, and how many ticks the body spent without a floor contact.
/// With no friction, drag should be the only loss, and nothing should move the body vertically. So the ideal output has
/// a loss beyond drag near zero, no vertical displacement or speed, and no ticks without a floor contact.
/// </remarks>
public sealed class SeamProbe : IProbe
{
    private const int SettleTicks = 30;
    private const int SlideTicks = 180;

    private readonly Entity _body;
    private readonly float _speed;

    private int _tick;
    private float _restY;
    private float _startX;
    private float _expectedSpeed;
    private float _maxRise;
    private float _maxVerticalSpeed;
    private float _maxSpeedLoss;
    private int _ticksOffGround;

    /// <summary>
    /// Supply a body resting on the Seams room's floor, and its starting speed. Drag slows the body after that.
    /// </summary>
    public SeamProbe(Entity body, float speed)
    {
        _body = body;
        _speed = speed;
    }

    public bool Done { get; private set; }

    public void Tick(float gameDt) => Done = Advance(gameDt);

    private bool Advance(float gameDt)
    {
        _tick++;
        if (_tick < SettleTicks)
        {
            return false;
        }

        // Read the rest height, then push the body along the floor.
        if (_tick == SettleTicks)
        {
            _restY = _body.Position.Y;
            _startX = _body.Position.X;
            _expectedSpeed = _speed;
            // The impulse is the mass times the speed, so the body starts at that speed.
            _body.ApplyCentralImpulse(new Vector3(_body.Mass * _speed, 0, 0));
            GD.Print($"  at rest: y = {_restY:F4} (box bottom {_restY - _body.HalfSize.Y:F4}), contacts {_body.Contacts}");
            return false;
        }

        // Drag takes its share of the speed each tick. Any loss beyond that share comes from the seams.
        _expectedSpeed *= 1 - _body.Tuning.Drag / _body.Mass * gameDt;
        Vector3 velocity = _body.LinearVelocity;
        _maxSpeedLoss = Mathf.Max(_maxSpeedLoss, _expectedSpeed - velocity.X);
        // Each tick's expectation starts from the actual speed, so the loss is measured for one tick alone.
        _expectedSpeed = velocity.X;
        _maxRise = Mathf.Max(_maxRise, Mathf.Abs(_body.Position.Y - _restY));
        _maxVerticalSpeed = Mathf.Max(_maxVerticalSpeed, Mathf.Abs(velocity.Y));
        if (!_body.OnGround)
        {
            _ticksOffGround++;
        }

        if (_tick < SettleTicks + SlideTicks)
        {
            return false;
        }

        GD.Print($"  slid {_body.Position.X - _startX:F2} tiles in {SlideTicks} ticks, final speed {velocity.X:F3}");
        GD.Print($"  largest speed loss beyond drag in one tick: {_maxSpeedLoss:F5}");
        GD.Print($"  largest vertical displacement: {_maxRise:F5}, largest vertical speed: {_maxVerticalSpeed:F5}");
        GD.Print($"  ticks without a floor contact: {_ticksOffGround}");
        return true;
    }
}
