using System;

using BodyCheck.Core;
using BodyCheck.Core.Maths;
using BodyCheck.Core.WorldData;

using Godot;

namespace BodyCheck.Camera;

/// <summary>
/// Moves the camera's centre toward the point it wants, while keeping the player in view. Each frame, the goal is the
/// valid point nearest that point, and a spring carries the centre toward the goal. When the goal would jump across the
/// camera boundary, the goal is instead the valid point nearest the wanted point among those the old goal can see. If
/// the old goal can see none, the jump across the boundary stands. After a jump, the smooth time makes the pan peak at
/// most at <see cref="Features.CameraPanSpeed"/>, then shortens toward <see cref="Features.CameraMinSmoothTime"/>, so
/// the pan speeds up toward its end. Each map pixel stands for its whole cell, so the goal slides smoothly along the
/// map's straight edges. See <c>docs/designs/rendering.md</c>. Call
/// <see cref="Frame"/> once per frame. Call <see cref="Teleport"/> to cut the camera to a new place without motion.
/// </summary>
public sealed class CameraFraming
{
    /// <summary>
    /// The least distance, in tiles, from the player's centre to the edge of the view. One tile is enough for the whole
    /// player, which is 1 by 2 tiles, to show. <see cref="Frame"/> shrinks the view by this much on each side when it
    /// finds where the centre may go.
    /// </summary>
    internal const float PlayerMargin = 1;

    /// <summary>
    /// The time constant, in game seconds, of the exponential smoothing with which <see cref="Frame"/> brings the
    /// smooth time back to <see cref="Features.CameraMinSmoothTime"/>. It applies on every frame without a jump.
    /// </summary>
    private const float SmoothTimeShortening = 0.5f;

    /// <summary>
    /// The number of map pixels in each tile, on each axis. Multiply a position in tiles by this to get pixels.
    /// </summary>
    private static readonly Vector2 Scale = CameraMap.PixelsPerTile;

    /// <summary>The size of one map pixel, in tiles, on each axis.</summary>
    private static readonly Vector2 Cell = Vector2.One / Scale;

    /// <summary>
    /// The centre the camera is at, or null until the first call to <see cref="Frame"/> or <see cref="Teleport"/>.
    /// </summary>
    private Vector2? _target;

    /// <summary>
    /// The velocity of the centre, in tiles per game second, which the spring carries from one frame to the next.
    /// </summary>
    private Vector2 _velocity;

    /// <summary>
    /// The goal the centre was last moving toward. <see cref="Frame"/> compares it with the new goal to detect a jump.
    /// </summary>
    private Vector2 _goal;

    /// <summary>
    /// The smooth time of the spring, in game seconds. After a jump it is the larger of
    /// <see cref="Features.CameraMinSmoothTime"/> and the time that gives a peak speed of
    /// <see cref="Features.CameraPanSpeed"/> from rest, so that speed is the fastest a pan goes.
    /// A short jump pans slower. The pan reaches that peak once and does not sustain it.
    /// </summary>
    private float _smoothTime;

    /// <summary>Creates framing for the world, and builds the <see cref="CameraMap"/> of its valid pixels.</summary>
    public CameraFraming(World world) => Map = new CameraMap(world);

    /// <summary>The pixels of the world that the camera centre may be on.</summary>
    public CameraMap Map { get; }

    /// <summary>The camera's centre this frame, and the goal that it moves toward.</summary>
    public readonly record struct Result(Vector2 Centre, Vector2 Goal);

    /// <summary>
    /// Places the centre at <paramref name="target"/> with no motion. Call this when the camera should cut to a new
    /// place. The next <see cref="Frame"/> starts from it with a smooth time of
    /// <see cref="Features.CameraMinSmoothTime"/>.
    /// </summary>
    public void Teleport(Vector2 target)
    {
        _target = target;
        _goal = target;
        _velocity = Vector2.Zero;
        _smoothTime = Features.Current.CameraMinSmoothTime;
    }

    /// <summary>
    /// Moves the centre toward <paramref name="wanted"/>, and returns where the centre is now and where it is heading.
    /// If the camera has not been placed yet, this places it on the goal with no motion.
    /// </summary>
    /// <param name="player">The player's position, in tiles.</param>
    /// <param name="wanted">The point that the camera would like to centre on, in tiles.</param>
    /// <param name="halfSize">
    /// Half the view's size, in tiles, at the plane of the tiles' front faces. Should be positive.
    /// </param>
    /// <param name="delta">
    /// The frame's length, in game seconds: the engine's scaled frame time, not real seconds. The springs run on game
    /// time.
    /// </param>
    /// <returns>
    /// The centre after this frame, and the goal that it moves toward. The centre is clamped to the box round the
    /// player, but it may be off the map, because the spring may carry it there.
    /// </returns>
    public Result Frame(Vector2 player, Vector2 wanted, Vector2 halfSize, float delta)
    {
        // The centre may move within this box around the player, so the player stays inside the view by PlayerMargin.
        Vector2 box = (halfSize - new Vector2(PlayerMargin, PlayerMargin)).Max(Vector2.Zero);
        var area = new Box(player - box, player + box);

        // The goal is the valid point nearest to the wanted point. If no valid pixel lies in the area, use the wanted
        // point clamped to the area.
        Vector2 goal = Nearest(wanted, area, from: null) ?? wanted.Clamp(area.Min, area.Max);
        if (_target is not Vector2 target)
        {
            Teleport(goal);
            return new Result(goal, goal);
        }

        Features features = Features.Current;
        if (IsJump(_goal, goal))
        {
            // A goal beyond the camera boundary can't be seen from the old goal. Choose the nearest point to the wanted
            // point that the old goal can see, so that the camera doesn't pan across the boundary.
            if (CrossesBoundary(_goal, goal))
            {
                goal = Nearest(wanted, area, from: _goal) ?? goal;
            }
        }
        // A critically damped spring that starts at rest and moves a distance d with smooth time s peaks at 2d / (e s).
        // Setting the peak to CameraPanSpeed gives s = 2d / (e × CameraPanSpeed). The larger of that and the minimum is
        // used, so short jumps pan slower. The velocity may not be zero at a jump, so the formula only approximates the
        // pan.
        if (IsJump(_goal, goal))
        {
            float jump = _goal.DistanceTo(goal);
            _smoothTime = Math.Max(
                features.CameraMinSmoothTime, Spring.SmoothTimeForPeakSpeed(jump, features.CameraPanSpeed));
        }
        else
        {
            // Without a jump, the smooth time eases back to its minimum.
            _smoothTime = Smoothing.Exponential(_smoothTime, features.CameraMinSmoothTime, SmoothTimeShortening, delta);
        }
        _goal = goal;

        // The spring moves the centre toward the goal. The velocity carries over from earlier frames and the goal can
        // change, so the centre can overshoot the new goal once.
        (target, _velocity) = Spring.CriticallyDamped(target, _velocity, goal, _smoothTime, delta);
        Vector2 clamped = target.Clamp(area.Min, area.Max);
        // Stop the velocity on any axis that was clamped, so the spring doesn't keep pushing the centre against the
        // edge.
        _velocity = new Vector2(clamped.X == target.X ? _velocity.X : 0, clamped.Y == target.Y ? _velocity.Y : 0);
        _target = clamped;
        return new Result(clamped, goal);
    }

    /// <summary>
    /// Whether the move from <paramref name="from"/> to <paramref name="to"/> is a jump, which is a move with no valid
    /// pixel among the pixel that contains its midpoint and that pixel's eight neighbours.
    /// </summary>
    /// <remarks>
    /// The goal moves only a little each frame as it slides along the map, so the midpoint of two successive goals lies
    /// on the map or right beside it. A jump across a gap or round a corner puts the midpoint off the map. The
    /// neighbours allow for a midpoint that falls in a pixel just off a thin line.
    /// </remarks>
    private bool IsJump(Vector2 from, Vector2 to)
    {
        Vector2I middle = PixelOf((from + to) / 2);
        for (int y = middle.Y - 1; y <= middle.Y + 1; y++)
        {
            for (int x = middle.X - 1; x <= middle.X + 1; x++)
            {
                if (Map.IsValid(x, y))
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>
    /// Whether the straight line from <paramref name="from"/> to <paramref name="to"/> passes through a boundary tile.
    /// </summary>
    /// <remarks>
    /// The tiles that contain either end are not counted. <see cref="GridSpace.CastRay"/> never tests the tile of
    /// <paramref name="from"/>, and this test skips the tile of <paramref name="to"/>. The map grows into the boundary
    /// by <see cref="CameraMap.MarginTiles"/>, so a valid point can lie in a boundary tile at its edge, and must not be
    /// refused.
    /// </remarks>
    private bool CrossesBoundary(Vector2 from, Vector2 to)
    {
        var end = (Vector2I)to.Floor();
        return GridSpace.CastRay(from, to, (x, y) => new Vector2I(x, y) != end && Map.IsBoundary(x, y)) is not null;
    }

    /// <summary>
    /// The valid point nearest to <paramref name="point"/> within <paramref name="area"/>, or null if there is none.
    /// If <paramref name="from"/> is given, the straight line from it to the point must not cross the camera boundary,
    /// so that the point can be seen from it.
    /// </summary>
    /// <remarks>
    /// Each valid pixel is clipped to the area, and its nearest point to <paramref name="point"/> is a candidate. Each
    /// pixel stands for its whole cell, so the point is clamped into the cell rather than snapped to the pixel's
    /// centre. That lets the goal slide smoothly along the map's straight edges. The squared distance is compared,
    /// because it orders points in the same way as the distance.
    /// </remarks>
    private Vector2? Nearest(Vector2 point, Box area, Vector2? from)
    {
        Vector2? best = null;
        float bestDistance = float.PositiveInfinity;
        for (int y = area.Y0; y <= area.Y1; y++)
        {
            for (int x = area.X0; x <= area.X1; x++)
            {
                if (!Map.IsValid(x, y))
                {
                    continue;
                }
                // The part of this pixel that lies within the area.
                Vector2 min = (new Vector2(x, y) * Cell).Max(area.Min);
                Vector2 max = (new Vector2(x + 1, y + 1) * Cell).Min(area.Max);
                if (min.X > max.X || min.Y > max.Y)
                {
                    continue;
                }
                Vector2 nearest = point.Clamp(min, max);
                float distance = nearest.DistanceSquaredTo(point);
                if (distance < bestDistance && (from is not Vector2 seenFrom || !CrossesBoundary(seenFrom, nearest)))
                {
                    best = nearest;
                    bestDistance = distance;
                }
            }
        }
        return best;
    }

    /// <summary>The pixel that contains <paramref name="point"/>, in tiles, as pixel coordinates.</summary>
    private static Vector2I PixelOf(Vector2 point) =>
        new(Mathf.FloorToInt(point.X * Scale.X), Mathf.FloorToInt(point.Y * Scale.Y));

    /// <summary>A rectangle in tiles, with the range of pixels that it covers.</summary>
    /// <remarks>
    /// <see cref="X0"/> to <see cref="X1"/> and <see cref="Y0"/> to <see cref="Y1"/> are inclusive, so the range
    /// contains the pixels at both ends.
    /// </remarks>
    private readonly record struct Box(Vector2 Min, Vector2 Max)
    {
        /// <summary>The first pixel column that the box covers.</summary>
        public int X0 => Mathf.FloorToInt(Min.X * Scale.X);

        /// <summary>The first pixel row that the box covers.</summary>
        public int Y0 => Mathf.FloorToInt(Min.Y * Scale.Y);

        /// <summary>The last pixel column that the box covers.</summary>
        public int X1 => Mathf.FloorToInt(Max.X * Scale.X);

        /// <summary>The last pixel row that the box covers.</summary>
        public int Y1 => Mathf.FloorToInt(Max.Y * Scale.Y);
    }
}
