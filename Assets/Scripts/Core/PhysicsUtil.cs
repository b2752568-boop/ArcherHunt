using UnityEngine;

namespace ArcherGame.Core
{
    /// <summary>Касты с игнорированием своих коллайдеров, без аллокаций.</summary>
    public static class PhysicsUtil
    {
        static readonly RaycastHit[] Buf = new RaycastHit[32];

        public static bool RaycastIgnoring(Vector3 origin, Vector3 dir, float maxDist, int mask,
            Transform ignore, out RaycastHit best)
        {
            int n = Physics.RaycastNonAlloc(origin, dir, Buf, maxDist, mask, QueryTriggerInteraction.Ignore);
            return Pick(n, ignore, out best);
        }

        public static bool SphereCastIgnoring(Vector3 origin, float radius, Vector3 dir, float maxDist, int mask,
            Transform ignore, out RaycastHit best)
        {
            int n = Physics.SphereCastNonAlloc(origin, radius, dir, Buf, maxDist, mask, QueryTriggerInteraction.Ignore);
            return Pick(n, ignore, out best);
        }

        /// <summary>Только статика (без Rigidbody): земля, деревья, камни. Нужен для декалей крови.</summary>
        public static bool RaycastStatic(Vector3 origin, Vector3 dir, float maxDist, out RaycastHit best)
        {
            int n = Physics.RaycastNonAlloc(origin, dir, Buf, maxDist, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            best = default;
            float bd = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = Buf[i];
                if (h.collider.attachedRigidbody != null) continue;
                if (h.distance < bd) { bd = h.distance; best = h; found = true; }
            }
            return found;
        }

        static bool Pick(int n, Transform ignore, out RaycastHit best)
        {
            best = default;
            float bd = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = Buf[i];
                if (ignore != null && h.collider.transform.IsChildOf(ignore)) continue;
                if (h.distance < bd) { bd = h.distance; best = h; found = true; }
            }
            return found;
        }
    }
}
