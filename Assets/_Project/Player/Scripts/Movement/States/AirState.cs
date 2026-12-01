namespace Showrunner.Player
{
    internal sealed class AirState : MovementState
    {
        public AirState(PlayerMovement movement) : base(movement) { }

        public override MovementStateId Id => MovementStateId.Air;

        public override void Enter(MovementStateId from)
        {
            bool keepsCoyote = from == MovementStateId.Ground || from == MovementStateId.Vault || from == MovementStateId.Roll;
            if (!keepsCoyote) m.CoyoteTimer = 0f;
        }

        public override void Tick(float dt)
        {
            if (m.IsGrounded && m.velocity.y <= 0f)
            {
                Land();
                return;
            }

            if (m.JumpBuffered)
            {
                if (m.CoyoteTimer > 0f) m.Jump(P.JumpVelocity, JumpKind.Coyote);
                else ((WallRunState)m.GetState(MovementStateId.WallRun)).TryCoyoteJump();
            }

            if (m.TryEnter(MovementStateId.Vault)) return;
            if (m.TryEnter(MovementStateId.Mantle)) return;
            if (m.TryEnter(MovementStateId.WallRun)) return;

            m.ApplyGravity(dt);
            m.AirAccelerate(m.WishSpeed, dt);
            m.ApplySpeedCaps(dt);
        }

        void Land()
        {
            float impact = -m.velocity.y;
            bool hard = impact >= P.HardLandingSpeed;

            if (hard && m.SimTime - m.LastCrouchPressTime <= P.rollWindow)
            {
                m.SetState(MovementStateId.Roll);
                m.RaiseLanded(impact, LandingKind.Roll);
                return;
            }

            if (hard)
            {
                m.velocity.x *= P.hardLandingSpeedKeep;
                m.velocity.z *= P.hardLandingSpeedKeep;
            }

            bool slide = !hard && m.CrouchHeld && m.HorizontalSpeed >= P.slideMinSpeed;
            m.SetState(slide ? MovementStateId.Slide : MovementStateId.Ground);
            m.RaiseLanded(impact, hard ? LandingKind.Hard : LandingKind.Normal);
        }
    }
}
