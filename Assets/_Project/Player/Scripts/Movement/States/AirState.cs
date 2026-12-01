namespace Showrunner.Player
{
    internal sealed class AirState : MovementState
    {
        public AirState(PlayerMovement movement) : base(movement) { }

        public override MovementStateId Id => MovementStateId.Air;

        public override void Enter(MovementStateId from)
        {
            m.AirTime = 0f;
            bool keepsCoyote = from == MovementStateId.Ground || from == MovementStateId.Vault || from == MovementStateId.Roll;
            if (!keepsCoyote) m.CoyoteTimer = 0f;
        }

        public override void Tick(float dt)
        {
            m.AirTime += dt;

            if (m.IsGrounded && m.velocity.y <= 0f)
            {
                Land();
                return;
            }

            if (m.JumpBuffered)
            {
                if (m.CoyoteTimer > 0f) m.Jump(P.JumpVelocity, JumpKind.Coyote);
                else if (m.WallCoyoteTimer > 0f) ((WallRunState)m.GetState(MovementStateId.WallRun)).CoyoteJump();
            }

            if (m.TryEnter(MovementStateId.Vault)) return;
            if (m.TryEnter(MovementStateId.Mantle)) return;
            if (m.TryEnter(MovementStateId.LedgeHang)) return;
            if (m.TryEnter(MovementStateId.WallClimb)) return;
            if (m.TryEnter(MovementStateId.WallRun)) return;

            m.ApplyGravity(dt);
            m.AirAccelerate(m.WishSpeed, dt);
            m.ApplySpeedCaps(dt);
        }

        void Land()
        {
            float impact = -m.velocity.y;
            m.RaiseLanded(impact);

            if (impact >= P.HardLandingSpeed)
            {
                bool rolled = m.SimTime - m.LastCrouchPressTime <= P.rollWindow;
                m.SetState(rolled ? MovementStateId.Roll : MovementStateId.Stumble);
                return;
            }

            bool slide = m.CrouchHeld && m.HorizontalSpeed >= P.slideMinSpeed;
            m.SetState(slide ? MovementStateId.Slide : MovementStateId.Ground);
        }
    }
}
