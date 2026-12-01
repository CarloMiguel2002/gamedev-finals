using UnityEngine;

namespace Showrunner.Player
{
    [RequireComponent(typeof(PlayerMovement))]
    [DefaultExecutionOrder(MovementOrder.Camera)]
    public class PlayerCamera : MonoBehaviour
    {
        const float ImpulseToPeak = 1.74f;

        [SerializeField] float footstepDip = 0.08f;
        [SerializeField] float footstepSway = 0.04f;
        [Range(0f, 1f)] [SerializeField] float walkBobStrength = 0.75f;
        [Range(0f, 0.6f)] [SerializeField] float stepVariation = 0.25f;
        [SerializeField] float walkStepRate = 1.8f;
        [SerializeField] float sprintStepRate = 2.8f;
        [SerializeField] float headDrift = 0.012f;
        [SerializeField] float bobFadeTime = 0.15f;

        [SerializeField] float walkStrafeLean = 0.75f;
        [SerializeField] float sprintStrafeLean = 3f;
        [SerializeField] float sprintTurnLean = 1f;
        [SerializeField] float maxTurnLean = 3f;
        [SerializeField] float slideLean = 6f;
        [SerializeField] float slideSteerLean = 3f;
        [SerializeField] float slideLeanFullSpeed = 8f;
        [SerializeField] float wallRunLean = 12f;
        [SerializeField] float leanSmoothTime = 0.12f;

        [SerializeField] float landingDip = 0.011f;
        [SerializeField] float maxLandingDip = 0.15f;
        [SerializeField] float minLandingSpeed = 3f;
        [SerializeField] float stumbleDip = 0.3f;
        [SerializeField] float stumblePitch = 10f;
        [SerializeField] float jumpPitch = 1.5f;
        [SerializeField] float vaultDip = 0.06f;
        [SerializeField] float vaultPitch = 9f;
        [SerializeField] float ledgeCatchDip = 0.12f;
        [SerializeField] float ledgeCatchPitch = 4f;
        [SerializeField] float mantleGrabDip = 0.1f;
        [SerializeField] float springFrequency = 3.4f;
        [Range(0.1f, 1f)] [SerializeField] float springDamping = 0.45f;

        [SerializeField] float mantleLift = 0.06f;
        [SerializeField] float climbBob = 0.05f;
        [SerializeField] float climbReachRate = 4f;
        [SerializeField] float climbLookUp = 6f;
        [SerializeField] float hangLookUp = 22f;
        [SerializeField] float shimmySway = 0.03f;
        [SerializeField] float shimmyRate = 3f;
        [SerializeField] bool rollFlip = true;
        [SerializeField] float traversalSmoothTime = 0.1f;

        public float StepPhase => stepPhase;
        public float ClimbPhase => climbPhase;
        public float ShimmyPhase => shimmyPhase;
        public float BobWeight => bobWeight;

        struct Spring
        {
            public float Value, Velocity;

            public void Step(float frequency, float damping, float dt)
            {
                float omega = 2f * Mathf.PI * frequency;
                Velocity += (-omega * omega * Value - 2f * damping * omega * Velocity) * dt;
                Value += Velocity * dt;
                if (Mathf.Abs(Value) < 1e-4f && Mathf.Abs(Velocity) < 1e-3f) Value = Velocity = 0f;
            }
        }

        PlayerMovement movement;
        PlayerLook look;
        PlayerInputState input;
        Transform cameraRoot;

        float stepPhase, climbPhase, shimmyPhase, driftTime;
        float stepDipScale = 1f, stepSwayScale = 1f;
        float bobWeight, bobWeightVelocity;
        float lean, leanVelocity, turnRate, lastYaw;
        float climbWeight, climbWeightVelocity;
        float shimmyWeight, shimmyWeightVelocity;
        float traversalPitch, traversalPitchVelocity;
        float rollTimer = -1f;
        Spring dip, pitchKick;

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            look = GetComponent<PlayerLook>();
            input = GetComponent<PlayerInputState>();
            cameraRoot = movement.CameraRoot;
            lastYaw = transform.eulerAngles.y;
        }

        void OnEnable()
        {
            movement.Jumped += OnJumped;
            movement.Landed += OnLanded;
            movement.StateChanged += OnStateChanged;
        }

        void OnDisable()
        {
            movement.Jumped -= OnJumped;
            movement.Landed -= OnLanded;
            movement.StateChanged -= OnStateChanged;
            dip = pitchKick = default;
            bobWeight = bobWeightVelocity = lean = leanVelocity = 0f;
            climbWeight = shimmyWeight = traversalPitch = 0f;
            rollTimer = -1f;
            if (cameraRoot == null) return;
            cameraRoot.localPosition = Vector3.up * movement.StandingEyeHeight;
            cameraRoot.localRotation = Quaternion.identity;
        }

        void OnJumped(JumpKind kind) => KickPitch(-jumpPitch);

        void OnLanded(float impact)
        {
            if (impact >= minLandingSpeed) Dip(Mathf.Min(impact * landingDip, maxLandingDip));
        }

        void OnStateChanged(MovementStateId from, MovementStateId to)
        {
            switch (to)
            {
                case MovementStateId.Stumble:
                    Dip(stumbleDip);
                    KickPitch(stumblePitch);
                    break;
                case MovementStateId.Roll:
                    rollTimer = 0f;
                    break;
                case MovementStateId.Vault:
                    Dip(vaultDip);
                    KickPitch(vaultPitch);
                    break;
                case MovementStateId.LedgeHang:
                    Dip(ledgeCatchDip);
                    KickPitch(ledgeCatchPitch);
                    break;
                case MovementStateId.Mantle when from != MovementStateId.LedgeHang:
                    Dip(mantleGrabDip);
                    break;
            }
        }

        void Dip(float amount) => dip.Value -= amount;

        void KickPitch(float degrees) =>
            pitchKick.Velocity += degrees * 2f * Mathf.PI * springFrequency * ImpulseToPeak;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (cameraRoot == null || dt <= 0f) return;

            MovementStateId state = movement.State;
            MovementProfile profile = movement.Profile;
            float speed = movement.HorizontalSpeed;
            Vector2 move = input != null ? input.move : Vector2.zero;

            bool stepping = movement.IsGrounded && (state == MovementStateId.Ground || state == MovementStateId.Stumble) && speed > 0.5f;
            float speedFactor = Mathf.Clamp(speed / profile.sprintSpeed, 0f, 1.2f);
            float strength = Mathf.Max(speedFactor, walkBobStrength * Mathf.Clamp01(speed / profile.walkSpeed));
            bobWeight = Mathf.SmoothDamp(bobWeight, stepping ? strength : 0f, ref bobWeightVelocity, bobFadeTime);
            if (stepping) AdvanceSteps(Mathf.Lerp(walkStepRate, sprintStepRate, Mathf.Clamp01(speedFactor)), dt);

            driftTime += dt * 0.5f;
            float driftX = (Mathf.PerlinNoise(driftTime, 0.3f) - 0.5f) * 2f * headDrift * bobWeight;
            float driftY = (Mathf.PerlinNoise(0.7f, driftTime + 11f) - 0.5f) * 2f * headDrift * bobWeight;
            float footfall = Squared(Mathf.Sin(Mathf.Repeat(stepPhase, Mathf.PI)));
            float stepY = -footfall * footstepDip * stepDipScale * bobWeight + driftY;
            float stepX = Mathf.Sin(stepPhase) * footstepSway * stepSwayScale * bobWeight + driftX;

            float yaw = transform.eulerAngles.y;
            turnRate = Mathf.Lerp(turnRate, Mathf.DeltaAngle(lastYaw, yaw) / dt, 1f - Mathf.Exp(-10f * dt));
            lastYaw = yaw;
            lean = Mathf.SmoothDamp(lean, TargetLean(state, move.x, speed), ref leanVelocity, leanSmoothTime);

            bool climbing = state == MovementStateId.WallClimb;
            if (climbing) climbPhase += Mathf.PI * climbReachRate * dt;
            climbWeight = Mathf.SmoothDamp(climbWeight, climbing ? 1f : 0f, ref climbWeightVelocity, traversalSmoothTime);
            float climbY = -Squared(Mathf.Sin(climbPhase)) * climbBob * climbWeight;

            bool shimmying = state == MovementStateId.LedgeHang && Mathf.Abs(move.x) > 0.1f;
            if (shimmying) shimmyPhase += Mathf.PI * shimmyRate * dt;
            shimmyWeight = Mathf.SmoothDamp(shimmyWeight, shimmying ? 1f : 0f, ref shimmyWeightVelocity, traversalSmoothTime);
            float shimmyX = Mathf.Sin(shimmyPhase) * shimmySway * shimmyWeight;

            float mantleY = state == MovementStateId.Mantle ? mantleLift * Mathf.Sin(Mathf.PI * movement.TraversalProgress) : 0f;
            traversalPitch = Mathf.SmoothDamp(traversalPitch, TraversalLook(state), ref traversalPitchVelocity, traversalSmoothTime);

            dip.Step(springFrequency, springDamping, dt);
            pitchKick.Step(springFrequency, springDamping, dt);

            cameraRoot.localPosition = new Vector3(
                stepX + shimmyX,
                movement.EyeHeight + stepY + climbY + mantleY + dip.Value,
                0f);
            float pitch = (look != null ? look.Pitch : 0f) + pitchKick.Value + traversalPitch + RollAngle(profile, dt);
            cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, lean);
        }

        void AdvanceSteps(float stepsPerSecond, float dt)
        {
            float before = stepPhase;
            stepPhase += Mathf.PI * stepsPerSecond * dt;
            if (Mathf.Floor(stepPhase / Mathf.PI) != Mathf.Floor(before / Mathf.PI))
            {
                stepDipScale = 1f + Random.Range(-stepVariation, stepVariation);
                stepSwayScale = 1f + Random.Range(-stepVariation, stepVariation);
            }
            stepPhase = Mathf.Repeat(stepPhase, 2f * Mathf.PI);
        }

        float RollAngle(MovementProfile profile, float dt)
        {
            if (rollTimer < 0f || !rollFlip) return 0f;
            rollTimer += dt;
            float t = rollTimer / profile.rollDuration;
            if (t >= 1f)
            {
                rollTimer = -1f;
                return 0f;
            }
            return 360f * MovementUtility.SmootherStep(t);
        }

        float TraversalLook(MovementStateId state)
        {
            switch (state)
            {
                case MovementStateId.WallClimb:
                    return -climbLookUp;
                case MovementStateId.LedgeHang:
                    return -hangLookUp;
                case MovementStateId.Mantle when movement.PreviousState == MovementStateId.LedgeHang:
                    return -hangLookUp * (1f - MovementUtility.SmootherStep(movement.TraversalProgress / 0.6f));
                default:
                    return 0f;
            }
        }

        float TargetLean(MovementStateId state, float strafe, float speed)
        {
            strafe = Mathf.Clamp(strafe, -1f, 1f);
            switch (state)
            {
                case MovementStateId.WallRun:
                    return movement.WallSide * wallRunLean;
                case MovementStateId.Slide:
                    float slideWeight = slideLeanFullSpeed > 0f ? Mathf.Clamp01(speed / slideLeanFullSpeed) : 1f;
                    return (-slideLean - strafe * slideSteerLean) * slideWeight;
                case MovementStateId.Ground:
                    if (!movement.IsSprinting) return -strafe * walkStrafeLean;
                    float turnLean = Mathf.Clamp(turnRate * sprintTurnLean / 100f, -maxTurnLean, maxTurnLean);
                    return -strafe * sprintStrafeLean - turnLean;
                case MovementStateId.Air:
                    return -strafe * walkStrafeLean;
                default:
                    return 0f;
            }
        }

        static float Squared(float x) => x * x;
    }
}
