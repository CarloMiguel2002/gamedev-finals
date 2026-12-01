using UnityEngine;

namespace Showrunner.Player
{
    internal sealed class MantleState : MovementState
    {
        const float MinDuration = 0.2f;
        const float ForwardStart = 0.5f;
        const float RiseEnd = 0.7f;

        Ledge pending;
        Vector3 targetFeet, climbStart;
        float duration, time;

        public MantleState(PlayerMovement movement) : base(movement) { }

        public override MovementStateId Id => MovementStateId.Mantle;
        public override bool UsesPhysicsMove => false;

        public override bool CanEnter()
        {
            if (m.MoveInput.y < 0.5f) return false;
            Vector3 feet = m.Feet;
            return LedgeProbe.TryFind(m, feet, m.Forward, P.mantleMinHeight, P.mantleMaxHeight, P.mantleReach, out Ledge ledge) &&
                   Prepare(ledge, feet);
        }

        internal bool Prepare(Ledge ledge, Vector3 fromFeet)
        {
            if (!ledge.CanStand) return false;
            Vector3 raised = new Vector3(fromFeet.x, ledge.StandFeet.y, fromFeet.z);
            if (!MovementUtility.IsCapsuleClear(m.Controller, raised, m.Controller.height, 0.05f, m.CollisionLayers)) return false;
            pending = ledge;
            return true;
        }

        public override void Enter(MovementStateId from)
        {
            targetFeet = pending.StandFeet;
            m.LedgePoint = pending.Point;
            m.LedgeNormal = pending.Normal;
            climbStart = m.Feet;
            time = 0f;
            m.TraversalProgress = 0f;
            m.velocity = Vector3.zero;
            m.ClearJumpBuffer();

            float rise = Mathf.Max(0f, targetFeet.y - climbStart.y);
            float across = MovementUtility.Flat(targetFeet - climbStart).magnitude;
            duration = Mathf.Max(MinDuration, rise / P.mantleClimbSpeed + across / P.mantleForwardSpeed);
        }

        public override void Exit(MovementStateId to)
        {
            m.TraversalProgress = 0f;
            m.AirTime = 0f;
        }

        public override void Tick(float dt)
        {
            time += dt;
            float t = Mathf.Clamp01(time / duration);
            m.TraversalProgress = t;

            float up = MovementUtility.SmootherStep(t / RiseEnd);
            float forward = MovementUtility.SmootherStep((t - ForwardStart) / (1f - ForwardStart));
            m.MoveFeetTo(new Vector3(
                Mathf.Lerp(climbStart.x, targetFeet.x, forward),
                Mathf.Lerp(climbStart.y, targetFeet.y, up),
                Mathf.Lerp(climbStart.z, targetFeet.z, forward)));

            if (t < 1f) return;
            m.Controller.Move(Vector3.down * 0.02f);
            m.velocity = -m.LedgeNormal * P.mantleExitSpeed;
            m.StickToGround();
            m.SetState(MovementStateId.Ground);
        }
    }
}
