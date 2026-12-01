using UnityEngine;

namespace Showrunner.Player
{
    public struct BodyState
    {
        public MovementStateId State;
        public bool Crouched;
        public sbyte WallSide;
        public Vector3 Velocity;
        public float LookPitch;
        public float Progress;
        public Vector3 Anchor;
        public Vector3 AnchorNormal;

        public static BodyState Capture(PlayerMovement movement, float lookPitch)
        {
            MovementProfile p = movement.Profile;
            var state = new BodyState
            {
                State = movement.State,
                Crouched = movement.IsCrouched,
                WallSide = (sbyte)movement.WallSide,
                Velocity = movement.Velocity,
                LookPitch = lookPitch,
            };

            switch (movement.State)
            {
                case MovementStateId.Mantle:
                case MovementStateId.Vault:
                case MovementStateId.LedgeHang:
                    state.Progress = movement.TraversalProgress;
                    state.Anchor = movement.LedgePoint;
                    state.AnchorNormal = movement.LedgeNormal;
                    break;
                case MovementStateId.WallRun:
                case MovementStateId.WallClimb:
                    state.AnchorNormal = movement.WallNormal;
                    break;
                case MovementStateId.Roll:
                    state.Progress = Mathf.Clamp01(movement.TimeInState / p.rollDuration);
                    break;
                case MovementStateId.Stumble:
                    state.Progress = Mathf.Clamp01(movement.TimeInState / Mathf.Max(0.01f, p.stumbleDuration));
                    break;
            }
            return state;
        }
    }
}
