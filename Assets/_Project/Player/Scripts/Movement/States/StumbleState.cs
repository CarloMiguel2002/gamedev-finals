namespace Showrunner.Player
{
    internal sealed class StumbleState : MovementState
    {
        const float MoveScale = 0.3f;

        public StumbleState(PlayerMovement movement) : base(movement) { }

        public override MovementStateId Id => MovementStateId.Stumble;

        public override void Enter(MovementStateId from)
        {
            m.velocity.x *= P.stumbleSpeedKeep;
            m.velocity.z *= P.stumbleSpeedKeep;
            m.StickToGround();
            m.ClearJumpBuffer();
            m.AirTime = 0f;
        }

        public override void Tick(float dt)
        {
            if (!m.IsGrounded)
            {
                m.SetState(MovementStateId.Air);
                return;
            }

            m.GroundAccelerate(m.WishSpeed * MoveScale, dt);
            m.StickToGround();
            if (m.TimeInState >= P.stumbleDuration) m.SetState(MovementStateId.Ground);
        }
    }
}
