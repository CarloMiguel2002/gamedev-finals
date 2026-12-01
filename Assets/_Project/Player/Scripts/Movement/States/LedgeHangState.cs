using UnityEngine;

namespace Showrunner.Player
{
    internal sealed class LedgeHangState : MovementState
    {
        const float MaxSnapDrop = 0.5f;
        const float LedgeTrackTolerance = 0.3f;
        const float DropPush = 0.5f;

        Ledge ledge, pending;
        Vector3 snapFrom;
        float snapTime;

        public LedgeHangState(PlayerMovement movement) : base(movement) { }

        public override MovementStateId Id => MovementStateId.LedgeHang;
        public override bool UsesPhysicsMove => false;

        float MinCatchHeight => Mathf.Max(P.mantleMinHeight, P.ledgeHangDepth - MaxSnapDrop);

        public override bool CanEnter()
        {
            if (m.SimTime - m.LedgeReleaseTime < P.ledgeRegrabCooldown) return false;
            if (m.CrouchHeld || m.MoveInput.y < 0.1f || m.velocity.y > P.ledgeCatchMaxRise) return false;
            if (!LedgeProbe.TryFind(m, m.Feet, m.Forward, MinCatchHeight, P.ledgeHangMaxHeight, P.mantleReach, out Ledge found))
                return false;
            if (!IsHangClear(found)) return false;
            pending = found;
            return true;
        }

        public override void Enter(MovementStateId from)
        {
            SetLedge(pending);
            snapFrom = m.Feet;
            snapTime = 0f;
            m.velocity = Vector3.zero;
            m.AirTime = 0f;
            m.TraversalProgress = 0f;
        }

        public override void Exit(MovementStateId to) => m.TraversalProgress = 0f;

        public override void Tick(float dt)
        {
            snapTime += dt;
            bool settled = snapTime >= P.ledgeSnapTime;
            Vector3 hang = HangFeet(ledge);
            m.MoveFeetTo(settled ? hang : Vector3.Lerp(snapFrom, hang, MovementUtility.SmootherStep(snapTime / P.ledgeSnapTime)));

            if (m.CrouchPressed)
            {
                Release(ledge.Normal * DropPush);
                return;
            }

            if (m.JumpBuffered)
            {
                if (m.MoveInput.y < -0.5f)
                {
                    Release(ledge.Normal * P.wallJumpPush);
                    m.Jump(P.WallJumpVelocity, JumpKind.Ledge);
                    return;
                }
                if (TryClimb()) return;
                m.ClearJumpBuffer();
            }

            if (!settled) return;
            if (m.MoveInput.y > 0.5f && m.TimeInState >= P.ledgeAutoClimbDelay && TryClimb()) return;

            Vector3 right = Vector3.Cross(Vector3.up, -ledge.Normal);
            Vector3 step = Mathf.Abs(m.MoveInput.x) > 0.1f ? right * (m.MoveInput.x * P.shimmySpeed * dt) : Vector3.zero;
            if (Track(m.Feet + step, out Ledge next))
            {
                SetLedge(next);
                m.MoveFeetTo(HangFeet(next));
            }
            else if (step == Vector3.zero || !Track(m.Feet, out _))
            {
                Release(Vector3.zero);
            }
        }

        bool Track(Vector3 feet, out Ledge next)
        {
            float depth = P.ledgeHangDepth;
            if (!LedgeProbe.TryFind(m, feet, -ledge.Normal, depth - LedgeTrackTolerance, depth + LedgeTrackTolerance,
                                    P.mantleReach, out next))
                return false;
            return Vector3.Angle(next.Normal, ledge.Normal) < 45f && IsHangClear(next);
        }

        bool TryClimb()
        {
            var mantle = (MantleState)m.GetState(MovementStateId.Mantle);
            if (!mantle.Prepare(ledge, m.Feet)) return false;
            m.SetState(MovementStateId.Mantle);
            return true;
        }

        void Release(Vector3 velocity)
        {
            m.ReleaseLedge();
            m.velocity = velocity;
            m.SetState(MovementStateId.Air);
        }

        void SetLedge(Ledge value)
        {
            ledge = value;
            m.LedgePoint = value.Point;
            m.LedgeNormal = value.Normal;
        }

        Vector3 HangFeet(Ledge l) => LedgeProbe.HangFeet(m.Controller, l, P.ledgeHangDepth);

        bool IsHangClear(Ledge l) =>
            MovementUtility.IsCapsuleClear(m.Controller, HangFeet(l), m.Controller.height, 0.02f, m.CollisionLayers);
    }
}
