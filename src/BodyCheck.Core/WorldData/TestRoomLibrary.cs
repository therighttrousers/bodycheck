using System.Diagnostics;

namespace BodyCheck.Core.WorldData;

/// <summary>
/// Small rooms, written as text, mostly for the probes. Each room sets up one situation to test. The rooms are not
/// meant for playing.
/// </summary>
public static class TestRoomLibrary
{
    /// <summary>
    /// A room for testing phase: a ledge on the left that only a phase up through something reaches, a pit to throw a
    /// robot into, a wall that a phase can't cross, a pile of blocks on the right, and bumps that keep the robots in
    /// their pens.
    /// </summary>
    public static readonly Room Phase = Room.FromText("Phase", """
        ######################################
        #....................................#
        #....................................#
        #....................................#
        #....................................#
        #....................................#
        #....................................#
        #....................................#
        #..................H.........#########
        #.................................####
        #####...........................B..###
        #..............................BB...##
        #..............................BB...##
        #.....................#.......BBBB...#
        #........#......#.....#.......BBBB...#
        #...R....#.P....#..R..#...R..BBBBBB..#
        #############...######################
        #############...######################
        ######################################
        """);

    /// <summary>A long room with a high ceiling, for sliding a body over many tile seams.</summary>
    public static readonly Room Seams = Room.FromText("Seams", string.Join('\n',
    [
        new string('#', 64),
        .. Enumerable.Repeat("#" + new string('.', 62) + "#", 7),
        "#.P" + new string('.', 60) + "#",
        new string('#', 64),
    ]));

    /// <summary>
    /// A two-tile-high wall standing on a floor, to jump beside, not a ledge. The corner and drop probes both use it.
    /// </summary>
    public static readonly Room Corner = Room.FromText("Corner", """
        ............
        ............
        ............
        ............
        ............
        ............
        .........#..
        ..P......#..
        ############
        """);

    /// <summary>
    /// A long room with the player above a robot, which has room to patrol one way for a long time. It is for testing
    /// riding, and the run-off probe also uses it.
    /// </summary>
    public static readonly Room RobotRiding = Room.FromText("Robot riding", string.Join('\n',
    [
        .. Enumerable.Repeat(new string('.', 400), 8),
        new string('.', 20) + "P" + new string('.', 379),
        new string('.', 400),
        new string('.', 20) + "R" + new string('.', 379),
        new string('#', 400),
    ]));

    /// <summary>
    /// A short room with a robot that patrols toward the player across a flat floor, for testing pushing.
    /// </summary>
    public static readonly Room RobotPush = Room.FromText("Robot push", """
        #......................#
        #......................#
        #..R.......P...........#
        ########################
        """);

    /// <summary>
    /// A room for testing carrying: a block about 2 tiles above the player's head, to fall onto; a block on the floor
    /// behind the player, with another stacked on it; and room to run right.
    /// </summary>
    public static readonly Room Carrying = Room.FromText("Carrying", string.Join('\n',
    [
        new string('#', 40),
        .. Enumerable.Repeat("#" + new string('.', 38) + "#", 3),
        "#" + new string('.', 9) + "B" + new string('.', 28) + "#",
        .. Enumerable.Repeat("#" + new string('.', 38) + "#", 2),
        "#..B" + new string('.', 35) + "#",
        "#..B......P" + new string('.', 28) + "#",
        new string('#', 40),
    ]));

    /// <summary>
    /// A room with a block in mid-air, well clear of the player and the walls, for the joint-placement probe.
    /// </summary>
    public static readonly Room FloatingBlock = Room.FromText("Floating block", string.Join('\n',
    [
        new string('#', 20),
        .. Enumerable.Repeat("#" + new string('.', 18) + "#", 4),
        "#" + new string('.', 9) + "B" + new string('.', 8) + "#",
        .. Enumerable.Repeat("#" + new string('.', 18) + "#", 3),
        "#.P" + new string('.', 16) + "#",
        new string('#', 20),
    ]));

    /// <summary>
    /// A room with a platform between two walls, and the player about 3 tiles above it, for testing riding it.
    /// </summary>
    public static readonly Room PlatformRiding = Room.FromText("Platform riding", string.Join('\n',
    [
        .. Enumerable.Repeat("#" + new string('.', 38) + "#", 3),
        "#" + new string('.', 19) + "P" + new string('.', 18) + "#",
        .. Enumerable.Repeat("#" + new string('.', 38) + "#", 3),
        "#" + new string('.', 19) + "H" + new string('.', 18) + "#",
        .. Enumerable.Repeat("#" + new string('.', 38) + "#", 6),
        new string('#', 40),
    ]));

    /// <summary>
    /// Creates an empty room of the given size, walled on all sides, with the player inside the walls.
    /// </summary>
    /// <param name="width">The room's width in tiles, including the walls. Must be 3 or more.</param>
    /// <param name="height">The room's height in tiles, including the walls. Must be 3 or more.</param>
    /// <param name="playerX">The player's column, counted from the left. Must be inside the walls.</param>
    /// <param name="playerY">
    /// The player's row, counted from the bottom row, which is the bottom wall. Must be inside the walls. The default
    /// puts the player in the bottom-left corner inside the walls.
    /// </param>
    public static Room EmptyFrame(int width, int height, int playerX = 1, int playerY = 1)
    {
        // Checked only in debug builds, so release builds trust the caller.
        Debug.Assert(width >= 3);
        Debug.Assert(height >= 3);
        Debug.Assert(playerX >= 1 && playerX < width - 1);
        Debug.Assert(playerY >= 1 && playerY < height - 1);

        string[] rows =
        [
            new string('#', width),
            .. Enumerable.Repeat("#" + new string('.', width - 2) + "#", height - 2).ToArray(),
            new string('#', width),
        ];

        int row = height - 1 - playerY;
        rows[row] = rows[row][0..playerX] + "P" + rows[row][(playerX + 1)..width];

        return Room.FromText("Empty frame", string.Join('\n', rows));
    }
}
