using Godot;

namespace BodyCheck.Core.Entities;

/// <summary>
/// The sides of a body that touch a collider, such as another body or a tile, in the engine's last step.
/// </summary>
[Flags]
public enum Contacts
{
    None = 0,
    Floor = 1,
    Ceiling = 2,
    Left = 4,
    Right = 8,
}

/// <summary>
/// A point where a box touches a collider, and the normal of the collider's surface there. The normal points out of the
/// collider.
/// </summary>
public readonly record struct ContactPoint(Vector3 Position, Vector3 Normal);

/// <summary>
/// A moment in an entity's behaviour that presentation can react to, such as with a sound. Raise one with
/// <see cref="Entity.RaiseCue"/>.
/// </summary>
/// <remarks>
/// Scenes save a cue as its number, so renumbering the cues gives existing sounds to other cues. Give a new cue a
/// number that no cue has had.
/// </remarks>
public enum EntityCue
{
    /// <summary>The player jumped.</summary>
    Jumped = 0,

    /// <summary>The player began aiming a phase.</summary>
    PhaseBegan = 1,

    /// <summary>The player released a phase with a direction held.</summary>
    PhaseThrown = 2,

    /// <summary>The player released a phase with no direction held.</summary>
    PhaseCancelled = 3,

    /// <summary>The player spawned its block. The cue is raised on the block, not on the player.</summary>
    Spawned = 4,

    /// <summary>
    /// The player pressed spawn where the block doesn't fit, or where there is no room to rise onto it.
    /// </summary>
    SpawnCancelled = 5,

    /// <summary>The door finished opening.</summary>
    DoorOpened = 6,

    /// <summary>The door finished closing.</summary>
    DoorClosed = 7,

    /// <summary>The player crossed to the other strip. The cue is raised after the move.</summary>
    Crossed = 8,

    /// <summary>The player tried to cross to the other strip, but there was no room.</summary>
    CrossCancelled = 9,
}

/// <summary>
/// A physical body in the world: a box that the physics engine moves, which a controller can drive. Create one from a
/// <see cref="BodyTuning"/>, which sets its size, mass and collision layers. The body is the engine's rigid body
/// itself, so the engine's reports about bodies are about entities. It moves only in the XY plane, and rotates about Z
/// only if its tuning allows. The world calls <see cref="Step"/> once per tick. Bounce and the engine's damping are
/// off, so drag is the entity's own force. Friction comes from the tuning's engine friction, except for a
/// <see cref="PlayerEntity"/>, whose friction depends on what it touches and does. A walker's traction and a carrier's
/// steadying are joint motors. The entity is the base node for the advance expressions of its visual's AnimationTree,
/// so they can read its public properties, such as <see cref="OnGround"/>.
/// </summary>
public partial class Entity : RigidBody3D
{
    /// <summary>
    /// How far a box may overlap a collider and still count as only touching it, in tiles. Query boxes shrink by this,
    /// so that they start clear of what they touch, since the engine's casts miss everything when a box starts touching
    /// something. Should be above zero, and above how far short the casts' answers fall, about 0.002 under Jolt.
    /// </summary>
    public const float ContactTolerance = 0.01f;

    /// <summary>
    /// The most contacts the engine reports for one body. Each collider touched gives four, at the corners of a face,
    /// so this allows for 16 colliders, such as the tiles on each side, the floor, the ceiling and other bodies. Past
    /// this, the engine drops contacts, which may be all of the floor's.
    /// </summary>
    private const int MaxContacts = 64;

    /// <summary>
    /// The smallest component of a contact's normal along an axis that makes the contact count as a floor, ceiling or
    /// side on that axis. Should be between 0 and 1.
    /// </summary>
    private const float SideThreshold = 0.7f;

    /// <summary>
    /// The most slides that <see cref="MoveThroughEntities"/> makes around static geometry in one move.
    /// </summary>
    private const int MaxSlides = 4;

    /// <summary>
    /// How fast a steadied body levels to its support's tilt, in radians per second for each radian of tilt. Should be
    /// positive.
    /// </summary>
    private const float LevelingRate = 10;

    private Vector3? _groundContact;

    /// <summary>
    /// The bodies touching this one from above. <see cref="_IntegrateForces"/> clears and refills this list each engine
    /// step, rather than allocating a new one.
    /// </summary>
    private readonly List<Entity> _above = [];

    /// <summary>
    /// The joint that connects this body to its support while the body is carried. Its linear motor acts at the body's
    /// centre, holding it the way a hand behind the head would, and its angular motor levels it. See
    /// docs/designs/movement.md#carrying.
    /// </summary>
    private readonly Generic6DofJoint3D _steadying;
    private bool _steadyingAnchored;
    private Entity? _steadyingAnchor;

    /// <summary>Whether the warning about too many contacts has been pushed. It is pushed only once.</summary>
    private bool _warnedOfMaxContacts;

    /// <summary>Creates a body with the given id and tuning, and an optional visual to show it.</summary>
    /// <param name="id">
    /// Identifies the body in its world and in the game state. Should be unique within the world.
    /// </param>
    /// <param name="tuning">Sets the body's size, mass and collision layers.</param>
    /// <param name="visual">
    /// The node that shows the body. The constructor offsets it by <see cref="AnchorOffset"/>, so that its origin lies
    /// at the body's anchor. If it has an AnimationTree child, the tree's advance expressions read this body's public
    /// properties. Each node under it that implements <see cref="ICuePresenter"/> presents this body's cues.
    /// </param>
    public Entity(string id, BodyTuning tuning, Node3D? visual = null)
    {
        Id = id;
        Tuning = tuning;
        Mass = tuning.Mass();

        AxisLockLinearX = tuning.AxisLockLinearX;
        AxisLockLinearY = tuning.AxisLockLinearY;
        AxisLockLinearZ = true;
        AxisLockAngularX = true;
        AxisLockAngularY = true;
        AxisLockAngularZ = tuning.AxisLockAngularZ;

        // Each body gets its own material, since UpdateFromFeatures changes it.
        PhysicsMaterialOverride = new PhysicsMaterial { Friction = tuning.EngineFriction(), Bounce = 0, Rough = false };
        LinearDampMode = DampMode.Replace;
        LinearDamp = 0;
        // A sleeping body isn't simulated and doesn't run _IntegrateForces, so its contacts would go stale.
        CanSleep = false;
        CollisionLayer = (uint)tuning.CollisionLayer;
        CollisionMask = (uint)tuning.CollisionMask;
        // Contacts are read in _IntegrateForces, which needs contact monitoring.
        ContactMonitor = true;
        MaxContactsReported = MaxContacts;
        // Continuous collision detection is off: with it, a fast body pressed against what it touches stops.
        ContinuousCd = false;

        var size = new Vector3(2 * tuning.HalfSize.X, 2 * tuning.HalfSize.Y, 2 * tuning.HalfDepth);
        AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });

        _steadying = Joints.FreeJoint();
        AddChild(_steadying);

        if (visual is not null)
        {
            visual.Position += AnchorOffset.ToVector3(0);
            Visual = visual;
            AddChild(visual);

            var trees = visual.FindChildren("*", "AnimationTree");
            if (trees.Count > 0)
            {
                if (trees.Count > 1)
                {
                    GD.PushWarning($"Entity visual {visual.Name} has more than one AnimationTree; choosing the first.");
                }
                AnimationTree = (AnimationTree)trees[0];
                AnimationTree.AdvanceExpressionBaseNode = AnimationTree.GetPathTo(this);
            }

            // Presenters that code adds to a visual have no owner, so unowned nodes are searched too.
            _cuePresenters = [.. visual.FindChildren("*", owned: false).OfType<ICuePresenter>()];
        }
    }

    /// <summary>
    /// The node that shows the body, or null. It is offset by <see cref="AnchorOffset"/> when the body is created.
    /// </summary>
    protected Node3D? Visual { get; }
    /// <summary>The AnimationTree in the visual, or null. Its expressions read the properties of this body.</summary>
    protected AnimationTree? AnimationTree { get; }

    /// <summary>
    /// Poses the visual to match this body's animation properties, without time passing. Call it once the controller
    /// has set them for the first time, so that no frame shows the visual's unanimated pose.
    /// </summary>
    internal void PoseVisual() => AnimationTree?.Advance(0);

    /// <summary>The nodes in the visual that present this body's cues. Empty if the body has no visual.</summary>
    private readonly ICuePresenter[] _cuePresenters = [];

    /// <summary>
    /// Raised with each cue that the body raises. Subscribe to react to a moment from outside the body's visual, which
    /// receives its cues through <see cref="ICuePresenter"/> instead.
    /// </summary>
    public event Action<EntityCue>? CueRaised;

    /// <summary>
    /// Passes <paramref name="cue"/> to each <see cref="ICuePresenter"/> in the visual, then raises
    /// <see cref="CueRaised"/> with it. Call it when the cue's moment occurs.
    /// </summary>
    public void RaiseCue(EntityCue cue)
    {
        foreach (ICuePresenter presenter in _cuePresenters)
        {
            presenter.Present(cue);
        }
        CueRaised?.Invoke(cue);
    }

    /// <summary>
    /// The controller that drives this body, or null if none does. Setting a controller built for another body throws.
    /// </summary>
    public IController<Entity>? Controller
    {
        get;
        set
        {
            if (value is not null && value.Entity != this)
            {
                throw new ArgumentException("The controller was built for another entity.", nameof(value));
            }
            field = value;
        }
    }

    /// <summary>
    /// Whether the body is live: not removed, and not being freed. It turns false as soon as
    /// <see cref="IWorldView.RemoveEntity"/> is called on it. Check this before using a body the world may have removed,
    /// since a script or action about the body is scoped to it and ends when the body goes.
    /// </summary>
    public bool IsLive() => !IsRemoved && IsInstanceValid(this) && !IsQueuedForDeletion();

    /// <summary>
    /// Whether removal of this body has been requested. The world removes the body and frees it at the end of the tick.
    /// </summary>
    public bool IsRemoved { get; internal set; }

    /// <summary>
    /// Drops this body's references to <paramref name="removed"/>, which the world has removed. Call this on every
    /// other body when one is removed. Subclasses that track more references override this and call the base.
    /// </summary>
    internal virtual void EntityRemoved(Entity removed)
    {
        bool remembered = _above.Remove(removed);
        if (Support == removed)
        {
            Support = null;
            remembered = true;
        }
        if (_steadyingAnchor == removed)
        {
            _steadyingAnchored = false;
            _steadyingAnchor = null;
            remembered = true;
        }
        if (remembered)
        {
            Sleeping = false;
        }
    }

    /// <summary>The id that identifies the body in its world and in the game state.</summary>
    public string Id { get; }

    /// <summary>
    /// The tuning the body was created with. Features change the body through its functions: carrying and ground
    /// friction values are read when used, and mass and engine friction when the features change.
    /// </summary>
    public BodyTuning Tuning { get; }

    /// <summary>
    /// The body's global transform once every controller in its world is ready, before the world's first tick. Use it to
    /// put a body back where the world started it. It is the identity until the world records it.
    /// </summary>
    public Transform3D InitialTransform { get; internal set; } = Transform3D.Identity;

    /// <summary>Half the size of the body's box, in tiles.</summary>
    public Vector2 HalfSize => Tuning.HalfSize;

    /// <summary>The strip that contains the body's centre.</summary>
    public Strip Strip => Strip.At(Position.Z);

    /// <summary>Whether this body and <paramref name="other"/> overlap along Z, so that they can touch.</summary>
    public bool SharesDepthWith(Entity other) =>
        MathF.Abs(Position.Z - other.Position.Z) < Tuning.HalfDepth + other.Tuning.HalfDepth;

    /// <summary>
    /// The offset of the visual from the body's origin, which puts the visual's origin at the tuning's anchor. The
    /// default anchor is at the bottom of the box.
    /// </summary>
    public Vector2 AnchorOffset => 2 * HalfSize * Tuning.Anchor;

    /// <summary>The sides of the body that touched a collider in the engine's last step.</summary>
    public Contacts Contacts { get; private set; }

    /// <summary>
    /// The number of engine steps whose contacts the body has recorded. It changes only during the engine's step, so it
    /// identifies the step that <see cref="Contacts"/> comes from, whatever order the entities step in.
    /// </summary>
    public long ContactSteps { get; private set; }

    /// <summary>
    /// The body this one stands on in the engine's last step, or null if none of its floor contacts is a body.
    /// </summary>
    public Entity? Support { get; private set; }

    /// <summary>
    /// The bodies touching this one from above in the engine's last step. This includes a body that only bumps this one
    /// from below, such as a platform, as well as the bodies it carries.
    /// </summary>
    public IReadOnlyList<Entity> Above => _above;

    /// <summary>The bodies above this one that can be carried, which this body carries.</summary>
    public IEnumerable<Entity> Carried => _above.Where(above => above.Tuning.CanBeCarried);

    /// <summary>
    /// The mass of this body plus that of the bodies it carries, which move with it when it is pushed. It doesn't
    /// include what those bodies carry in turn, so it approximates the load.
    /// </summary>
    public float LoadedMass => Mass + Carried.Sum(carried => carried.Mass);

    /// <summary>
    /// The middle of the floor contacts with the support, or with the tiles when there is no support. Null if the body
    /// isn't on the ground.
    /// </summary>
    protected Vector3? GroundContact => _groundContact;

    /// <summary>Whether the body touched a floor in the engine's last step.</summary>
    public bool OnGround => Contacts.HasFlag(Contacts.Floor);

    /// <summary>Whether the body touched a floor in the engine's last step after being in the air.</summary>
    public bool Landed { get; private set; }

    /// <summary>
    /// The velocity of the surface where the body touches the floor, or zero on tiles and in the air. It differs from
    /// the support's own velocity when the support spins. Subtract it from <see cref="RigidBody3D.LinearVelocity"/> to
    /// get the body's velocity over the floor.
    /// </summary>
    public Vector3 GroundVelocity { get; private set; }

    /// <summary>The body's weight: its mass times the pull of gravity.</summary>
    public float Weight => Mass * -GetGravity().Y;

    /// <summary>
    /// Sets the gravity scale at the start of the next tick, after the engine's step, so that what controllers reckoned
    /// with this tick, such as <see cref="Weight"/>, still applies through this tick's engine step. Receives the scale
    /// to set and the defer that runs the change. Use this instead of setting <c>GravityScale</c> directly, so that the
    /// result doesn't depend on the order in which entities step. Use this to suspend gravity during a phase, then
    /// restore it.
    /// </summary>
    public void SetGravityScaleAfterPhysicsStep(float scale, IDefer defer) =>
        defer.RunAfterPhysicsStep(() => base.GravityScale = scale);

    /// <summary>
    /// Updates the mass and friction from the current features. The world calls this only when the features have
    /// changed, at the start of the next tick, before any entity steps, so that every entity and controller sees the
    /// same values in that tick.
    /// </summary>
    public void UpdateFromFeatures()
    {
        float mass = Tuning.Mass();
        if (Mass != mass)
        {
            Mass = mass;
        }
        UpdateFrictionFromFeatures();
    }

    /// <summary>
    /// Sets the friction from the tuning's engine friction. Subclasses override this to set friction differently.
    /// </summary>
    protected virtual void UpdateFrictionFromFeatures() => SetFriction(Tuning.EngineFriction(), rough: false);

    /// <summary>
    /// Sets the friction and roughness of the body's physics material. Where two bodies touch, the engine uses the
    /// smaller coefficient, except that a rough one wins, and of two rough ones, the larger. Writes only the values
    /// that change, since Godot reloads the material on every write, even to the same value.
    /// </summary>
    protected void SetFriction(float friction, bool rough)
    {
        PhysicsMaterial material = PhysicsMaterialOverride;
        if (material.Friction != friction)
        {
            material.Friction = friction;
        }
        if (material.Rough != rough)
        {
            material.Rough = rough;
        }
    }

    private float? CarrySteadying => Tuning.CarrySteadying?.Invoke();
    private float? CarryTorque => Tuning.CarryTorque?.Invoke();

    /// <summary>
    /// Moves the body toward <paramref name="destination"/>, passing through other bodies. It slides along static
    /// geometry, so it may stop short. Use this to move a body through another, such as when phasing. Disables the
    /// body's motors first. Call this from <see cref="IDefer.RunAfterEntitySteps"/>, so that controllers stepped later
    /// still see the world as of the engine's last step. The body's velocity is unchanged, and the engine pushes it
    /// apart from anything it overlaps.
    /// </summary>
    /// <param name="interpolated">
    /// Pass true to preserve physics interpolation, so the visual glides to the new position. Otherwise it snaps.
    /// </param>
    public void MoveThroughEntities(Vector3 destination, bool interpolated = false)
    {
        DisableMotors();

        uint mask = CollisionMask;
        CollisionMask = (uint)PhysicsLayer.Static;
        Vector3 motion = destination - Position;
        for (int i = 0; i <= MaxSlides && MoveAndCollide(motion) is KinematicCollision3D collision; i++)
        {
            motion = collision.GetRemainder().Slide(collision.GetNormal());
        }
        CollisionMask = mask;

        if (!interpolated)
        {
            ResetPhysicsInterpolation();
        }
    }

    /// <summary>
    /// Teleports the body to <paramref name="destination"/> without collision checks, so use it only for a place
    /// already found clear of tiles, such as one that <see cref="RoomToMove"/> allows. Disables the body's motors
    /// first. The body's velocity is unchanged, and the engine pushes it apart from anything it overlaps. Call this
    /// from <see cref="IDefer.RunAfterEntitySteps"/>, as for <see cref="MoveThroughEntities"/>.
    /// </summary>
    /// <param name="interpolated">
    /// Pass true to preserve physics interpolation, so the visual glides to the new position. Otherwise it snaps.
    /// </param>
    public void MoveTo(Vector3 destination, bool interpolated = false)
    {
        DisableMotors();
        GlobalPosition = destination;
        if (!interpolated)
        {
            ResetPhysicsInterpolation();
        }
    }

    // The queries' parameters, shapes and results are created once for each body, when first used, and reused. Each
    // query would otherwise create objects that only a finalizer releases.
    private SphereShape3D QuerySphere => field ??= new();

    private PhysicsShapeQueryParameters3D SphereQuery => field ??= new() { Shape = QuerySphere, Exclude = [GetRid()] };

    private PhysicsIntersectShapeResult3D SphereResult => field ??= new() { MaxIntersections = 32 };

    private BoxShape3D QueryBox => field ??= new();

    private PhysicsShapeQueryParameters3D BoxQuery => field ??= new() { Shape = QueryBox, Exclude = [GetRid()] };

    private PhysicsCastMotionResult3D BoxCastResult => field ??= new();

    private PhysicsGetRestInfoResult3D BoxRestResult => field ??= new();

    private PhysicsRayQueryParameters3D RayQuery => field ??= new() { Exclude = [GetRid()] };

    private PhysicsIntersectRayResult3D RayResult => field ??= new();

    /// <summary>
    /// Returns the colliders that overlap a sphere of <paramref name="radius"/> at <paramref name="center"/>, not
    /// counting this body. Requires the body to be in a world.
    /// </summary>
    public IReadOnlyList<GodotObject> Overlapping(float radius, Vector3 center)
    {
        QuerySphere.Radius = radius;
        SphereQuery.Transform = new Transform3D(Basis.Identity, center);
        GetWorld3D().DirectSpaceState.IntersectShapeInto(SphereQuery, SphereResult);
        var colliders = new GodotObject[SphereResult.GetIntersectionCount()];
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i] = SphereResult.GetCollider(i);
        }
        return colliders;
    }

    /// <summary>
    /// Casts a ray from <paramref name="from"/> to <paramref name="to"/> against <paramref name="layers"/>, not
    /// counting this body. Returns the point and collider that the ray first hits, or null if it hits none.
    /// </summary>
    public (Vector3 Position, GodotObject Collider)? CastRay(Vector3 from, Vector3 to, PhysicsLayer layers)
    {
        RayQuery.From = from;
        RayQuery.To = to;
        RayQuery.CollisionMask = (uint)layers;
        return GetWorld3D().DirectSpaceState.IntersectRayInto(RayQuery, RayResult)
            ? (RayResult.Position, RayResult.Collider)
            : null;
    }

    /// <summary>
    /// Returns how far a box of <paramref name="halfSize"/> at <paramref name="center"/> can move along
    /// <paramref name="direction"/> before it hits something on <paramref name="layers"/>, up to
    /// <paramref name="distance"/>. The result is <paramref name="distance"/> if the box meets nothing, so a smaller
    /// result means it meets something, and the box then ends touching that thing, short only by the cast's own error.
    /// The box is as deep as this body, and doesn't count this body. It isn't stopped by what it only touches where it
    /// starts, and it may not be stopped by what it starts overlapping by more than <see cref="ContactTolerance"/>. The
    /// answer is as of the engine's last step.
    /// </summary>
    /// <param name="direction">Should be a unit vector.</param>
    public float RoomToMove(Vector2 halfSize, Vector3 center, Vector3 direction, float distance, PhysicsLayer layers)
    {
        var query = ShrunkBoxQuery(halfSize, center, (distance + ContactTolerance) * direction, layers);
        // The result is written even when the box meets nothing, with a safe fraction of 1.
        GetWorld3D().DirectSpaceState.CastMotionInto(query, BoxCastResult);
        float safe = BoxCastResult.SafeFraction;
        // Equal to safe * (distance + ContactTolerance) - ContactTolerance. This form stops the tolerance absorbing a
        // small distance, which matters when safe is near 1.
        return Math.Clamp(safe * distance + (safe - 1.0f) * ContactTolerance, 0, distance);
    }

    /// <summary>
    /// Returns a contact point between a box of <paramref name="halfSize"/> at <paramref name="center"/> and something
    /// on <paramref name="layers"/>, or null if the shrunk box overlaps nothing. A collider merely flush with the box,
    /// such as a wall beside it, doesn't count. The box doesn't count this body. It shrinks by
    /// <see cref="ContactTolerance"/>, as <see cref="RoomToMove"/> does, so that it overlaps only what that cast meets.
    /// </summary>
    public ContactPoint? GetNearestContact(Vector2 halfSize, Vector3 center, PhysicsLayer layers)
    {
        var query = ShrunkBoxQuery(halfSize, center, Vector3.Zero, layers);
        return GetWorld3D().DirectSpaceState.GetRestInfoInto(query, BoxRestResult)
            ? new ContactPoint(Position: BoxRestResult.Point, Normal: BoxRestResult.Normal)
            : null;
    }

    /// <summary>
    /// Returns <see cref="BoxQuery"/>, set to a box of <paramref name="halfSize"/> shrunk by
    /// <see cref="ContactTolerance"/> on each side.
    /// </summary>
    private PhysicsShapeQueryParameters3D ShrunkBoxQuery(
        Vector2 halfSize, Vector3 center, Vector3 motion, PhysicsLayer layers)
    {
        QueryBox.Size = new Vector3(2 * (halfSize.X - ContactTolerance), 2 * (halfSize.Y - ContactTolerance), 2 * Tuning.HalfDepth);
        BoxQuery.Transform = new Transform3D(Basis.Identity, center);
        BoxQuery.Motion = motion;
        BoxQuery.CollisionMask = (uint)layers;
        return BoxQuery;
    }

    /// <summary>
    /// Runs one tick for the body: steadies it, runs its controller, and applies drag. Call this once per tick, before
    /// the engine's step. Receives the tick's length in game time and in real time, and the defer for changes that must
    /// wait until the entities have stepped. Game time is shortened by the engine's time scale, and real time isn't.
    /// Pass false for <paramref name="controlled"/> to skip the controller, as when controllers are disabled.
    /// </summary>
    public void Step(float gameDt, float realDt, IDefer defer, bool controlled = true)
    {
        // A motor's push lasts one tick, like a force, so motors are turned off here unless used again.
        DisableMotors();

        Steady();

        if (controlled)
        {
            Control(gameDt, realDt, defer);
        }

        ApplyCentralForce(-Tuning.Drag * LinearVelocity);

        // The friction change is deferred until every entity has stepped, so the result doesn't depend on step order.
        SetFrictionAfterEntitySteps(defer);
    }

    /// <summary>
    /// Runs the controller for one tick instead of <see cref="Step"/>, while the game is paused because a controller
    /// asked (<see cref="RequestsPause"/>). No game time passes. Receives the tick's length in real time and the defer.
    /// </summary>
    public void StepPaused(float realDt, IDefer defer) => Controller?.ApplyPaused(realDt, defer);

    /// <summary>Whether the controller asks the game to pause, such as while a phase is aimed.</summary>
    public bool RequestsPause => Controller?.RequestsPause ?? false;

    /// <summary>
    /// Sets the friction after the entities have stepped, for this tick's engine step. The base does nothing, so other
    /// bodies keep their tuning's friction. A subclass whose friction depends on what it touches and does overrides
    /// this. Receives the defer that runs the change.
    /// </summary>
    protected virtual void SetFrictionAfterEntitySteps(IDefer defer)
    {
    }

    /// <summary>
    /// Steadies this body on its support, and levels it. A body that can't be carried isn't steadied. Nothing is
    /// steadied while the body or its support is in the air, so that jumping or falling can drop what the body carries.
    /// The linear motor matches the speed of this body's centre to its support's, so that friction at the base needn't,
    /// and so that the body doesn't tip. Levelling is needed because steadying alone would stop a tilted body from
    /// settling.
    /// </summary>
    private void Steady()
    {
        if (!OnGround || !Tuning.CanBeCarried || Support is { OnGround: false })
        {
            return;
        }

        bool steadied = false;
        // The steadying motor applies only over the support's width, so a body beyond its edge can still fall off.
        if (Support?.CarrySteadying is float steadying && MathF.Abs(Position.X - Support.Position.X) <= Support.HalfSize.X)
        {
            steadied = true;
            if (!_steadyingAnchored || Support != _steadyingAnchor)
            {
                _steadyingAnchored = true;
                _steadyingAnchor = Support;
                Joints.Anchor(_steadying, nodeA: Support, nodeB: this, Position);
            }
            _steadying.SetParamX(Generic6DofJoint3D.Param.LinearMotorTargetVelocity, 0);
            _steadying.SetParamX(Generic6DofJoint3D.Param.LinearDriveForceLimit, steadying);
            _steadying.SetFlagX(Generic6DofJoint3D.Flag.EnableLinearMotor, true);
        }

        if (steadied && Support!.CarryTorque is float torque && torque > 0 && !AxisLockAngularZ)
        {
            const float Quarter = MathF.PI / 2;
            // Wraps the tilt to within 45 degrees either way, so that the body levels by the smaller turn.
            float tilt = Mathf.Wrap(Rotation.Z - Support.Rotation.Z, -Quarter / 2, Quarter / 2);
            _steadying.SetParamZ(Generic6DofJoint3D.Param.AngularMotorTargetVelocity, LevelingRate * tilt);
            _steadying.SetParamZ(Generic6DofJoint3D.Param.AngularDriveTorqueLimit, torque);
            _steadying.SetFlagZ(Generic6DofJoint3D.Flag.EnableAngularMotor, true);
        }
    }

    /// <summary>
    /// Turns off the steadying motors, so that they don't fight a move. Subclasses that add motors override this and
    /// call the base.
    /// </summary>
    protected virtual void DisableMotors()
    {
        _steadying.SetFlagX(Generic6DofJoint3D.Flag.EnableLinearMotor, false);
        _steadying.SetFlagZ(Generic6DofJoint3D.Flag.EnableAngularMotor, false);
    }

    /// <summary>
    /// Runs the controller's <see cref="IController{Entity}.Apply"/> for this tick. Subclasses override this to act
    /// around the controller, and call the base.
    /// </summary>
    protected virtual void Control(float gameDt, float realDt, IDefer defer) =>
        Controller?.Apply(gameDt, realDt, defer);

    /// <summary>
    /// Records the body's contacts for the engine's step: which sides touch, the support, the bodies above, and the
    /// ground velocity. The engine calls this between its steps.
    /// </summary>
    public override void _IntegrateForces(PhysicsDirectBodyState3D state)
    {
        bool wasOnGround = OnGround;
        var contacts = Contacts.None;
        Entity? support = null;
        _above.Clear();
        Rid groundCollider = default;
        Vector3 groundContact = Vector3.Zero;
        int groundContacts = 0;
        if (state.GetContactCount() >= MaxContacts && !_warnedOfMaxContacts)
        {
            _warnedOfMaxContacts = true;
            GD.PushWarning($"{Name} has {MaxContacts} contacts, as many as the engine reports, so it may have lost some.");
        }
        for (int i = 0; i < state.GetContactCount(); i++)
        {
            // A contact's normal points away from the other collider, towards this body.
            Vector3 normal = state.GetContactLocalNormal(i);
            if (normal.Y > SideThreshold)
            {
                contacts |= Contacts.Floor;
                // The first floor contact that is a body becomes the support.
                support ??= state.GetContactColliderObject(i) as Entity;
            }
            else if (normal.Y < -SideThreshold)
            {
                contacts |= Contacts.Ceiling;
                // A body touching this one's ceiling is above it, and may be carried.
                if (state.GetContactColliderObject(i) is Entity above && !_above.Contains(above))
                {
                    _above.Add(above);
                }
            }
            else if (normal.X > SideThreshold)
            {
                contacts |= Contacts.Left;
            }
            else if (normal.X < -SideThreshold)
            {
                contacts |= Contacts.Right;
            }
        }

        for (int i = 0; i < state.GetContactCount(); i++)
        {
            // Only floor contacts on one collider count, so that the ground contact lies on a single surface.
            if (state.GetContactLocalNormal(i).Y <= SideThreshold
                || (support is not null && state.GetContactColliderObject(i) != support))
            {
                continue;
            }
            if (groundContacts == 0)
            {
                groundCollider = state.GetContactCollider(i);
            }
            if (state.GetContactCollider(i) == groundCollider)
            {
                groundContact += state.GetContactLocalPosition(i);
                groundContacts++;
            }
        }

        Contacts = contacts;
        ContactSteps++;
        Support = support;
        Landed = !wasOnGround && OnGround;
        _groundContact = groundContacts > 0 ? groundContact / groundContacts : null;
        // The engine's contacts also report the support's velocity, but from the middle of the step, after the
        // support's forces act and before this body's weight pushes back. A platform's thrust holds up this body's
        // weight, so the platform would seem to rise under this body, by more the lighter the platform. The support's
        // own velocity here is the one that the controllers read in the next tick, as this body's is. Recording it now
        // means that an impulse a controller gives the support in that tick doesn't change it, whatever order the
        // entities step in. A body's box is centred on its origin, so its position is its centre of mass. Tiles don't
        // move, so the ground velocity is zero without a support.
        GroundVelocity = support is not null && _groundContact is Vector3 contact
            ? support.LinearVelocity + support.AngularVelocity.Cross(contact - support.GlobalPosition)
            : Vector3.Zero;
    }
}
