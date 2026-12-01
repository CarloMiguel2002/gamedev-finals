using UnityEngine;

namespace Showrunner.Player
{
    internal sealed class AirState : MovementState
    {
        public AirState(PlayerMovement movement) : base(movement) { }

        public override MovementStateId Id => MovementStateId.Air;

        public override void Tick(float dt)
        {
            if (m.IsGrounded)
            {
                Land();
                return;
            }

            if (m.JumpBuffered) TryJump();

            if (m.TryEnter(MovementStateId.Vault) || m.TryEnter(MovementStateId.Mantle) ||
                m.TryEnter(MovementStateId.WallRun))
                return;

            m.ApplyGravity(dt);
            m.AirAccelerate(dt);
            m.LimitSpeed();
        }

        void TryJump()
        {
            if (m.CanCoyoteJump)
            {
                m.Jump(P.JumpVelocity, JumpKind.Coyote);
                return;
            }
            if (((WallRunState)m.GetState(MovementStateId.WallRun)).TryCoyoteJump()) return;
            if (m.AirJumpsLeft > 0 && !LandsBeforeJumpBufferEnds()) AirJump();
        }

        bool LandsBeforeJumpBufferEnds()
        {
            if (m.velocity.y > 0f) return false;
            float t = P.jumpBufferTime;
            return m.GroundWithin(-m.velocity.y * t + 0.5f * P.gravity * t * t);
        }

        void AirJump()
        {
            m.AirJumpsLeft--;
            Vector3 h = m.HorizontalVelocity;
            if (m.WishDirection != Vector3.zero && h.sqrMagnitude > 0.01f)
            {
                h = Vector3.RotateTowards(h, m.WishDirection * h.magnitude, P.airJumpMaxTurn * Mathf.Deg2Rad, 0f);
                m.velocity.x = h.x;
                m.velocity.z = h.z;
            }
            m.Jump(P.JumpVelocity, JumpKind.Double);
        }

        void Land()
        {
            float impact = -m.velocity.y;
            bool bigDrop = impact >= P.RollImpactSpeed;

            if (bigDrop && m.SimTime - m.LastCrouchPressTime <= P.rollWindow)
            {
                m.SetState(MovementStateId.Roll);
                m.RaiseLanded(impact, LandingKind.Roll);
                return;
            }

            bool slide = m.CrouchHeld && m.HorizontalSpeed > P.crouchSpeed;
            m.SetState(slide ? MovementStateId.Slide : MovementStateId.Ground);
            m.RaiseLanded(impact, bigDrop ? LandingKind.Hard : LandingKind.Normal);
        }
    }
}
