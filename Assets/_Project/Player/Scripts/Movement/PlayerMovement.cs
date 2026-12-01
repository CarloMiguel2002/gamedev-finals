using System;
using System.Collections.Generic;
using UnityEngine;

namespace Showrunner.Player
{
    public enum MovementStateId : byte { Ground, Air, Slide, WallRun, Mantle, Vault, WallClimb, LedgeHang, Roll, Stumble }

    public enum JumpKind : byte { Ground, Coyote, Slide, Wall, Ledge }

    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputState))]
    [DefaultExecutionOrder(MovementOrder.Movement)]
    public class PlayerMovement : MonoBehaviour
    {
        public const float TickRate = 60f;
        const float TickDelta = 1f / TickRate;
        const int MaxTicksPerFrame = 6;
        const float GroundStickSpeed = 2f;
        const float JumpGroundIgnoreTime = 0.1f;

        [SerializeField] MovementProfile profile;
        [SerializeField] Transform viewRoot;
        [SerializeField] Transform cameraRoot;
        [SerializeField] LayerMask collisionLayers = ~0;
        [SerializeField] float groundSnapDistance = 0.5f;

        public MovementProfile Profile => profile;
        public MovementStateId State => current.Id;
        public MovementStateId PreviousState { get; private set; }
        public float TimeInState { get; private set; }

        public Vector3 Velocity => velocity;
        public Vector3 HorizontalVelocity => MovementUtility.Flat(velocity);
        public float HorizontalSpeed => HorizontalVelocity.magnitude;

        public bool IsGrounded { get; private set; }
        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public bool IsCrouched { get; private set; }
        public bool IsSprinting => State == MovementStateId.Ground && SprintHeld && MoveInput.y > 0.1f;
        public float AirTime { get; internal set; }

        public Vector3 WallNormal { get; internal set; }
        public Vector3 WallRunDirection { get; internal set; }
        public int WallSide => State == MovementStateId.WallRun ? wallSide : 0;

        public Vector3 LedgePoint { get; internal set; }
        public Vector3 LedgeNormal { get; internal set; }
        public float TraversalProgress { get; internal set; }
        public bool IsTraversing => State == MovementStateId.Mantle || State == MovementStateId.Vault ||
                                    State == MovementStateId.LedgeHang;

        public Transform ViewRoot => viewRoot;
        public Transform CameraRoot => cameraRoot;
        public float StandingEyeHeight => cameraRootStandingY;
        public float EyeHeight => cameraRootStandingY - (standingHeight - (Controller != null ? Controller.height : standingHeight));
        public LayerMask CollisionLayers => collisionLayers;

        public event Action<MovementStateId, MovementStateId> StateChanged;
        public event Action<JumpKind> Jumped;
        public event Action<float> Landed;
        public event Action Teleported;

        internal Vector3 velocity;
        internal CharacterController Controller { get; private set; }
        internal Vector2 MoveInput { get; private set; }
        internal Vector3 WishDirection { get; private set; }
        internal Vector3 Forward => MovementUtility.Flat(transform.forward).normalized;
        internal Vector3 Feet => MovementUtility.Feet(Controller);
        internal bool SprintHeld { get; private set; }
        internal bool CrouchHeld { get; private set; }
        internal bool CrouchPressed { get; private set; }
        internal bool JumpBuffered => jumpBufferTimer > 0f;
        internal float CoyoteTimer;
        internal float SimTime { get; private set; }
        internal float LastSlideEndTime = -999f;
        internal Vector3 LastWallNormal;
        internal float LastWallTime = -999f;
        internal int wallSide;
        internal float WallCoyoteTimer;
        internal bool WallClimbUsed;
        internal float LedgeReleaseTime = -999f;
        internal float LastCrouchPressTime = -999f;

        internal float WishSpeed
        {
            get
            {
                if (WishDirection == Vector3.zero) return 0f;
                float top = IsCrouched && IsGrounded ? profile.crouchSpeed
                          : SprintHeld && MoveInput.y > 0.1f ? profile.sprintSpeed
                          : profile.walkSpeed;
                return input.analogMovement ? top * Mathf.Clamp01(MoveInput.magnitude) : top;
            }
        }

        PlayerInputState input;
        MovementState[] states;
        MovementState current;

        float accumulator;
        float jumpBufferTimer;
        float groundIgnoreTimer;
        bool crouchPressLatched;
        bool lastMoveHitBelow;

        float standingHeight;
        float feetOffset;
        float cameraRootStandingY;

        Vector3 prevTickPosition, lastTickPosition;
        readonly List<ControllerColliderHit> moveHits = new List<ControllerColliderHit>();

        void Awake()
        {
            Controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputState>();
            if (profile == null)
            {
                Debug.LogWarning("PlayerMovement: no Movement Profile assigned; using default values.", this);
                profile = ScriptableObject.CreateInstance<MovementProfile>();
            }

            standingHeight = Controller.height;
            feetOffset = MovementUtility.FeetOffset(Controller);
            if (cameraRoot != null) cameraRootStandingY = cameraRoot.localPosition.y;

            states = new MovementState[]
            {
                new GroundState(this), new AirState(this), new SlideState(this), new WallRunState(this), new MantleState(this),
                new VaultState(this), new WallClimbState(this), new LedgeHangState(this), new RollState(this), new StumbleState(this),
            };
            current = states[(int)MovementStateId.Air];
            current.Enter(MovementStateId.Air);
            prevTickPosition = lastTickPosition = transform.position;
        }

        void OnDisable()
        {
            if (viewRoot != null) viewRoot.localPosition = Vector3.zero;
            accumulator = 0f;
        }

        void OnEnable() => prevTickPosition = lastTickPosition = transform.position;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (input.ConsumeJumpPress()) jumpBufferTimer = Mathf.Max(profile.jumpBufferTime, TickDelta);
            if (input.ConsumeCrouchPress()) crouchPressLatched = true;

            accumulator += dt;
            int ticks = 0;
            while (accumulator >= TickDelta && ticks < MaxTicksPerFrame)
            {
                Tick(TickDelta);
                accumulator -= TickDelta;
                ticks++;
            }
            if (ticks == MaxTicksPerFrame) accumulator = Mathf.Min(accumulator, TickDelta);

            InterpolateView();
        }

        void Tick(float dt)
        {
            prevTickPosition = transform.position;
            SimTime += dt;
            TimeInState += dt;
            jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - dt);
            groundIgnoreTimer = Mathf.Max(0f, groundIgnoreTimer - dt);
            CoyoteTimer = Mathf.Max(0f, CoyoteTimer - dt);
            WallCoyoteTimer = Mathf.Max(0f, WallCoyoteTimer - dt);

            ReadInput();
            ProbeGround();
            if (IsGrounded) WallClimbUsed = false;
            UpdateStance(dt);

            bool groundedBefore = IsGrounded;
            current.Tick(dt);

            if (current.UsesPhysicsMove)
            {
                MoveAndCollide(dt);
                bool jumped = velocity.y > 0.01f;
                bool onGroundState = State == MovementStateId.Ground || State == MovementStateId.Slide;
                if (onGroundState && groundedBefore && !jumped && !lastMoveHitBelow) SnapToGround();
            }

            CrouchPressed = false;
            lastTickPosition = transform.position;
        }

        void ReadInput()
        {
            MoveInput = input.move;
            WishDirection = MovementUtility.WishDirection(transform, MoveInput);
            SprintHeld = input.sprint;
            CrouchHeld = input.crouch;
            CrouchPressed = crouchPressLatched;
            crouchPressLatched = false;
            if (CrouchPressed) LastCrouchPressTime = SimTime;
        }

        void ProbeGround()
        {
            CharacterController cc = Controller;
            float castRadius = cc.radius * 0.9f;
            Vector3 origin = MovementUtility.Feet(cc) + Vector3.up * cc.radius;
            float distance = cc.radius - castRadius + cc.skinWidth + 0.08f;
            bool hit = MovementUtility.SphereCast(cc, origin, castRadius, Vector3.down, distance, collisionLayers, out RaycastHit ground);
            bool walkable = hit && ground.normal.y >= Mathf.Cos(cc.slopeLimit * Mathf.Deg2Rad);

            bool canGround = groundIgnoreTimer <= 0f && velocity.y <= 0.01f;
            IsGrounded = canGround && (walkable || lastMoveHitBelow);
            GroundNormal = walkable ? ground.normal : Vector3.up;
        }

        void MoveAndCollide(float dt)
        {
            moveHits.Clear();
            CollisionFlags flags = Controller.Move(velocity * dt);
            lastMoveHitBelow = (flags & CollisionFlags.Below) != 0;

            float stepTop = MovementUtility.Feet(Controller).y + Controller.stepOffset + 0.01f;
            foreach (ControllerColliderHit hit in moveHits)
            {
                Vector3 n = hit.normal;
                if (n.y <= -0.7f)
                {
                    if (velocity.y > 0f) velocity.y = 0f;
                }
                else if (n.y < 0.7f && hit.point.y > stepTop)
                {
                    Vector3 flatNormal = MovementUtility.Flat(n).normalized;
                    float into = Vector3.Dot(MovementUtility.Flat(velocity), flatNormal);
                    if (into < 0f) velocity -= flatNormal * into;
                }
            }
        }

        void OnControllerColliderHit(ControllerColliderHit hit) => moveHits.Add(hit);

        void SnapToGround()
        {
            CharacterController cc = Controller;
            float castRadius = cc.radius * 0.9f;
            Vector3 origin = MovementUtility.Feet(cc) + Vector3.up * cc.radius;
            float distance = cc.radius - castRadius + groundSnapDistance + cc.skinWidth;
            if (!MovementUtility.SphereCast(cc, origin, castRadius, Vector3.down, distance, collisionLayers, out RaycastHit hit)) return;
            if (hit.normal.y < Mathf.Cos(cc.slopeLimit * Mathf.Deg2Rad)) return;
            float drop = hit.distance - (cc.radius - castRadius);
            if (drop > 0.001f) cc.Move(Vector3.down * (drop + 0.01f));
            lastMoveHitBelow = true;
        }

        internal void GroundAccelerate(float wishSpeed, float dt)
        {
            Vector3 h = MovementUtility.Flat(velocity);
            float brake = profile.Braking;
            if (WishDirection == Vector3.zero)
            {
                float speed = h.magnitude;
                float rate = brake * Mathf.Max(1f, speed / profile.sprintSpeed);
                h = Vector3.MoveTowards(h, Vector3.zero, rate * dt);
            }
            else
            {
                Vector3 wish = WishDirection;
                float along = Vector3.Dot(h, wish);
                Vector3 side = h - wish * along;
                side = Vector3.MoveTowards(side, Vector3.zero, brake * dt);
                float accel = profile.GroundAcceleration;
                if (along < 0f) along = Mathf.MoveTowards(along, 0f, brake * dt);
                else if (along <= wishSpeed) along = Mathf.MoveTowards(along, wishSpeed, accel * dt);
                else along = Mathf.MoveTowards(along, wishSpeed, profile.groundMomentumDecay * dt);
                h = wish * along + side;
            }
            velocity.x = h.x;
            velocity.z = h.z;
        }

        internal void AirAccelerate(float wishSpeed, float dt)
        {
            Vector3 h = MovementUtility.Flat(velocity);
            float before = h.magnitude;
            if (WishDirection == Vector3.zero)
            {
                h = Vector3.MoveTowards(h, Vector3.zero, profile.airDrag * dt);
            }
            else
            {
                float along = Vector3.Dot(h, WishDirection);
                float add = wishSpeed - along;
                if (add > 0f) h += WishDirection * Mathf.Min(profile.AirAcceleration * dt, add);
                float limit = Mathf.Max(before, wishSpeed);
                if (h.magnitude > limit) h = h.normalized * limit;
            }
            velocity.x = h.x;
            velocity.z = h.z;
        }

        internal void ApplySpeedCaps(float dt)
        {
            Vector3 h = MovementUtility.Flat(velocity);
            float speed = h.magnitude;
            if (speed <= profile.softSpeedCap) return;
            float capped = Mathf.Min(Mathf.MoveTowards(speed, profile.softSpeedCap, profile.overCapDecay * dt), profile.hardSpeedCap);
            h *= capped / speed;
            velocity.x = h.x;
            velocity.z = h.z;
        }

        internal void ApplyGravity(float dt)
        {
            float g = velocity.y > 0f ? profile.RiseGravity : profile.FallGravity;
            velocity.y = Mathf.Max(velocity.y - g * dt, -profile.terminalFallSpeed);
        }

        internal void StickToGround() => velocity.y = -GroundStickSpeed;

        internal void Jump(float upSpeed, JumpKind kind)
        {
            velocity.y = upSpeed;
            jumpBufferTimer = 0f;
            CoyoteTimer = 0f;
            groundIgnoreTimer = JumpGroundIgnoreTime;
            IsGrounded = false;
            lastMoveHitBelow = false;
            Jumped?.Invoke(kind);
        }

        internal void ClearJumpBuffer() => jumpBufferTimer = 0f;

        internal void MoveFeetTo(Vector3 feet) => Controller.Move(feet - Feet);

        internal bool FindWall(Vector3 direction, float reach, out RaycastHit hit)
        {
            Vector3 chest = Feet + Vector3.up * (Controller.height * 0.6f);
            if (!MovementUtility.Raycast(Controller, chest, direction, Controller.radius + reach, collisionLayers, out hit))
                return false;
            return Mathf.Abs(hit.normal.y) <= 0.26f;
        }

        internal void ReleaseLedge() => LedgeReleaseTime = SimTime;

        internal MovementState GetState(MovementStateId id) => states[(int)id];

        internal bool TryEnter(MovementStateId id)
        {
            if (!states[(int)id].CanEnter()) return false;
            SetState(id);
            return true;
        }

        internal void SetState(MovementStateId id)
        {
            MovementState next = states[(int)id];
            if (next == current) return;
            MovementStateId from = current.Id;
            current.Exit(id);
            PreviousState = from;
            current = next;
            TimeInState = 0f;
            next.Enter(from);
            StateChanged?.Invoke(from, id);
        }

        internal void RaiseLanded(float impactSpeed) => Landed?.Invoke(impactSpeed);

        void UpdateStance(float dt)
        {
            bool want = CrouchHeld || State == MovementStateId.Slide || State == MovementStateId.Roll;
            if (State == MovementStateId.WallRun || State == MovementStateId.WallClimb || IsTraversing) want = false;
            float crouchHeight = Mathf.Clamp(profile.crouchHeight, Controller.radius * 2f + 0.01f, standingHeight);
            bool low = Controller.height < standingHeight - 0.001f;
            if (!want && low && !CanStandUp()) want = true;
            IsCrouched = want;

            float target = want ? crouchHeight : standingHeight;
            if (Mathf.Approximately(Controller.height, target)) return;
            float rate = (standingHeight - crouchHeight) / profile.crouchTransitionTime;
            SetHeight(Mathf.MoveTowards(Controller.height, target, rate * dt));
        }

        void SetHeight(float height)
        {
            Controller.height = height;
            Vector3 center = Controller.center;
            center.y = feetOffset + height * 0.5f;
            Controller.center = center;
        }

        bool CanStandUp() =>
            MovementUtility.IsCapsuleClear(Controller, MovementUtility.Feet(Controller), standingHeight, 0.1f, collisionLayers);

        void InterpolateView()
        {
            if (viewRoot == null) return;
            float alpha = Mathf.Clamp01(accumulator / TickDelta);
            Vector3 sinceTick = transform.position - lastTickPosition;
            Vector3 view = Vector3.Lerp(prevTickPosition, lastTickPosition, alpha) + sinceTick;
            viewRoot.localPosition = transform.InverseTransformVector(view - transform.position);
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = Controller.enabled;
            Controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            Controller.enabled = wasEnabled;
            Physics.SyncTransforms();

            velocity = Vector3.zero;
            IsGrounded = lastMoveHitBelow = false;
            jumpBufferTimer = CoyoteTimer = WallCoyoteTimer = 0f;
            accumulator = 0f;
            prevTickPosition = lastTickPosition = position;
            if (viewRoot != null) viewRoot.localPosition = Vector3.zero;
            SetState(MovementStateId.Air);
            Teleported?.Invoke();
        }
    }
}
