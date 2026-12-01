using UnityEngine;

namespace Showrunner.Player
{
    internal struct Ledge
    {
        public Vector3 Point;
        public Vector3 Normal;
        public float Height;
        public Vector3 StandFeet;
        public bool CanStand;
    }

    internal static class LedgeProbe
    {
        const float EdgeInset = 0.1f;
        const float MinTopNormalY = 0.82f;
        const float MaxWallNormalY = 0.3f;
        const float MinFacing = 0.5f;

        public static bool TryFind(PlayerMovement m, Vector3 feet, Vector3 forward, float minHeight, float maxHeight,
                                   float reach, out Ledge ledge)
        {
            ledge = default;
            CharacterController cc = m.Controller;
            LayerMask layers = m.CollisionLayers;

            if (!FindWall(cc, feet, forward, reach, maxHeight, layers, out RaycastHit wall)) return false;
            Vector3 normal = MovementUtility.Flat(wall.normal).normalized;

            Vector3 edge = wall.point - normal * EdgeInset;
            Vector3 downFrom = new Vector3(edge.x, feet.y + maxHeight + 0.1f, edge.z);
            if (Physics.CheckSphere(downFrom, 0.05f, layers, QueryTriggerInteraction.Ignore)) return false;
            if (!MovementUtility.Raycast(cc, downFrom, Vector3.down, maxHeight - minHeight + 0.1f, layers, out RaycastHit top))
                return false;
            if (top.normal.y < MinTopNormalY) return false;

            float height = top.point.y - feet.y;
            if (height < minHeight || height > maxHeight) return false;

            ledge.Point = new Vector3(wall.point.x, top.point.y, wall.point.z);
            ledge.Normal = normal;
            ledge.Height = height;

            Vector3 stand = wall.point - normal * (cc.radius + EdgeInset);
            Vector3 standFrom = new Vector3(stand.x, top.point.y + 0.3f, stand.z);
            if (MovementUtility.Raycast(cc, standFrom, Vector3.down, 0.6f, layers, out RaycastHit floor) &&
                floor.normal.y >= MinTopNormalY)
            {
                ledge.StandFeet = floor.point + Vector3.up * 0.05f;
                ledge.CanStand = MovementUtility.IsCapsuleClear(cc, ledge.StandFeet, cc.height, 0.05f, layers);
            }
            return true;
        }

        public static Vector3 HangFeet(CharacterController cc, Ledge ledge, float hangDepth) =>
            ledge.Point + ledge.Normal * (cc.radius + cc.skinWidth + 0.02f) + Vector3.down * hangDepth;

        static bool FindWall(CharacterController cc, Vector3 feet, Vector3 forward, float reach, float maxHeight,
                             LayerMask layers, out RaycastHit wall)
        {
            float chest = Mathf.Min(1f, cc.height * 0.5f);
            float head = Mathf.Min(maxHeight - 0.1f, cc.height - 0.2f);
            return CastWall(cc, feet + Vector3.up * chest, forward, reach, layers, out wall) ||
                   (head > chest && CastWall(cc, feet + Vector3.up * head, forward, reach, layers, out wall));
        }

        static bool CastWall(CharacterController cc, Vector3 origin, Vector3 forward, float reach, LayerMask layers,
                             out RaycastHit wall)
        {
            float probe = cc.radius * 0.5f;
            if (!MovementUtility.SphereCast(cc, origin, probe, forward, probe + reach, layers, out wall)) return false;
            if (Mathf.Abs(wall.normal.y) > MaxWallNormalY) return false;
            return Vector3.Dot(-MovementUtility.Flat(wall.normal).normalized, forward) >= MinFacing;
        }
    }
}
