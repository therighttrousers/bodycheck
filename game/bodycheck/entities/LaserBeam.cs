using System;

using BodyCheck.Core.Entities;

using Godot;

namespace BodyCheck.Entities;

/// <summary>
/// Draws the beam of the <see cref="RobotEntity"/> above it, in the <see cref="LaserStage"/> stages Aiming, Locked and
/// Firing. It plays its sound while the laser is Locked or Firing.
/// <para>
/// The scene needs a child named <c>Beam</c>: a <c>MeshInstance3D</c> whose mesh is one tile long along its Y axis, one
/// tile across in X and Z, and centred on its origin, such as a cylinder. Each frame the beam's transform is set to
/// span the laser at the stage's width. Its surface 0 must have a <c>StandardMaterial3D</c> as its active material, or
/// <c>_Ready</c> throws an <c>InvalidCastException</c>.
/// </para>
/// <para>
/// The optional child named <c>Sound</c> must be an <c>AudioStreamPlayer3D</c>. A child of another type is treated as
/// absent.
/// </para>
/// </summary>
[GlobalClass]
public partial class LaserBeam : Node3D
{
    /// <summary>
    /// The width of the beam while the robot is aiming, in tiles. A pixel is 1/16 of a tile, so the three widths
    /// default to 1, 2 and 6 pixels.
    /// </summary>
    [Export]
    public float AimingWidth { get; set; } = 0.0625f;

    /// <summary>The width of the beam while the laser is locked, in tiles.</summary>
    [Export]
    public float LockedWidth { get; set; } = 0.125f;

    /// <summary>The width of the beam while the laser is firing, in tiles.</summary>
    [Export]
    public float FiringWidth { get; set; } = 0.375f;

    /// <summary>
    /// The colour of the beam while the robot is aiming. A firing beam also fades towards this colour, made fully
    /// transparent, by the end of the shot.
    /// </summary>
    [Export]
    public Color AimingColor { get; set; } = new(1, 0.1f, 0.05f);

    /// <summary>The colour of the beam at the start of the lock, which blends to <see cref="FiringColor"/>.</summary>
    [Export]
    public Color LockedColor { get; set; } = new(1, 0.5f, 0);

    /// <summary>
    /// The colour a locked beam blends to by the end of the lock, and the colour a firing beam keeps until late in the
    /// shot.
    /// </summary>
    [Export]
    public Color FiringColor { get; set; } = new(0.5f, 0.7f, 1);

    /// <summary>The robot that owns this laser, or null when no <see cref="RobotEntity"/> is above this node.</summary>
    private RobotEntity? _robot;

    /// <summary>The beam mesh, which is set up in <see cref="_Ready"/>.</summary>
    private MeshInstance3D _beam = null!;

    /// <summary>
    /// This beam's own copy of the beam's material. Changing its colour doesn't change the shared scene material.
    /// </summary>
    private StandardMaterial3D _material = null!;

    /// <summary>The emission strength the material has in the scene. The flicker scales it.</summary>
    private float _emissionMultiplier;

    /// <summary>Plays while the laser is locked or firing. Null when the scene has no <c>Sound</c> child.</summary>
    private AudioStreamPlayer3D? _sound;

    /// <summary>
    /// Whether the laser was Locked or Firing on the last frame, so the sound starts and stops only on a change. This
    /// isn't whether the sound is playing: the stream may end first, and the sound isn't restarted.
    /// </summary>
    private bool _wasSounding;

    /// <summary>
    /// Sets up the beam. The beam is top level, so it is placed in world space rather than under the robot. Physics
    /// interpolation is off because the beam's transform is set every frame, not in physics steps. The beam stays
    /// hidden until <see cref="_Process"/> has a laser to draw.
    /// </summary>
    public override void _Ready()
    {
        _sound = GetNodeOrNull<AudioStreamPlayer3D>("Sound");
        _beam = GetNode<MeshInstance3D>("Beam");
        _beam.TopLevel = true;
        _beam.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _beam.Visible = false;
        _beam.MaterialOverride = _material = (StandardMaterial3D)_beam.GetActiveMaterial(0).Duplicate();
        _material.Transparency = BaseMaterial3D.TransparencyEnum.AlphaHash;
        _emissionMultiplier = _material.EmissionEnergyMultiplier;
    }

    /// <summary>Finds the robot above this node. This runs each time the node enters the tree.</summary>
    public override void _EnterTree()
    {
        for (Node? node = GetParent(); node is not null; node = node.GetParent())
        {
            if (node is RobotEntity robot)
            {
                _robot = robot;
                return;
            }
        }
    }

    /// <summary>Forgets the robot, so this node doesn't keep it after it leaves the tree.</summary>
    public override void _ExitTree() => _robot = null;

    /// <summary>
    /// Starts or stops the sound when the robot's laser starts or stops sounding, then draws the beam. The beam is
    /// hidden when there is no robot, when the laser is <c>LaserStage.Off</c>, or when its Origin and End are
    /// approximately equal.
    /// </summary>
    public override void _Process(double gameDt)
    {
        bool sounding = _robot?.Laser.Stage is LaserStage.Locked or LaserStage.Firing;
        if (sounding != _wasSounding)
        {
            if (sounding)
            {
                _sound?.Play();
            }
            else
            {
                _sound?.Stop();
            }
            _wasSounding = sounding;
        }

        if (_robot?.Laser is not { Stage: not LaserStage.Off } laser || laser.Origin.IsEqualApprox(laser.End))
        {
            _beam.Visible = false;
            return;
        }

        (float width, Color color) = laser.Stage switch
        {
            LaserStage.Aiming => (AimingWidth, AimingColor),
            LaserStage.Locked => (LockedWidth, GetLockedColor(laser)),
            _ => (FiringWidth, GetFiringColor(laser)),
        };
        // The laser lies in the XY plane. The mesh's Y axis runs along the laser, and its X and Z axes are scaled by
        // the width, so the beam has a square cross-section. The laser's length isn't zero, because the check above
        // returns when its ends are equal, so the normalized vectors are valid.
        Vector3 along = laser.End - laser.Origin;
        Vector3 across = new Vector3(-along.Y, along.X, 0).Normalized() * width;
        Vector3 depth = Vector3.Back * width;
        _beam.GlobalTransform = new Transform3D(new Basis(across, along, depth), (laser.Origin + laser.End) / 2);
        _beam.Visible = true;
        _material.AlbedoColor = color;
        _material.Emission = color;
        _material.EmissionEnergyMultiplier = _emissionMultiplier * GetFlicker(laser);
    }

    /// <summary>
    /// Gets the colour of a locked laser, blending from <see cref="LockedColor"/> to <see cref="FiringColor"/>.
    /// </summary>
    private Color GetLockedColor(Laser laser)
    {
        return LockedColor.Lerp(FiringColor, laser.Progress);
    }

    /// <summary>
    /// Gets the colour of a firing laser. It stays near <see cref="FiringColor"/> and fades to
    /// <see cref="AimingColor"/>, made fully transparent, at the end. The fifth power keeps the colour near the firing
    /// colour until late in the shot.
    /// </summary>
    private Color GetFiringColor(Laser laser)
    {
        return FiringColor.Lerp(AimingColor with { A = 0 }, MathF.Pow(laser.Progress, 5));
    }

    /// <summary>
    /// Gets the brightness factor for the beam. A firing beam flickers, and the flicker dies away as the shot ends.
    /// Other stages don't flicker.
    /// </summary>
    private static float GetFlicker(Laser laser)
    {
        return laser.Stage == LaserStage.Firing
            ? 1 + 0.5f * MathF.Sin(laser.Progress * 2 * MathF.PI * 5) * MathF.Pow(1 - laser.Progress, 0.5f)
            : 1;
    }
}
