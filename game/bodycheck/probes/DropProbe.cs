using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Probes;

/// <summary>
/// Measures whether the player lands on a wall's top when it is dropped onto the wall's top corner, with its right edge
/// overhanging the top, or is pushed off that corner. Run it with <c>--probe=drop</c>, which loads
/// <c>TestRoomLibrary.Corner</c>.
/// </summary>
/// <remarks>
/// The probe drops the player from six heights, between 2.0 and 8.0 tiles above the wall's top, at six overhangs. An
/// overhang is how far the right edge lies past the wall's face, in tiles. Each drop gives no input and lasts 90 ticks.
/// The output starts with a key line, then prints one row for each overhang, with one cell for each height. A cell is
/// <c>L</c> if the player landed on the wall. Otherwise it is the fastest leftward speed the player reached while
/// falling, in tiles per second.
/// </remarks>
public sealed class DropProbe : IProbe
{
    private const int TicksPerDrop = 90;

    /// <summary>The x coordinate of the wall's left face, the one the player runs into, in tiles.</summary>
    private const float WallFace = 9;
    /// <summary>The height of the wall's top, in tiles.</summary>
    private const float WallTop = 3;

    private static readonly float[] Overhangs = [0.01f, 0.02f, 0.04f, 0.08f, 0.16f, 0.32f];
    private static readonly float[] Heights = [2.0f, 2.1f, 2.2f, 2.3f, 4.5f, 8.0f];

    private readonly Entity _body;
    private int _tick;
    private float _maxLeftSpeed;
    private string _row = "";

    public DropProbe(Entity body)
    {
        _body = body;
        GD.Print("  each column is a drop height; L = landed on the wall, number = fastest leftward speed when pushed off");
    }

    public bool Done => _tick >= TicksPerDrop * Overhangs.Length * Heights.Length;

    public void Tick(float gameDt)
    {
        int drop = _tick / TicksPerDrop;
        int phase = _tick % TicksPerDrop;
        float overhang = Overhangs[drop / Heights.Length];
        _tick++;

        if (phase == 0)
        {
            float height = Heights[drop % Heights.Length];
            // Starts each drop from rest above the wall, with the right edge overhang past the wall's face.
            _body.Position = new Vector3(
                WallFace + overhang - _body.HalfSize.X, WallTop + height + _body.HalfSize.Y, 0);
            _body.LinearVelocity = Vector3.Zero;
            _maxLeftSpeed = 0;
            return;
        }

        _maxLeftSpeed = Mathf.Max(_maxLeftSpeed, -_body.LinearVelocity.X);
        if (phase == TicksPerDrop - 1)
        {
            // Landed means the bottom is no more than 0.1 tiles below the wall's top.
            bool landed = _body.Position.Y - _body.HalfSize.Y > WallTop - 0.1f;
            _row += landed ? "      L" : $" {_maxLeftSpeed,6:F2}";
            if (drop % Heights.Length == Heights.Length - 1)
            {
                GD.Print($"  overhang {overhang:F2}:{_row}");
                _row = "";
            }
        }
    }
}
