using UnityEngine;

namespace Showrunner.Player
{
    internal sealed class WallRunState : MovementState
    {
        const float EntryBlendTime = 0.06f;
        const float StickSpeed = 1f;
        const float StayReachBonus = 0.25f;
        const float SameWallAngle = 20f;

        Vector3 pendingNormal, pendingAlong;
        int pendingSide;

        float runTime, speed;
        bool jumped;

        Vector3 lastWallNormal;
        float lastWallTime = float.NegativeInfinity;
        float coyoteUntil = float.NegativeInfinity;

        public WallRunState(PlayerMovement movement) : base(movement) { }

        public override MovementStateId Id => MovementStateId.WallRun;

        public override bool CanEnter()
        {
            if (m.IsCrouched || m.TimeInState < P.wallRunMinAirTime || m.MoveInput.y < 0.5f) return false;
            Vector3 horizontal = m.HorizontalVelocity;
            if (horizontal.magnitude < P.wallRunMinSpeed) return false;
            if (!HighEnoughAboveGround()) return false;

            Vector3 look = m.Forward;
            for (int s = 1; s >= -1; s -= 2)
            {
                if (!m.FindWall(m.transform.right * s, P.wallRunReach, out RaycastHit hit)) continue;
                Vector3 along = Vector3.Cross(hit.normal, Vector3.up).normalized;
                if (Vector3.Dot(along, horizontal) < 0f) along = -along;
                if (Vector3.Angle(along, horizontal) > P.wallRunMaxEntryAngle) continue;
                if (Vector3.Angle(along, look) > P.wallRunMaxEntryAngle + 15f) continue;

                bool sameWall = Vector3.Angle(hit.normal, lastWallNormal) < SameWallAngle;
                if (sameWall && m.SimTime - lastWallTime < P.sameWallCooldown) continue;

                pendingNormal = MovementUtility.Flat(hit.normal).normalized;
                pendingAlong = along;
                pendingSide = s;
                return true;
            }
            return false;
        }

        public override void Enter(MovementStateId from)
        {
            runTime = 0f;
            jumped = false;
            coyoteUntil = float.NegativeInfinity;
            m.WallNormal = pendingNormal;
            m.WallRunDirection = pendingAlong;
            m.WallSide = pendingSide;
            speed = Mathf.Max(m.HorizontalSpeed, P.wallRunMinSpeed);
            m.velocity.y = Mathf.Max(m.velocity.y, P.WallRunRiseVelocity);
            m.ClearJumpBuffer();
        }

        public override void Exit(MovementStateId to)
        {
            lastWallNormal = m.WallNormal;
            lastWallTime = m.SimTime;
            m.WallSide = 0;
            bool fellOff = !jumped && to == MovementStateId.Air;
            coyoteUntil = fellOff ? m.SimTime + P.coyoteTime : float.NegativeInfinity;
        }

        public override void Reset()
        {
            lastWallTime = coyoteUntil = float.NegativeInfinity;
        }

        public override void Tick(float dt)
        {
            runTime += dt;

            if (m.JumpBuffered)
            {
                jumped = true;
                WallJump(m.WallRunDirection, m.WallNormal);
                m.SetState(MovementStateId.Air);
                return;
            }

            bool holdingForward = m.MoveInput.y > 0.3f;
            if (!holdingForward || runTime > P.wallRunDuration || m.IsGrounded ||
                !m.FindWall(-m.WallNormal, P.wallRunReach + StayReachBonus, out RaycastHit hit))
            {
                m.SetState(MovementStateId.Air);
                return;
            }

            if (m.TryEnter(MovementStateId.Mantle)) return;

            Vector3 normal = MovementUtility.Flat(hit.normal).normalized;
            Vector3 along = Vector3.Cross(normal, Vector3.up).normalized;
            if (Vector3.Dot(along, m.WallRunDirection) < 0f) along = -along;
            m.WallNormal = normal;
            m.WallRunDirection = along;

            float vertical = Mathf.Max(m.velocity.y - P.WallRunGravity * dt, -P.wallRunMaxSinkSpeed);
            Vector3 h = Vector3.Lerp(m.HorizontalVelocity, along * speed, 1f - Mathf.Exp(-dt / EntryBlendTime));
            m.velocity = h + Vector3.up * vertical - normal * StickSpeed;
        }

        internal bool TryCoyoteJump()
        {
            if (m.SimTime > coyoteUntil) return false;
            coyoteUntil = float.NegativeInfinity;
            WallJump(m.WallRunDirection, lastWallNormal);
            return true;
        }

        void WallJump(Vector3 along, Vector3 normal)
        {
            m.velocity = along * (speed + P.wallJumpBoost) + normal * P.wallJumpPush;
            m.Jump(P.WallJumpVelocity, JumpKind.Wall);
        }

        bool HighEnoughAboveGround()
        {
            Vector3 feet = m.Feet + Vector3.up * 0.05f;
            return !MovementUtility.Raycast(m.Controller, feet, Vector3.down, P.wallRunMinHeight, m.CollisionLayers, out _);
        }
    }
}
