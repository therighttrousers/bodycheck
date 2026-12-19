using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core.WorldData;

namespace BodyCheck.Music;

/// <summary>
/// Decides which area the camera is in, for what must start when the player enters an area, such as the area's music
/// or its banner. Update it every frame with the rooms' weights at the centre of the play view, from
/// <see cref="World.RoomWeights"/>. Use one for each world, because the rooms belong to one world.
/// </summary>
/// <remarks>
/// An area's weight is the sum of its rooms' weights. The first update chooses the heaviest area. After that, the
/// active area changes only when another area outweighs it by <see cref="Margin"/>, so that a camera that moves back and
/// forth across an edge between two areas can't make the active area flicker. <see cref="Area.None"/> is an area like
/// any other, so a room in no area becomes active too. A room's music volume plays no part, so a silent room is still
/// in its area.
/// </remarks>
public sealed class ActiveArea
{
    /// <summary>
    /// How much more another area must weigh than the active one to replace it. The weights add up to 1, so 0.2 means
    /// that the other area has at least 60% of the weight between two areas.
    /// </summary>
    public const float Margin = 0.2f;

    /// <summary>The active area, or null before the first update.</summary>
    public Area? Current { get; private set; }

    /// <summary>
    /// Updates the active area for the rooms' weights at the centre of the play view, and returns whether it changed.
    /// The first update always changes it.
    /// </summary>
    /// <param name="weights">The rooms' weights, from <see cref="World.RoomWeights"/>. Must not be empty.</param>
    public bool Update(IReadOnlyList<(Room Room, float Weight)> weights)
    {
        var byArea = new Dictionary<Area, float>();
        foreach ((Room room, float weight) in weights)
        {
            byArea[room.Area] = byArea.GetValueOrDefault(room.Area) + weight;
        }
        // Ties go to the area of the first room in the world's order, so the choice doesn't depend on hashing.
        Area heaviest = byArea.MaxBy(pair => pair.Value).Key;
        if (Current is Area current && byArea[heaviest] <= byArea.GetValueOrDefault(current) + Margin)
        {
            return false;
        }
        if (Current == heaviest)
        {
            return false;
        }
        Current = heaviest;
        return true;
    }
}
