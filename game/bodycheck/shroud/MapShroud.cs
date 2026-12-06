using System;

using BodyCheck.Core;
using BodyCheck.Core.Simulation;
using BodyCheck.Core.WorldData;
using BodyCheck.State;

using Godot;

namespace BodyCheck.Shroud;

/// <summary>
/// The shroud over the unvisited rooms of the map. It is a black sheet over the whole world that the map draws, and the
/// game's state decides where it is clear: over each room the player has visited. Add this node to the world that it
/// receives.
/// </summary>
/// <remarks>
/// The sheet is on <see cref="RenderLayer.MapOnly"/>, so the play camera never draws it. The image has one texel for each
/// tile of the world. The sheet draws a smaller copy of it, which its linear filtering stretches back, so the edge of a
/// clear room is blurred. A room becomes clear when the player's centre first enters it, and is clear from the start if
/// the state records it as visited. The room is clear at once, with no transition. While the map opens and closes, the
/// sheet fades in the area that the play view shows, since the player has already seen it. It never fades elsewhere,
/// because that would show the player parts of the map that they haven't seen.
/// </remarks>
public partial class MapShroud : Node3D
{
    /// <summary>The height of the sheet above the plane of play, so that it is in front of everything the map draws.</summary>
    private const float Height = 4;

    /// <summary>
    /// How far the sheet extends past each edge of the world, as a multiple of the world's size. While the camera zooms
    /// out to fit the world, the view is larger than the world along one axis, and the sheet covers what shows there,
    /// which is the room environments' sky and backdrops, so they don't show above, below or beside the world. The shader
    /// makes the sheet opaque past the world's edge.
    /// </summary>
    private const float MarginSides = 2;

    /// <summary>
    /// How many times smaller than the world's image the sheet's texture is. The sheet's filter stretches the texture
    /// back, so the edge of a clear room spreads across about this many tiles.
    /// </summary>
    private const float BlurTiles = 1.5f;

    private readonly WorldNode _world;
    private readonly GameState _state;
    private readonly Func<Rect2> _playView;
    private readonly Func<float> _mapAmount;
    private readonly ShaderMaterial _material;

    /// <summary>The sharp shroud: black over the tiles of unvisited rooms, and clear over the rest.</summary>
    private readonly Image _image;

    /// <summary>The texture that the sheet draws, which is <see cref="_image"/> shrunk by <see cref="BlurTiles"/>.</summary>
    private readonly ImageTexture _texture;

    /// <summary>
    /// Creates the shroud of <paramref name="world"/>, whose visited rooms are read from and recorded in
    /// <paramref name="state"/>.
    /// </summary>
    /// <param name="world">The world that the shroud covers.</param>
    /// <param name="state">The game's state, which records the visited rooms.</param>
    /// <param name="playView">
    /// Returns the area of the world that the play view shows, in tiles. The shroud calls it every frame.
    /// </param>
    /// <param name="mapAmount">
    /// Returns how far the view is into the map, from 0 to 1. The shroud calls it every frame.
    /// </param>
    public MapShroud(WorldNode world, GameState state, Func<Rect2> playView, Func<float> mapAmount)
    {
        _world = world;
        _state = state;
        _playView = playView;
        _mapAmount = mapAmount;
        // The map pauses the tree, and the sheet has to fade while the camera zooms.
        ProcessMode = ProcessModeEnum.Always;
        Vector2I size = world.World.Size;
        _image = Image.CreateEmpty(size.X, size.Y, false, Image.Format.Rgba8);
        _image.Fill(Colors.Black);
        foreach (Room room in world.World.Rooms)
        {
            if (state.IsRoomVisited(room.Name))
            {
                Clear(room);
            }
        }
        _texture = ImageTexture.CreateFromImage(Blurred());

        _material = new ShaderMaterial()
        {
            Shader = GD.Load<Shader>("res://bodycheck/shroud/map_shroud.gdshader"),
            // The map's markers are also see-through, and the sheet's priority makes it draw after them, wherever the
            // camera is.
            RenderPriority = 1,
        };
        _material.SetShaderParameter("shroud", _texture);
        _material.SetShaderParameter("world_size", (Vector2)size);
        AddChild(new MeshInstance3D()
        {
            Mesh = new QuadMesh() { Size = (Vector2)size * (1 + 2 * MarginSides) },
            Position = new Vector3(size.X / 2f, size.Y / 2f, Height),
            Layers = (uint)RenderLayer.MapOnly,
            MaterialOverride = _material,
        });
    }

    /// <summary>Gives the sheet's shader the play view and the zoom.</summary>
    public override void _Process(double delta)
    {
        Rect2 view = _playView();
        _material.SetShaderParameter("play_view", new Vector4(view.Position.X, view.Position.Y, view.End.X, view.End.Y));
        _material.SetShaderParameter("map_amount", _mapAmount());
    }

    /// <summary>Clears the shroud over the room that the player is in, if the room isn't visited yet.</summary>
    public override void _PhysicsProcess(double delta)
    {
        // A distance below zero is inside the room, so a player on the edge between two rooms is in neither.
        foreach ((Room room, float distance) in _world.World.RoomsNear(_world.Player.Position.ToVector2(), 0))
        {
            if (distance < 0 && !_state.IsRoomVisited(room.Name))
            {
                _state.VisitRoom(room.Name);
                Clear(room);
                _texture.Update(Blurred());
            }
        }
    }

    /// <summary>
    /// Returns whether the shroud is clear over the world tile at <paramref name="x"/> and <paramref name="y"/>.
    /// Returns false outside the world.
    /// </summary>
    internal bool IsClear(int x, int y) =>
        x >= 0 && y >= 0 && x < _image.GetWidth() && y < _image.GetHeight()
        && _image.GetPixel(x, _image.GetHeight() - 1 - y).A == 0;

    /// <summary>
    /// Returns a copy of <see cref="_image"/> shrunk by <see cref="BlurTiles"/> with a cubic kernel, which is what the
    /// sheet's texture shows. The caller owns the copy.
    /// </summary>
    private Image Blurred()
    {
        var image = (Image)_image.Duplicate();
        image.Resize(
            Mathf.RoundToInt(_image.GetWidth() / BlurTiles),
            Mathf.RoundToInt(_image.GetHeight() / BlurTiles),
            Image.Interpolation.Cubic);
        return image;
    }

    /// <summary>Makes the shroud over <paramref name="room"/> clear, in the image. The image's rows run downwards.</summary>
    private void Clear(Room room) =>
        _image.FillRect(
            new Rect2I(room.Origin.X, _image.GetHeight() - room.Origin.Y - room.Size.Y, room.Size.X, room.Size.Y),
            new Color(0, 0, 0, 0));
}
