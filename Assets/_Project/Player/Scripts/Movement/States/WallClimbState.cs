using UnityEngine;

namespace Showrunner.Player
{
    internal sealed class WallClimbState : MovementState
    {
        const float StickSpeed = 1f;
        const float StayReachBonus = 0.25f;

        Vector3 pendingNormal;

        public WallClimbState(PlayerMovement movement) : base(movement) { }

        public override MovementStateId Id => MovementStateId.WallClimb;

        public override bool CanEnter()
        {
            if (m.WallClimbUsed || m.IsCrouched || m.MoveInput.y < 0.5f) return false;
            if (m.velocity.y < -P.wallClimbMaxFallSpeed) return false;
            if (!m.FindWall(m.Forward, P.wallClimbReach, out RaycastHit hit)) return false;
            Vector3 normal = MovementUtility.Flat(hit.normal).normalized;
            if (Vector3.Angle(-normal, m.Forward) > P.wallClimbMaxAngle) return false;
            pendingNormal = normal;
            return true;
        }

        public override void Enter(MovementStateId from)
        {
            m.WallClimbUsed = true;
            m.AirTime = 0f;
            m.WallNormal = pendingNormal;
            m.velocity = Vector3.up * Mathf.Max(m.velocity.y, P.WallClimbVelocity);
            m.ClearJumpBuffer();
        }

        public override void Exit(MovementStateId to)
        {
            m.LastWallNormal = m.WallNormal;
            m.LastWallTime = m.SimTime;
        }

        public override void Tick(float dt)
        {
            if (m.JumpBuffered)
            {
                m.velocity = m.WallNormal * P.wallJumpPush;
                m.Jump(P.WallJumpVelocity, JumpKind.Wall);
                m.SetState(MovementStateId.Air);
                return;
            }

            if (m.TryEnter(MovementStateId.Mantle)) return;
            if (m.TryEnter(MovementStateId.LedgeHang)) return;

            if (m.velocity.y <= 0f || m.MoveInput.y < 0.3f ||
                !m.FindWall(-m.WallNormal, P.wallClimbReach + StayReachBonus, out RaycastHit hit))
            {
                m.SetState(MovementStateId.Air);
                return;
            }

            m.WallNormal = MovementUtility.Flat(hit.normal).normalized;
            float vertical = m.velocity.y - P.WallClimbGravity * dt;
            m.velocity = Vector3.up * vertical - m.WallNormal * StickSpeed;
        }
    }
}
