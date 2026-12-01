using UnityEngine;

namespace Showrunner.Player
{
    internal sealed class RollState : MovementState
    {
        const float JumpCancelShare = 0.5f;

        Vector3 direction;
        float speed;

        public RollState(PlayerMovement movement) : base(movement) { }

        public override MovementStateId Id => MovementStateId.Roll;

        public override void Enter(MovementStateId from)
        {
            Vector3 h = m.HorizontalVelocity;
            direction = h.magnitude > 1f ? h.normalized : m.Forward;
            speed = Mathf.Max(h.magnitude, P.rollMinSpeed);
            m.velocity = direction * speed;
            m.StickToGround();
            m.ClearJumpBuffer();
            m.AirTime = 0f;
        }

        public override void Exit(MovementStateId to)
        {
            if (to == MovementStateId.Air) m.CoyoteTimer = P.coyoteTime;
        }

        public override void Tick(float dt)
        {
            if (!m.IsGrounded)
            {
                m.SetState(MovementStateId.Air);
                return;
            }

            if (m.JumpBuffered && m.TimeInState >= P.rollDuration * JumpCancelShare)
            {
                m.Jump(P.JumpVelocity, JumpKind.Ground);
                m.SetState(MovementStateId.Air);
                return;
            }

            m.velocity = direction * speed;
            m.ApplySpeedCaps(dt);
            m.StickToGround();

            if (m.TimeInState < P.rollDuration) return;
            bool slide = m.CrouchHeld && m.HorizontalSpeed >= P.slideMinSpeed;
            m.SetState(slide ? MovementStateId.Slide : MovementStateId.Ground);
        }
    }
}
