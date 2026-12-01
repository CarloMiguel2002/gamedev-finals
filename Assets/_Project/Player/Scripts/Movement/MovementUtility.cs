using UnityEngine;

namespace Showrunner.Player
{
    public static class MovementOrder
    {
        public const int Input = -30;
        public const int Look = -20;
        public const int Movement = -10;
        public const int Camera = 50;
        public const int CameraFov = 60;
        public const int Body = 60;
        public const int Arms = 65;
    }

    public static class MovementUtility
    {
        static readonly RaycastHit[] hitBuffer = new RaycastHit[16];
        static readonly Collider[] overlapBuffer = new Collider[16];

        public static Vector3 Feet(CharacterController controller) =>
            controller.transform.position + Vector3.up * FeetOffset(controller);

        public static float FeetOffset(CharacterController controller) =>
            controller.center.y - controller.height * 0.5f;

        public static bool IsSelf(Collider other, CharacterController controller) =>
            other == controller || other.transform.IsChildOf(controller.transform);

        public static bool SphereCast(CharacterController self, Vector3 origin, float radius, Vector3 direction,
                                      float distance, LayerMask layers, out RaycastHit nearest)
        {
            int count = Physics.SphereCastNonAlloc(origin, radius, direction, hitBuffer, distance, layers,
                                                   QueryTriggerInteraction.Ignore);
            return Nearest(self, count, out nearest);
        }

        public static bool Raycast(CharacterController self, Vector3 origin, Vector3 direction, float distance,
                                   LayerMask layers, out RaycastHit nearest)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, hitBuffer, distance, layers,
                                                QueryTriggerInteraction.Ignore);
            return Nearest(self, count, out nearest);
        }

        static bool Nearest(CharacterController self, int count, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = hitBuffer[i];
                if (IsSelf(h.collider, self)) continue;
                if (h.distance <= 0f && h.point == Vector3.zero) continue;
                if (h.distance < best) { best = h.distance; nearest = h; }
            }
            return best < float.MaxValue;
        }

        public static bool IsCapsuleClear(CharacterController controller, Vector3 feet, float height,
                                          float floorClearance, LayerMask layers)
        {
            float radius = controller.radius;
            Vector3 bottom = feet + Vector3.up * (radius + floorClearance);
            Vector3 top = feet + Vector3.up * Mathf.Max(height - radius, radius + floorClearance);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius * 0.95f, overlapBuffer, layers,
                                                       QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!IsSelf(overlapBuffer[i], controller)) return false;
            return true;
        }

        public static Vector3 WishDirection(Transform player, Vector2 move)
        {
            if (move.sqrMagnitude < 0.0001f) return Vector3.zero;
            Vector3 forward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return (right * move.x + forward * move.y).normalized;
        }

        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        public static float SmootherStep(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * x * (x * (6f * x - 15f) + 10f);
        }
    }
}
