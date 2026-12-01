using UnityEngine;

namespace Showrunner.Player
{
    internal sealed class SlideState : MovementState
    {
        float airTime;
        float lastEndTime = float.NegativeInfinity;

        public SlideState(PlayerMovement movement) : base(movement) { }

        public override MovementStateId Id => MovementStateId.Slide;

        public override void Enter(MovementStateId from)
        {
            airTime = 0f;

            Vector3 h = m.HorizontalVelocity;
            float speed = h.magnitude;
            Vector3 dir = speed > 0.1f ? h / speed : m.Forward;
            bool boostReady = m.SimTime - lastEndTime >= P.slideBoostCooldown;
            if (boostReady && speed < P.SlideEntrySpeed) speed = Mathf.Min(speed + P.slideBoost, P.SlideEntrySpeed);
            m.velocity = dir * speed + Vector3.up * m.velocity.y;
        }

        public override void Exit(MovementStateId to) => lastEndTime = m.SimTime;

        public override void Reset() => lastEndTime = float.NegativeInfinity;

        public override void Tick(float dt)
        {
            if (m.JumpBuffered)
            {
                m.Jump(P.JumpVelocity, JumpKind.Slide);
                m.SetState(MovementStateId.Air);
                return;
            }

            airTime = m.IsGrounded ? 0f : airTime + dt;
            if (airTime > P.slideAirGrace)
            {
                m.SetState(MovementStateId.Air);
                return;
            }

            Vector3 h = m.HorizontalVelocity;
            float speed = h.magnitude;
            Vector3 dir = speed > 0.01f ? h / speed : MovementUtility.Flat(m.transform.forward).normalized;

            if (m.WishDirection != Vector3.zero)
                dir = Vector3.RotateTowards(dir, m.WishDirection, P.slideTurnRate * Mathf.Deg2Rad * dt, 0f);

            float downhillAlignment = 0f;
            if (m.IsGrounded)
            {
                Vector3 n = m.GroundNormal;
                Vector3 downhill = MovementUtility.Flat(Vector3.ProjectOnPlane(Vector3.down, n));
                float steepness = Mathf.Sqrt(Mathf.Max(0f, 1f - n.y * n.y));
                if (downhill.sqrMagnitude > 1e-6f && steepness > 0.05f)
                {
                    downhillAlignment = Vector3.Dot(dir, downhill.normalized);
                    speed += P.FallGravity * P.slideSlopeGravity * steepness * downhillAlignment * dt;
                }
                speed = Mathf.MoveTowards(speed, 0f, P.SlideDeceleration * dt);
            }
            speed = Mathf.Clamp(speed, 0f, P.hardSpeedCap);

            m.velocity.x = dir.x * speed;
            m.velocity.z = dir.z * speed;
            if (m.IsGrounded) m.StickToGround();
            else m.ApplyGravity(dt);

            bool downhillRun = downhillAlignment > 0.1f;
            if (!m.CrouchHeld || (speed < P.slideEndSpeed && !downhillRun))
                m.SetState(MovementStateId.Ground);
        }
    }
}
