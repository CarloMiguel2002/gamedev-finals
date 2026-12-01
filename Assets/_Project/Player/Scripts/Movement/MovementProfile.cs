using UnityEngine;

namespace Showrunner.Player
{
    [CreateAssetMenu(menuName = "Showrunner/Movement Profile", fileName = "MP_New")]
    public class MovementProfile : ScriptableObject
    {
        [Min(0.1f)] public float walkSpeed = 6f;
        [Min(0.1f)] public float sprintSpeed = 9f;
        [Min(0.1f)] public float crouchSpeed = 3f;
        [Min(0.01f)] public float accelerationTime = 0.12f;
        [Min(0.01f)] public float stopTime = 0.15f;

        [Min(0.1f)] public float jumpHeight = 1.2f;
        [Min(0.05f)] public float jumpRiseTime = 0.38f;
        [Min(0.05f)] public float jumpFallTime = 0.28f;
        [Min(1f)] public float terminalFallSpeed = 40f;
        [Min(0f)] public float coyoteTime = 0.12f;
        [Min(0f)] public float jumpBufferTime = 0.12f;

        [Range(0f, 1f)] public float airControl = 0.35f;
        [Min(0f)] public float airDrag = 1f;

        [Min(0f)] public float groundMomentumDecay = 25f;
        [Min(0.1f)] public float softSpeedCap = 14f;
        [Min(0f)] public float overCapDecay = 6f;
        [Min(0.1f)] public float hardSpeedCap = 20f;

        [Min(0.2f)] public float crouchHeight = 1.1f;
        [Min(0.01f)] public float crouchTransitionTime = 0.12f;

        [Min(0f)] public float slideMinSpeed = 7f;
        [Min(0f)] public float slideBoost = 2.5f;
        [Min(0f)] public float slideBoostCooldown = 1f;
        [Min(0.5f)] public float slideDistance = 7f;
        [Min(0f)] public float slideEndSpeed = 3f;
        [Min(0f)] public float slideTurnRate = 60f;
        [Range(0f, 1f)] public float slideSlopeGravity = 0.6f;
        [Min(0f)] public float slideAirGrace = 0.2f;

        [Min(0f)] public float wallRunMinSpeed = 7f;
        [Min(0.1f)] public float wallRunDuration = 1.5f;
        [Min(0f)] public float wallRunRise = 0.5f;
        [Min(0.05f)] public float wallRunRiseTime = 0.3f;
        [Min(0f)] public float wallRunMaxSinkSpeed = 3f;
        [Min(0f)] public float wallRunMinHeight = 1f;
        [Min(0f)] public float wallRunMinAirTime = 0.12f;
        [Range(0f, 90f)] public float wallRunMaxEntryAngle = 40f;
        [Min(0f)] public float wallRunReach = 0.4f;
        [Min(0f)] public float wallJumpHeight = 1.1f;
        [Min(0f)] public float wallJumpPush = 6f;
        [Min(0f)] public float wallJumpBoost = 1.5f;
        [Min(0f)] public float sameWallCooldown = 0.6f;

        [Min(0f)] public float wallClimbHeight = 1.5f;
        [Min(0.05f)] public float wallClimbTime = 0.45f;
        [Range(0f, 90f)] public float wallClimbMaxAngle = 30f;
        [Min(0f)] public float wallClimbReach = 0.4f;
        [Min(0f)] public float wallClimbMaxFallSpeed = 4f;

        [Min(0f)] public float vaultMinHeight = 0.4f;
        [Min(0.1f)] public float vaultMaxHeight = 1.2f;
        [Min(0.05f)] public float vaultMaxDepth = 1.2f;
        [Min(0f)] public float vaultReach = 0.6f;
        [Min(0f)] public float vaultClearance = 0.15f;
        [Min(0.1f)] public float vaultMinSpeed = 5f;
        [Min(0.01f)] public float vaultRiseTime = 0.12f;

        [Min(0f)] public float mantleMinHeight = 0.5f;
        [Min(0.1f)] public float mantleMaxHeight = 1.5f;
        [Min(0f)] public float mantleReach = 0.5f;
        [Min(0.1f)] public float mantleClimbSpeed = 6f;
        [Min(0.1f)] public float mantleForwardSpeed = 5f;
        [Min(0f)] public float mantleExitSpeed = 4f;

        [Min(0.1f)] public float ledgeHangMaxHeight = 2.5f;
        [Min(0.5f)] public float ledgeHangDepth = 1.6f;
        [Min(0f)] public float ledgeCatchMaxRise = 1f;
        [Min(0f)] public float ledgeAutoClimbDelay = 0.15f;
        [Min(0.01f)] public float ledgeSnapTime = 0.1f;
        [Min(0f)] public float shimmySpeed = 2f;
        [Min(0f)] public float ledgeRegrabCooldown = 0.4f;

        [Min(0.5f)] public float hardLandingHeight = 4f;
        [Min(0f)] public float rollWindow = 0.3f;
        [Min(0.05f)] public float rollDuration = 0.5f;
        [Min(0f)] public float rollMinSpeed = 6f;
        [Min(0f)] public float stumbleDuration = 0.4f;
        [Range(0f, 1f)] public float stumbleSpeedKeep = 0.25f;

        public float GroundAcceleration => sprintSpeed / accelerationTime;
        public float Braking => sprintSpeed / stopTime;
        public float AirAcceleration => GroundAcceleration * airControl;

        public float JumpVelocity => 2f * jumpHeight / jumpRiseTime;
        public float RiseGravity => 2f * jumpHeight / (jumpRiseTime * jumpRiseTime);
        public float FallGravity => 2f * jumpHeight / (jumpFallTime * jumpFallTime);

        public float SlideEntrySpeed => sprintSpeed + slideBoost;
        public float SlideDeceleration => SlideEntrySpeed * SlideEntrySpeed / (2f * slideDistance);

        public float WallRunRiseVelocity => 2f * wallRunRise / wallRunRiseTime;
        public float WallRunGravity => 2f * wallRunRise / (wallRunRiseTime * wallRunRiseTime);
        public float WallJumpVelocity => Mathf.Sqrt(2f * RiseGravity * wallJumpHeight);

        public float WallClimbVelocity => 2f * wallClimbHeight / wallClimbTime;
        public float WallClimbGravity => 2f * wallClimbHeight / (wallClimbTime * wallClimbTime);

        public float HardLandingSpeed => Mathf.Sqrt(2f * FallGravity * hardLandingHeight);

        public float JumpAirTime => jumpRiseTime + jumpFallTime;
        public float SprintJumpDistance => sprintSpeed * JumpAirTime;
        public float SlideJumpDistance => Mathf.Min(SlideEntrySpeed, softSpeedCap) * JumpAirTime;
        public float HighestLedgeFromJump => jumpHeight + ledgeHangMaxHeight;
        public float HighestLedgeWithWallClimb => jumpHeight + wallClimbHeight + ledgeHangMaxHeight;
        public float WallRunDistance => Mathf.Max(wallRunMinSpeed, sprintSpeed) * wallRunDuration;

        void OnValidate()
        {
            sprintSpeed = Mathf.Max(sprintSpeed, walkSpeed);
            softSpeedCap = Mathf.Max(softSpeedCap, sprintSpeed);
            hardSpeedCap = Mathf.Max(hardSpeedCap, softSpeedCap);
            slideEndSpeed = Mathf.Min(slideEndSpeed, slideMinSpeed);
            mantleMinHeight = Mathf.Min(mantleMinHeight, mantleMaxHeight);
            vaultMinHeight = Mathf.Min(vaultMinHeight, vaultMaxHeight);
            ledgeHangMaxHeight = Mathf.Max(ledgeHangMaxHeight, mantleMaxHeight);
        }
    }
}
