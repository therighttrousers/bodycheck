using System;
using System.Collections.Generic;
using System.Linq;

using BodyCheck.Core;
using BodyCheck.Core.Maths;
using BodyCheck.Core.Simulation;
using BodyCheck.Modes;

using Godot;

using PhantomCamera;

namespace BodyCheck.Camera;

/// <summary>
/// The game's camera, which follows the player in play and shows the whole world while the map is open. Phantom
/// Camera's host moves the camera to the phantom camera of highest priority, which is <see cref="CameraPriority"/> in
/// play and <see cref="MapCameraPriority"/> in the map, and tweens it when that changes. <see cref="_phantomCamera"/>
/// follows <see cref="_target"/> with no damping of its own, since <see cref="CameraFraming"/> smooths the target,
/// which the rig moves each frame. <see cref="_mapPhantomCamera"/> is far back, where it shows the whole world.
/// <see cref="OnGameModeChanged"/> switches between the two. The rig processes while the tree is paused, as it is in
/// the map, a menu and a phase. That lets the camera move to the map and back, and keeps the framing's spring running
/// in <see cref="GameMode.Phasing"/>, where game time still runs, slowly. The player looks up or down only while
/// playing, not while paused or in a cutscene, and only while <see cref="PlayerInput.IsLooking"/> holds.
/// </summary>
public partial class CameraRig : Node3D
{
    /// <summary>The vertical field of view, in degrees, of the play camera and the map camera.</summary>
    private const float Fov = 50;

    /// <summary>
    /// Half the height, in tiles, of the view at the plane of the tiles' front faces. The view is this many tiles high
    /// at every viewport size. It is the resolution's height in pixels, divided by <see cref="Constants.TilePixels"/>
    /// and halved, so a tile's face is <see cref="Constants.TilePixels"/> pixels high at
    /// <see cref="Constants.Resolution"/>. Other sizes show the same framing.
    /// </summary>
    private static readonly float HalfHeight = (float)Constants.Resolution.Y / Constants.TilePixels / 2;

    /// <summary>
    /// How far, in tiles, the camera looks ahead vertically from the player's centre when the player looks. It is three
    /// quarters of <see cref="HalfHeight"/>. The framing may clamp it.
    /// </summary>
    private static readonly float LookOffset = 0.75f * HalfHeight;

    /// <summary>
    /// How long, in real seconds, the player must hold <see cref="PlayerInput.YAxis"/> before it starts to look, because
    /// it also controls the player. <see cref="PlayerInput.LookYAxis"/> only looks, so it has no delay.
    /// </summary>
    private const float LookDelay = 0.5f;

    /// <summary>How long, in real seconds, the camera takes to finish looking once it has started.</summary>
    private const float LookTime = 1;

    /// <summary>
    /// How long, in real seconds, the camera takes to tween between the play and map views, whatever the gameplay
    /// speed.
    /// </summary>
    private const float MapMoveTime = 0.25f;

    /// <summary>
    /// What the camera draws while the map is open, and while it moves to or from the map.
    /// </summary>
    private const uint MapCullMask = (uint)(RenderLayer.InMap | RenderLayer.FrontTiles | RenderLayer.MapOnly);

    /// <summary>The game mode manager that the rig listens to for mode changes.</summary>
    private GameModeManager _gameModeManager = null!;

    /// <summary>
    /// The priority of the play camera. It is above the map camera's priority while the map isn't open.
    /// </summary>
    private const int CameraPriority = 50;

    /// <summary>
    /// The priority of the map camera while the map is open. It must be higher than the priority of every other
    /// phantom camera, not only <see cref="CameraPriority"/>, so that the map wins.
    /// </summary>
    private const int MapCameraPriority = 1000;

    /// <summary>
    /// The node that the play camera follows. The camera's centre is set here each frame. Physics interpolation is off,
    /// so the target moves exactly where it is set.
    /// </summary>
    private readonly Node3D _target = new() { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };

    /// <summary>The phantom camera that follows <see cref="_target"/> in play.</summary>
    private PhantomCamera3D _phantomCamera = null!;

    /// <summary>The phantom camera that frames the whole world while the map is open.</summary>
    private PhantomCamera3D _mapPhantomCamera = null!;

    /// <summary>
    /// The cameras in the current tween, from the one tweened away from to the most recent. It is reset to one camera
    /// when a tween completes. Telemetry reports it, and the map camera's presence in it limits the layers drawn.
    /// </summary>
    private List<PhantomCamera3D> _currentCameras = [];

    /// <summary>The world that the rig follows, or null before <see cref="Follow"/> is called.</summary>
    private WorldNode? _world;

    /// <summary>
    /// Frames the camera's centre for <see cref="_world"/>, or null before <see cref="Follow"/> is called.
    /// </summary>
    private CameraFraming? _framing;

    /// <summary>The framing that places the camera's centre, or null before <see cref="Follow"/> is called.</summary>
    public CameraFraming? Framing => _framing;

    /// <summary>The cull mask of the camera outside the map, which draws every layer.</summary>
    private uint _playCullMask;

    /// <summary>
    /// The centre of the play view, in the world's 2D coordinates. It stays with the player's framing while the camera
    /// shows the map.
    /// </summary>
    public Vector2 ViewCentre => new(_target.GlobalPosition.X, _target.GlobalPosition.Y);

    /// <summary>
    /// The area that the play view shows at the plane of the tiles' front faces, in the world's 2D coordinates. It is
    /// centred on <see cref="ViewCentre"/>, so it stays with the player's framing while the camera shows the map. What
    /// the play view draws beyond it, behind the front faces, is not part of it.
    /// </summary>
    public Rect2 PlayView
    {
        get
        {
            Vector2 viewport = GetViewport().GetVisibleRect().Size;
            var half = new Vector2(HalfHeight * viewport.X / viewport.Y, HalfHeight);
            return new Rect2(ViewCentre - half, 2 * half);
        }
    }

    /// <summary>
    /// How far the view is into the map, from 0 in play to 1 in the map. It moves at a steady rate over the same
    /// <see cref="MapMoveTime"/> as the camera's tween, so that whatever fades with it keeps pace with the zoom.
    /// </summary>
    public float MapAmount { get; private set; }

    /// <summary>
    /// Whether the map is open, perhaps under the menu. The map camera then has priority, and <see cref="MapAmount"/>
    /// moves toward 1.
    /// </summary>
    private bool _inMap;

    /// <summary>
    /// Whether the menu is open over a move to or from the map. The move goes on when the menu closes.
    /// </summary>
    private bool _mapMoveFrozen;

    /// <summary>Phantom Camera's host, which moves <see cref="Camera"/>, and tweens it to and from the map.</summary>
    private PhantomCameraHost _host = null!;

    /// <summary>How long, in real seconds, <see cref="PlayerInput.YAxis"/> has been looking.</summary>
    private float _moveLookTime;

    /// <summary>How long, in real seconds, <see cref="PlayerInput.LookYAxis"/> has been looking.</summary>
    private float _stickLookTime;

    /// <summary>
    /// The height that the view is lifted from, or null before the camera is placed for a world. It is not the camera's
    /// height: the wanted height when not looking is this plus <see cref="Features.CameraLift"/>. The anchor does not
    /// hold during a fall below it, since it follows the player down at once.
    /// </summary>
    private float? _anchor;

    /// <summary>
    /// The horizontal offset, in tiles, that the camera leads the player by. Positive means ahead to the right.
    /// </summary>
    private float _lead;

    /// <summary>The velocity of <see cref="_lead"/>, in tiles per game second.</summary>
    private float _leadVelocity;

    /// <summary>
    /// The game seconds left before the lead starts to return to zero after the player stops steering. It counts down
    /// by the frame's game-time <c>delta</c>.
    /// </summary>
    private float _leadReturnTimeLeft;

    /// <summary>The camera that renders the view. The phantom cameras move it.</summary>
    public Camera3D Camera { get; } = new() { Fov = Fov, Current = true };

    /// <summary>Creates the rig, and listens to <paramref name="gameModeManager"/> for mode changes.</summary>
    public CameraRig(GameModeManager gameModeManager)
    {
        _gameModeManager = gameModeManager;
        _gameModeManager.GameModeChanged += OnGameModeChanged;
    }

    /// <summary>Creates the cameras and adds them to the scene.</summary>
    public override void _Ready()
    {
        // Every mode but Playing, SlowingForPhase and Cutscene pauses the tree. Process while paused so the camera can
        // move to the map and back, and so the camera keeps damping in Phasing, where game time still runs slowly.
        ProcessMode = ProcessModeEnum.Always;
        _playCullMask = Camera.CullMask & ~(uint)RenderLayer.MapOnly;

        AddChild(_target);
        AddChild(Camera);
        Node host = NewPhantomCameraNode<Node>("phantom_camera_host/phantom_camera_host.gd");
        Camera.AddChild(host);
        _host = host.AsPhantomCameraHost();

        Node3D phantom = NewPhantomCameraNode<Node3D>("phantom_camera/phantom_camera_3d.gd");
        phantom.Set("follow_mode", (int)FollowMode3D.Simple);
        AddChild(phantom);
        _phantomCamera = phantom.AsPhantomCamera3D();
        // The view spans HalfHeight at the tiles' front faces from distance d, found from the field of view. The front
        // faces are half a tile in front of the plane of play, so the camera stands d + 0.5 from the plane of play.
        float distance = HalfHeight / Mathf.Tan(Mathf.DegToRad(Fov / 2));
        _phantomCamera.FollowOffset = new Vector3(0, 0, distance + 0.5f);
        _phantomCamera.FollowTarget = _target;
        _phantomCamera.Priority = CameraPriority;
        _phantomCamera.Node3D.Name = "PlayerCamera";
        _phantomCamera.TweenStarted += () => OnTweenStarted(_phantomCamera);
        _phantomCamera.TweenCompleted += () => OnTweenCompleted(_phantomCamera);

        Node3D mapPhantom = NewPhantomCameraNode<Node3D>("phantom_camera/phantom_camera_3d.gd");
        mapPhantom.Set("follow_mode", (int)FollowMode3D.None);
        AddChild(mapPhantom);
        _mapPhantomCamera = mapPhantom.AsPhantomCamera3D();
        _mapPhantomCamera.Priority = 0;
        _mapPhantomCamera.Node3D.Name = "MapCamera";
        _mapPhantomCamera.TweenStarted += () => OnTweenStarted(_mapPhantomCamera);
        _mapPhantomCamera.TweenCompleted += () => OnTweenCompleted(_mapPhantomCamera);
    }

    /// <summary>
    /// Starts following <paramref name="world"/>, and places the target with no motion on the framing's first goal: the
    /// valid point nearest the player's position lifted by <see cref="Features.CameraLift"/>. Call this when a world is
    /// loaded.
    /// </summary>
    /// <remarks>
    /// It resets the look, the lead and the anchor, so none of them carry over from the previous world.
    /// </remarks>
    public void Follow(WorldNode world)
    {
        _world = world;
        _framing = new CameraFraming(world.World);
        _moveLookTime = 0;
        _stickLookTime = 0;
        _anchor = null;
        _lead = 0;
        _leadVelocity = 0;
        _leadReturnTimeLeft = 0;
        MoveMapCamera();
        MoveTarget(0);
        _phantomCamera.Node3D.Call("teleport_position");
    }

    /// <summary>
    /// Sets the tween durations and the map camera's priority from the game's modes, and freezes a move to or from the
    /// map while the menu is open over it.
    /// </summary>
    /// <remarks>
    /// The tween durations are scaled by <see cref="Features.GameplaySpeed"/>. The host tweens over a duration in game
    /// time. In the map, and on the way back from it, game time runs at the gameplay speed, whatever mode the map was
    /// opened from. Scaling keeps the move at <see cref="MapMoveTime"/> real seconds however slow the game is.
    /// </remarks>
    private void OnGameModeChanged()
    {
        float duration = MapMoveTime * Features.Current.GameplaySpeed;
        _phantomCamera.TweenDuration = duration;
        _mapPhantomCamera.TweenDuration = duration;
        _inMap = _gameModeManager.ModeStates.Contains(GameModeState.Map);
        _mapPhantomCamera.Priority = _inMap ? MapCameraPriority : 0;

        // Only a tween is frozen. Otherwise the host runs under the menu too, so that the view follows a change of the
        // viewport's size.
        bool mapShown = _inMap || _gameModeManager.ModeStates.Contains(GameModeState.EndingMap);
        _mapMoveFrozen =
            mapShown && _gameModeManager.GameMode == GameMode.Menu && _host.TriggerPhantomCameraTween;
        _host.Node.ProcessMode = _mapMoveFrozen ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
    }

    /// <summary>Adds <paramref name="camera"/> to the current tween, and reports the change.</summary>
    private void OnTweenStarted(PhantomCamera3D camera)
    {
        _currentCameras.Add(camera);
        ReportCurrentCameras();
    }

    /// <summary>
    /// Makes <paramref name="camera"/> the only current camera, and reports the change. When a camera other than the
    /// map camera finishes its tween, this calls <see cref="GameModeManager.NotLookingAtMap"/>, which ends
    /// <see cref="GameMode.EndingMap"/>.
    /// </summary>
    private void OnTweenCompleted(PhantomCamera3D camera)
    {
        _currentCameras = [camera];
        ReportCurrentCameras();
        if (!ReferenceEquals(camera, _mapPhantomCamera))
        {
            _gameModeManager.NotLookingAtMap();
        }
    }

    /// <summary>Reports the current cameras to telemetry, as their names joined by arrows.</summary>
    private void ReportCurrentCameras()
    {
        var names = _currentCameras.Select(camera => camera.Node3D.Name.ToString()).ToArray();
        Telemetry.Report(Metric.CurrentCamera, string.Join(" -> ", names));
    }

    /// <summary>
    /// Places the map camera, then moves the target by <paramref name="delta"/> game seconds. The map camera does not
    /// use <paramref name="delta"/>, since it is placed from the world's size and the viewport.
    /// </summary>
    /// <remarks>
    /// The rig is processed before its children, so the phantom camera reads the target's position from this frame.
    /// </remarks>
    public override void _Process(double delta)
    {
        MoveMapCamera();
        MoveTarget((float)delta);
        if (!_mapMoveFrozen)
        {
            // Dividing by the time scale gives real seconds. The scale is never 0.
            MapAmount = Mathf.MoveToward(MapAmount, _inMap ? 1 : 0, (float)(delta / Engine.TimeScale) / MapMoveTime);
        }
        // A layer can't fade, so the camera draws every layer only while the map camera has no part in the view.
        // The map camera stays in the current tween until a tween completes, however often it is interrupted.
        Camera.CullMask = _inMap || _currentCameras.Contains(_mapPhantomCamera) ? MapCullMask : _playCullMask;
    }

    /// <summary>
    /// Positions the map camera over the middle of the world in x and y, and back along z from the world's plane, so
    /// that the whole world fits in the view. The world is fitted at the plane of the tiles' front faces, which is why
    /// 0.5 is added. The viewport is read every frame, as for the play camera, so a resize is followed.
    /// </summary>
    /// <remarks>
    /// The world's half-height must fit within the view, which needs a visible half-height of <c>h</c>. Its half-width
    /// must also fit, which needs a visible half-height of <c>w = half-width × viewport height ÷ viewport width</c>.
    /// The camera stands at the larger of <c>h</c> and <c>w</c>, divided by <c>tan(Fov / 2)</c>, so that the view spans
    /// that half-height at its distance.
    /// </remarks>
    private void MoveMapCamera()
    {
        if (_world is null)
        {
            return;
        }

        Vector2 viewport = GetViewport().GetVisibleRect().Size;
        float h = 0.5f * _world.World.Size.Y;
        float w = 0.5f * _world.World.Size.X * viewport.Y / viewport.X;
        float mapDistance = Math.Max(h, w) / Mathf.Tan(Mathf.DegToRad(Fov / 2));
        // The camera's x and y are rounded to a whole tile, so that it is centred where four tiles meet. Then, at the
        // greatest zoom-out, where a tile is one pixel, the centre of each tile falls on a pixel. Without this, some tiles
        // are drawn too dark. A world with an odd side is off-centre by half a tile.
        _mapPhantomCamera.Node3D.Position = new Vector3(
            MathF.Round(0.5f * _world.World.Size.X),
            MathF.Round(0.5f * _world.World.Size.Y),
            mapDistance + 0.5f);
    }

    /// <summary>
    /// Moves the target to the centre that the framing wants this frame, from the player's position, the lead and the
    /// look.
    /// </summary>
    /// <param name="delta">The frame's length, in game seconds.</param>
    private void MoveTarget(float delta)
    {
        if (_world is null || _framing is null)
        {
            return;
        }

        // The target moves every frame and the player every physics tick, so use the player's interpolated position.
        Vector3 player = _world.Player.GetGlobalTransformInterpolated().Origin;

        float look = StepLook(_world, delta);
        StepLead(_world, delta);

        // The height the camera wants when it is not looking, which is CameraLift above the held anchor.
        float lifted = StepAnchor(_world, player.Y, delta) + Features.Current.CameraLift;
        // The height the camera wants when it is looking all the way in the look's direction.
        float looked = player.Y + LookOffset * MathF.Sign(look);

        Vector2 viewport = GetViewport().GetVisibleRect().Size;
        // Half the view's size in tiles, with the width from the aspect ratio.
        var halfSize = new Vector2(HalfHeight * viewport.X / viewport.Y, HalfHeight);
        // The look's size blends the wanted height from the lifted height (0) to the looked height (1). Blending by the
        // size, rather than scaling the offset, prevents a slight look up from lowering the view.
        var wanted = new Vector2(player.X + _lead, Mathf.Lerp(lifted, looked, MathF.Abs(look)));
        CameraFraming.Result framed = _framing.Frame(new Vector2(player.X, player.Y), wanted, halfSize, delta);
        Telemetry.Report(Metric.CameraWanted, wanted);
        Telemetry.Report(Metric.CameraGoal, framed.Goal);
        Telemetry.Report(Metric.CameraTarget, framed.Centre);
        _target.GlobalPosition = new Vector3(framed.Centre.X, framed.Centre.Y, 0);
    }

    /// <summary>
    /// Advances the look, and returns how far the player is looking, from -1 for all the way down to 1 for all the way
    /// up. It is 0 unless <see cref="PlayerInput.IsLooking"/> is true in <see cref="GameMode.Playing"/>.
    /// </summary>
    /// <param name="world">The world whose player looks.</param>
    /// <param name="delta">The frame's length, in game seconds.</param>
    /// <remarks>
    /// <para>
    /// The two axes that look each ease in on a timer of their own, and their looks add up. Opposite looks therefore
    /// cancel out, and the result never jumps from one axis's look to the other's, as it would if the larger won.
    /// </para>
    /// <para>
    /// <paramref name="delta"/> is already scaled by <see cref="Engine.TimeScale"/>, so dividing by it gives real
    /// seconds. Slow motion therefore does not change how long the player must hold the look input. The division is
    /// safe because the time scale while playing is the gameplay speed, which is never 0.
    /// </para>
    /// </remarks>
    private float StepLook(WorldNode world, float delta)
    {
        PlayerInput input = world.PlayerController.Input;
        if (world.GameMode != GameMode.Playing || !input.IsLooking)
        {
            _moveLookTime = 0;
            _stickLookTime = 0;
            return 0;
        }
        float realDelta = delta / (float)Engine.TimeScale;
        _moveLookTime = input.YAxis != 0 ? _moveLookTime + realDelta : 0;
        _stickLookTime = input.LookYAxis != 0 ? _stickLookTime + realDelta : 0;
        float look = input.YAxis * EaseLook(_moveLookTime - LookDelay) + input.LookYAxis * EaseLook(_stickLookTime);
        return Math.Clamp(look, -1, 1);
    }

    /// <summary>
    /// Returns how much of a look applies, from 0 to 1, once it has been panning for <paramref name="time"/> real
    /// seconds. A negative time is before the pan starts.
    /// </summary>
    /// <remarks>The square makes the start of the look gentle, with the change speeding up over time.</remarks>
    private static float EaseLook(float time)
    {
        float t = Math.Clamp(time / LookTime, 0, 1);
        return t * t;
    }

    /// <summary>
    /// Moves the lead toward its goal, from the horizontal input that the player's controller acts on. While the input
    /// is held, the goal is <see cref="Features.CameraLead"/> in the pressed direction, however far the stick is
    /// pushed, so pressing against a wall still leads. After the input stops, the lead holds for
    /// <see cref="Features.CameraLeadReturnDelay"/> and then returns to zero.
    /// </summary>
    /// <remarks>
    /// The input is the player's while playing, and a script's in a cutscene. The goal follows the input, not the
    /// player's velocity, so stopping doesn't pull the view back. The smoothing time is
    /// <see cref="Features.CameraLeadTime"/>, so a tap moves the lead only a little. The return to zero uses
    /// <see cref="Features.CameraLeadReturnTime"/>. In other modes the lead stays where it is, because the input then
    /// either doesn't move the player or aims a phase.
    /// </remarks>
    private void StepLead(WorldNode world, float delta)
    {
        if (world.GameMode is not (GameMode.Playing or GameMode.Cutscene))
        {
            return;
        }
        float intent = world.PlayerController.Input.XAxis;

        Features features = Features.Current;
        float goal;
        float time;
        if (Math.Abs(intent) > 1e-4f)
        {
            goal = Math.Sign(intent) * features.CameraLead;
            time = features.CameraLeadTime;
            _leadReturnTimeLeft = features.CameraLeadReturnDelay;
        }
        else if (_leadReturnTimeLeft > 0)
        {
            // While the lead holds, its goal is its current value, so it stays where it is.
            goal = _lead;
            time = features.CameraLeadTime;
            _leadReturnTimeLeft = Math.Max(0, _leadReturnTimeLeft - delta);
        }
        else
        {
            goal = 0;
            time = features.CameraLeadReturnTime;
        }
        (_lead, _leadVelocity) = Spring.CriticallyDamped(_lead, _leadVelocity, goal, time, delta);
    }

    /// <summary>
    /// Moves the anchor, which is the height that the view is lifted from, and returns it.
    /// </summary>
    /// <param name="player">The player's height, in tiles.</param>
    /// <param name="delta">The frame's length, in game seconds.</param>
    /// <remarks>
    /// The wanted height when not looking is the anchor plus <see cref="Features.CameraLift"/>. The anchor stays
    /// between <c>player - 2 × CameraLift</c> and <c>player</c>, and holds while the player stays in that range, so a
    /// jump less than <c>2 × CameraLift</c> high doesn't move the view. A fall below the anchor makes the anchor follow
    /// the player at once, to show where they'll land. A higher rise, such as on a platform moving up, pushes the
    /// anchor up, keeping it <c>2 × CameraLift</c> below the player. The wanted height is then <c>CameraLift</c> below
    /// the player, so the player is as far above the view's centre as the lift puts them below it at rest. The view
    /// stays up until the player falls back to the anchor. On the ground, the anchor rises to the player with
    /// exponential smoothing whose time constant is <see cref="Features.CameraLandTime"/>, so landing higher pans the
    /// view rather than jumping it. Stepping down needs no smoothing, because the clamp alone puts the anchor where the
    /// player stands. The look blends the wanted height away, and the framing then moves and clamps the centre. See
    /// <c>docs/designs/rendering.md</c>.
    /// </remarks>
    private float StepAnchor(WorldNode world, float player, float delta)
    {
        float anchor = Math.Clamp(_anchor ?? player, player - 2 * Features.Current.CameraLift, player);
        if (world.Player.OnGround && anchor < player)
        {
            anchor = Smoothing.Exponential(anchor, player, Features.Current.CameraLandTime, delta);
        }
        _anchor = anchor;
        return anchor;
    }

    /// <summary>
    /// Creates a node from the phantom camera addon script at <paramref name="script"/>, within the addon's scripts
    /// folder. Phantom Camera's nodes are GDScript classes. The C# wrappers wrap them but can't create them, so the rig
    /// creates each node from its script.
    /// </summary>
    private static T NewPhantomCameraNode<T>(string script) where T : Node =>
        (T)GD.Load<GDScript>($"res://addons/phantom_camera/scripts/{script}").New();
}
