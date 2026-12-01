using UnityEngine;

namespace Showrunner.Player
{
    internal sealed class WallRunState : MovementState
    {
        const float EntryBlendTime = 0.06f;
        const float StickSpeed = 1f;
        const float StayReachBonus = 0.25f;
        const float SameWallAngle = 20f;

        RaycastHit pendingHit;
        int pendingSide;

        Vector3 wallNormal, along;
        float speed;
        bool jumped;

        Vector3 lastWallNormal, lastAlong;
        float lastWallTime = float.NegativeInfinity;
        float coyoteUntil = float.NegativeInfinity;

        public WallRunState(PlayerMovement movement) : base(movement) { }

        public override MovementStateId Id => MovementStateId.WallRun;

        public override bool CanEnter()
        {
            if (m.IsCrouched || m.MoveInput.y < 0.5f) return false;
            Vector3 horizontal = m.HorizontalVelocity;
            if (horizontal.sqrMagnitude < 0.01f) return false;

            for (int side = 1; side >= -1; side -= 2)
            {
                if (!m.FindWall(m.transform.right * side, P.wallRunReach, out RaycastHit hit)) continue;
                Vector3 normal = MovementUtility.Flat(hit.normal).normalized;
                if (Vector3.Angle(AlongWall(normal, horizontal), horizontal) > P.wallRunMaxEntryAngle) continue;
                bool sameWall = Vector3.Angle(normal, lastWallNormal) < SameWallAngle;
                if (sameWall && m.SimTime - lastWallTime < P.sameWallCooldown) continue;

                pendingHit = hit;
                pendingSide = side;
                return true;
            }
            return false;
        }

        public override void Enter(MovementStateId from)
        {
            jumped = false;
            coyoteUntil = float.NegativeInfinity;
            wallNormal = MovementUtility.Flat(pendingHit.normal).normalized;
            along = AlongWall(wallNormal, m.HorizontalVelocity);
            speed = m.HorizontalSpeed;
            m.velocity.y = Mathf.Max(m.velocity.y, P.wallRunEntryLift);
            m.ClearJumpBuffer();
            Publish(pendingHit.point, pendingSide);
        }

        public override void Exit(MovementStateId to)
        {
            lastWallNormal = wallNormal;
            lastAlong = along;
            lastWallTime = m.SimTime;
            bool fellOff = !jumped && to == MovementStateId.Air;
            coyoteUntil = fellOff ? m.SimTime + P.coyoteTime : float.NegativeInfinity;
        }

        public override void Reset() => lastWallTime = coyoteUntil = float.NegativeInfinity;

        public override void Tick(float dt)
        {
            if (m.JumpBuffered)
            {
                jumped = true;
                WallJump(along, wallNormal);
                m.SetState(MovementStateId.Air);
                return;
            }

            if (m.MoveInput.y < 0.1f || m.IsGrounded ||
                !m.FindWall(-wallNormal, P.wallRunReach + StayReachBonus, out RaycastHit hit))
            {
                m.SetState(MovementStateId.Air);
                return;
            }

            if (m.TryEnter(MovementStateId.Mantle)) return;

            wallNormal = MovementUtility.Flat(hit.normal).normalized;
            along = AlongWall(wallNormal, along);
            Publish(hit.point, m.WallSide);

            speed = Mathf.Max(speed, Mathf.MoveTowards(speed, P.wallRunSpeed, P.wallRunAccelerate * dt));
            float vertical = Mathf.MoveTowards(m.velocity.y, 0f, P.gravity * dt);
            Vector3 h = Vector3.Lerp(m.HorizontalVelocity, along * speed, 1f - Mathf.Exp(-dt / EntryBlendTime));
            m.velocity = h + Vector3.up * vertical - wallNormal * StickSpeed;
        }

        internal bool TryCoyoteJump()
        {
            if (m.SimTime > coyoteUntil) return false;
            coyoteUntil = float.NegativeInfinity;
            WallJump(lastAlong, lastWallNormal);
            return true;
        }

        void Publish(Vector3 contact, int side)
        {
            m.Anchor = contact;
            m.AnchorNormal = wallNormal;
            m.WallSide = side;
        }

        void WallJump(Vector3 direction, Vector3 normal)
        {
            m.velocity = direction * (speed + P.wallJumpBoost) + normal * P.wallJumpPush;
            m.Jump(P.WallJumpVelocity, JumpKind.Wall);
        }

        static Vector3 AlongWall(Vector3 normal, Vector3 heading)
        {
            Vector3 result = Vector3.Cross(normal, Vector3.up).normalized;
            return Vector3.Dot(result, heading) < 0f ? -result : result;
        }
    }
}
