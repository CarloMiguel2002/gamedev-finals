using UnityEngine;

namespace Showrunner.Player
{
    [CreateAssetMenu(menuName = "Showrunner/Movement Profile", fileName = "MP_New")]
    public class MovementProfile : ScriptableObject
    {
        [Header("Run")]
        [Min(0.1f)] public float runSpeed = 12f;
        [Min(0.1f)] public float crouchSpeed = 4f;
        [Min(0f)] public float groundAccelerate = 10f;
        [Min(0f)] public float friction = 4f;
        [Min(0f)] public float stopSpeed = 2.5f;

        [Header("Jump")]
        [Min(0.1f)] public float gravity = 32f;
        [Min(0.1f)] public float jumpHeight = 1.4f;
        [Min(0)] public int airJumps = 1;
        [Range(0f, 180f)] public float airJumpMaxTurn = 45f;
        [Min(0f)] public float coyoteTime = 0.12f;
        [Min(0f)] public float jumpBufferTime = 0.12f;
        [Min(1f)] public float terminalFallSpeed = 50f;

        [Header("Air")]
        [Min(0f)] public float airAccelerate = 10f;
        [Min(0f)] public float airStrafeSpeed = 0.8f;
        [Min(0f)] public float airControlSpeed = 4f;
        [Min(1f)] public float maxSpeed = 30f;

        [Header("Crouch")]
        [Min(0.2f)] public float crouchHeight = 1.1f;
        [Min(0.01f)] public float crouchTransitionTime = 0.12f;

        [Header("Slide")]
        [Min(0f)] public float slideBoost = 3f;
        [Min(0f)] public float slideBoostCooldown = 1f;
        [Min(0f)] public float slideFriction = 0.5f;
        [Min(0f)] public float slideAirGrace = 0.2f;

        [Header("Wall Run")]
        [Min(0f)] public float wallRunSpeed = 13f;
        [Min(0f)] public float wallRunAccelerate = 6f;
        [Min(0f)] public float wallRunEntryLift = 2f;
        [Range(0f, 90f)] public float wallRunMaxEntryAngle = 45f;
        [Min(0f)] public float wallRunReach = 0.4f;
        [Min(0f)] public float wallJumpHeight = 1.1f;
        [Min(0f)] public float wallJumpPush = 6f;
        [Min(0f)] public float wallJumpBoost = 1.5f;
        [Min(0f)] public float sameWallCooldown = 0.6f;

        [Header("Vault")]
        [Min(0f)] public float vaultMinHeight = 0.4f;
        [Min(0.1f)] public float vaultMaxHeight = 1.2f;
        [Min(0.05f)] public float vaultMaxDepth = 1.2f;
        [Min(0f)] public float vaultReach = 0.6f;
        [Min(0f)] public float vaultClearance = 0.15f;
        [Min(0.1f)] public float vaultMinSpeed = 5f;
        [Min(0.01f)] public float vaultRiseTime = 0.12f;

        [Header("Mantle")]
        [Min(0f)] public float mantleMinHeight = 0.5f;
        [Min(0.1f)] public float mantleMaxHeight = 2.5f;
        [Min(0f)] public float mantleReach = 0.5f;
        [Min(0.1f)] public float mantleClimbSpeed = 6f;
        [Min(0.1f)] public float mantleForwardSpeed = 5f;
        [Min(0f)] public float mantleExitSpeed = 4f;

        [Header("Roll")]
        [Min(0.5f)] public float rollDropHeight = 8f;
        [Min(0f)] public float rollWindow = 0.3f;
        [Min(0.05f)] public float rollDuration = 0.5f;
        [Min(0f)] public float rollMinSpeed = 6f;

        public float JumpVelocity => Mathf.Sqrt(2f * gravity * jumpHeight);
        public float WallJumpVelocity => Mathf.Sqrt(2f * gravity * wallJumpHeight);
        public float RollImpactSpeed => Mathf.Sqrt(2f * gravity * rollDropHeight);

        public float JumpAirTime => 2f * JumpVelocity / gravity;
        public float RunJumpDistance => runSpeed * JumpAirTime;
        public float SlideJumpDistance => (runSpeed + slideBoost) * JumpAirTime;
        public float HeightWithAirJumps => jumpHeight * (1 + airJumps);
        public float HighestLedge => HeightWithAirJumps + mantleMaxHeight;
        public float StopDistance => FrictionDistance(runSpeed, friction, 0f);
        public float SlideDistance => FrictionDistance(runSpeed + slideBoost, slideFriction, crouchSpeed);

        float FrictionDistance(float from, float drag, float until)
        {
            if (drag <= 0f) return float.PositiveInfinity;
            const float dt = 1f / PlayerMovement.TickRate;
            float distance = 0f;
            for (float speed = from; speed > Mathf.Max(until, 0.01f);)
            {
                speed = Mathf.Max(0f, speed - Mathf.Max(speed, stopSpeed) * drag * dt);
                distance += speed * dt;
            }
            return distance;
        }

        void OnValidate()
        {
            crouchSpeed = Mathf.Min(crouchSpeed, runSpeed);
            maxSpeed = Mathf.Max(maxSpeed, runSpeed);
            mantleMinHeight = Mathf.Min(mantleMinHeight, mantleMaxHeight);
            vaultMinHeight = Mathf.Min(vaultMinHeight, vaultMaxHeight);
        }
    }
}
