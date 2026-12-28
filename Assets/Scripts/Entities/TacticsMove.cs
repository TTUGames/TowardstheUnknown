using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gathers the movement features shared by all moving entities, the player as the enemies
/// </summary>
public class TacticsMove : MonoBehaviour {
    protected TileSearch selectableTiles = TileSearch.Movement();

    // The tiles left to walk, the next one on top
    private Stack<Tile> path = new Stack<Tile>();

    protected Tile currentTile;

    public bool IsMoving { get; private set; }

    /// <summary>The speed of a walk, in meters per second</summary>
    public float WalkSpeed => walkSpeed;

    [SerializeField] private float walkSpeed = 2;
    [SerializeField] private float runSpeed = 4;
    [SerializeField, Tooltip("A move of at least that many tiles is run")] private int runFromTiles = 3;
    [Tooltip("Speed of the pushes, pulls and dashes, which slide the entity without walking")] public float slideSpeed = 9;
    [Tooltip("Speed of a dash that runs (MoveEffect.runs), which its run clip can follow")] public float dashRunSpeed = 6;
    [SerializeField, Tooltip("The point the entity's tile is looked for under")] private Transform tileWatcher;
    [SerializeField, Tooltip("The layers of the tiles")] private LayerMask terrainLayers;

    //A push, pull or dash: no walk animation, fast, and the entity keeps facing the same way when pushed
    private bool isSliding;
    private bool faceSlide;
    // Meters walked since the move started, for its start ramp (EditionProfile.moveRamp)
    private float walked;
    private DashStyle dashStyle;

    /// <summary>
    /// A dash that runs while it slides, then plays its blow on arrival
    /// </summary>
    public class DashStyle
    {
        public readonly AnimationClip arrivalClip;
        public readonly float arrivalSpeed;
        // Real seconds before the arrival the clip starts, so that its blow lands on it
        public readonly float arrivalLead;
        public bool blowStarted;

        public DashStyle(AnimationClip arrivalClip, float arrivalSpeed, float arrivalLead = 0)
        {
            this.arrivalClip = arrivalClip;
            this.arrivalSpeed = arrivalSpeed;
            this.arrivalLead = arrivalLead;
        }
    }

    protected TurnSystem turnSystem;
    // The tiles of the move under way: a long one is run
    private int distanceToTarget;

    protected EntityStats stats;
    private EntityAnimator entityAnimator;

    public Tile CurrentTile => currentTile;

    /// <summary>
    /// The entity's stats, on the same object
    /// </summary>
    public EntityStats Stats => stats != null ? stats : stats = GetComponent<EntityStats>();

    private void Awake() => Init();

    public virtual void Init() {
        entityAnimator = GetComponent<EntityAnimator>();
        stats = GetComponent<EntityStats>();
        turnSystem = TurnSystem.Instance;
    }

    protected void FindSelectableTiles(int minDistance, int maxDistance) {
        selectableTiles.SetRange(minDistance, maxDistance);
        selectableTiles.SearchFrom(CurrentTile);
    }

    /// <summary>
    /// Sets currentTile as the one under this entity
    /// </summary>
    public void SetCurrentTileFromRaycast() {
        Tile t = null;
        if (Physics.Raycast(tileWatcher.position, Vector3.down, out RaycastHit hit, Mathf.Infinity, terrainLayers))
            t = hit.collider.GetComponent<Tile>();
        if (t == null) throw new System.Exception("Could not find this entity's tile from raycast");
        if (currentTile != null) currentTile.SetEntity(null);
        currentTile = t;
        currentTile.SetEntity(this);
    }

    /// <summary>
    /// Called when the entity stops its movement
    /// </summary>
    protected virtual void OnMovementEnd() {
        ClearSelectableTiles();
        IsMoving = false;
        SetMoveAnimation(false, false);
        transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        if (dashStyle != null && !dashStyle.blowStarted) StartBlow();
        dashStyle = null;
    }

    // The dash's blow, its arrival clip
    private void StartBlow()
    {
        dashStyle.blowStarted = true;
        if (dashStyle.arrivalClip != null && entityAnimator != null) entityAnimator.PlayAttack(dashStyle.arrivalClip, dashStyle.arrivalSpeed);
    }

    /// <summary>
    /// Walks to one of the reachable tiles
    /// </summary>
    protected void MoveToTile(Tile destination, bool spendMovementPoints = true) =>
        MoveToTile(destination, selectableTiles.GetPath(destination), spendMovementPoints);

    public void MoveToTile(Tile destination, Stack<Tile> path, bool spendMovementPoints = true) {
        isSliding = false;
        dashStyle = null;
        StartMove(destination, path, spendMovementPoints);
    }

    /// <summary>
    /// Slides along the path without walking nor spending movement points: a push, a pull or a dash
    /// </summary>
    /// <param name="facePath">Turns the entity towards where it goes, for a dash; a pushed entity keeps facing the same way</param>
    /// <param name="dash">A dash that runs: the attack playing is cut for the run, and its blow plays on arrival</param>
    public void SlideToTile(Tile destination, Stack<Tile> path, bool facePath, DashStyle dash = null) {
        isSliding = true;
        faceSlide = facePath;
        dashStyle = dash;
        if (dash != null && entityAnimator != null) entityAnimator.CutAttack();
        StartMove(destination, path, false);
    }

    private void StartMove(Tile destination, Stack<Tile> path, bool spendMovementPoints) {
        IsMoving = true;
        destination.IsTarget = true;

        this.path = path;
        walked = 0;
        distanceToTarget = path.Count;
        if (spendMovementPoints && turnSystem.IsCombat) stats.UseMovement(distanceToTarget);
        ActionManager.AddToTop(new WaitUntilAction(() => {
            Advance();
            if (!IsMoving) Tile.ResetTargetTiles();
            return !IsMoving;
        }));
    }

    /// <summary>
    /// Advances the move by a frame: the frame's time left once a tile is reached goes on to the next one, so that
    /// the entity doesn't stop for a frame on each tile
    /// </summary>
    private void Advance() {
        float time = Time.deltaTime;
        while (true) {
            if (path.Count == 0) {
                OnMovementEnd();
                return;
            }

            Tile next = path.Peek();
            Vector3 target = Room.TileTop(next);

            float distance = Vector3.Distance(transform.position, target);
            if (distance < 0.001f) {
                currentTile.SetEntity(null);
                currentTile = next;
                currentTile.SetEntity(this);
                //Snapped onto the tile, or the small gaps would add up over a path
                transform.position = target;
                path.Pop();
                continue;
            }
            if (time <= 0) return;

            Vector3 heading = (target - transform.position).normalized;
            float speed = slideSpeed;
            //A running dash goes at a speed its run can follow, speeding up from its crouch, and starts its blow ahead of
            //the arrival so that the blow lands on it
            if (isSliding && dashStyle != null)
            {
                SetMoveAnimation(false, true);
                float ramp = Mathf.Lerp(RampFloor, 1, Mathf.SmoothStep(0, 1, walked / Mathf.Max(Edition.Profile.moveRamp, 0.01f)));
                speed = dashRunSpeed * ramp;
                if (entityAnimator != null) entityAnimator.SetLocomotionPace(ramp);
                float remaining = distance + Mathf.Max(0, path.Count - 1);
                if (!dashStyle.blowStarted && remaining <= dashRunSpeed * dashStyle.arrivalLead) StartBlow();
            }
            if (!isSliding)
            {
                bool isRunning = distanceToTarget >= runFromTiles;
                SetMoveAnimation(!isRunning, isRunning);
                float ramp = Ramp(distance);
                speed = (isRunning ? runSpeed : walkSpeed) * ramp;
                //The steps slow with the move, or the feet would slide
                if (entityAnimator != null) entityAnimator.SetLocomotionPace(ramp);
            }
            if (!isSliding || faceSlide) Face(heading, time);
            //Clamped to the target: a long frame must not overshoot it; what it leaves of the frame goes to the next tile
            float step = Mathf.Min(distance, speed * time);
            transform.position = Vector3.MoveTowards(transform.position, target, step);
            walked += step;
            time = step < distance ? 0 : time - step / speed;
        }
    }

    /// <summary>
    /// The walk's speed factor: it eases in over the first <see cref="EditionProfile.moveRamp"/> meters and out over the last
    /// ones, from <see cref="RampFloor"/>, so that the steps start and stop rather than jump; 1 without a ramp, as the original
    /// </summary>
    private float Ramp(float toNextTile)
    {
        float ramp = Edition.Profile.moveRamp;
        if (ramp <= 0) return 1;
        //The rest of the path: to the next tile, then a tile per tile left after it
        float remaining = toNextTile + Mathf.Max(0, path.Count - 1);
        float start = Mathf.SmoothStep(0, 1, walked / ramp), end = Mathf.SmoothStep(0, 1, remaining / ramp);
        return Mathf.Lerp(RampFloor, 1, Mathf.Min(start, end));
    }

    // The speed factor at the very start and end of a walk
    private const float RampFloor = 0.35f;

    /// <summary>
    /// Faces the direction of the move: at once, or turning at the edition's turnSpeed so that the corners of a path don't snap
    /// </summary>
    private void Face(Vector3 heading, float time) {
        float turnSpeed = Edition.Profile.turnSpeed;
        if (turnSpeed <= 0) {
            transform.forward = heading;
            return;
        }
        Facing.TurnTowards(transform, heading, turnSpeed * time);
    }

    private void SetMoveAnimation(bool isWalking, bool isRunning) {
        if (entityAnimator == null) return;
        entityAnimator.SetLocomotion(isWalking, isRunning);
        if (!isWalking && !isRunning) entityAnimator.SetLocomotionPace(1);
    }

    // The turn under way towards a cast's target
    private Coroutine turn;

    /// <summary>
    /// Turns the entity over the seconds given, eased in and out, or at once for 0: the turn under way gives way to it
    /// </summary>
    public void TurnTo(Quaternion facing, float seconds)
    {
        if (turn != null) StopCoroutine(turn);
        turn = null;
        if (seconds > 0) turn = StartCoroutine(Turning(facing, seconds));
        else transform.rotation = facing;
    }

    private IEnumerator Turning(Quaternion facing, float seconds)
    {
        Quaternion from = transform.rotation;
        for (float time = 0; time < seconds; time += Time.deltaTime)
        {
            transform.rotation = Quaternion.Slerp(from, facing, Mathf.SmoothStep(0, 1, time / seconds));
            yield return null;
        }
        transform.rotation = facing;
        turn = null;
    }

    protected virtual void ClearSelectableTiles() => selectableTiles.Clear();

    /// <summary>
    /// The tile the entity is walking to, null if it doesn't move
    /// </summary>
    protected Tile NextTile => path != null && path.Count > 0 ? path.Peek() : null;

    /// <summary>
    /// Stops the move on the tile being reached
    /// </summary>
    public void InterruptMovement() {
        Tile nextTile = NextTile;
        path.Clear();
        if (nextTile != null) path.Push(nextTile);
    }
}
