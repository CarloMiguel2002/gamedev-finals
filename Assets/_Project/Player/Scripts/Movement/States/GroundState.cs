namespace Showrunner.Player
{
    internal sealed class GroundState : MovementState
    {
        public GroundState(PlayerMovement movement) : base(movement) { }

        public override MovementStateId Id => MovementStateId.Ground;

        public override void Enter(MovementStateId from) => m.AirTime = 0f;

        public override void Tick(float dt)
        {
            if (!m.IsGrounded)
            {
                m.CoyoteTimer = P.coyoteTime;
                m.SetState(MovementStateId.Air);
                return;
            }

            if ((m.JumpBuffered || m.SprintHeld) && m.TryEnter(MovementStateId.Vault)) return;

            if (m.JumpBuffered)
            {
                m.Jump(P.JumpVelocity, JumpKind.Ground);
                m.SetState(MovementStateId.Air);
                return;
            }

            if (m.CrouchPressed && m.HorizontalSpeed >= P.slideMinSpeed)
            {
                m.SetState(MovementStateId.Slide);
                return;
            }

            m.GroundAccelerate(m.WishSpeed, dt);
            m.ApplySpeedCaps(dt);
            m.StickToGround();
        }
    }
}
