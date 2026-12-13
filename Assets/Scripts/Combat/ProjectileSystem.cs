using UnityEngine;
using ArcherGame.Core;

namespace ArcherGame.Combat
{
    /// <summary>Пул стрел + точка входа для стрельбы. Визуал стрелы собирается из примитивов (замените на префаб с моделью).</summary>
    public sealed class ProjectileSystem : MonoBehaviour
    {
        public static ProjectileSystem Instance { get; private set; }

        ObjectPool<Arrow> _pool;

        public int ActiveArrows => _pool != null ? _pool.ActiveCount : 0;

        void Awake()
        {
            Instance = this;
            _pool = new ObjectPool<Arrow>("Arrows", CreateArrow, 24, transform);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        Arrow CreateArrow()
        {
            var go = new GameObject("Arrow");
            var arrow = go.AddComponent<Arrow>();
            arrow.Setup(this);
            var t = go.transform;
            Prims.Visual("Shaft", t, Prims.Cube, Prims.Lit(new Color(0.55f, 0.38f, 0.2f)),
                new Vector3(0f, 0f, -0.36f), new Vector3(0.014f, 0.014f, 0.72f));
            Prims.Visual("Head", t, Prims.Cube, Prims.Lit(new Color(0.3f, 0.3f, 0.32f)),
                new Vector3(0f, 0f, -0.03f), new Vector3(0.03f, 0.03f, 0.08f));
            Prims.Visual("Fletch", t, Prims.Cube, Prims.Lit(new Color(0.85f, 0.85f, 0.8f)),
                new Vector3(0f, 0f, -0.68f), new Vector3(0.07f, 0.004f, 0.09f));
            return arrow;
        }

        public void Fire(Vector3 pos, Vector3 velocity, Transform owner, float damage, float impulse, bool fromPlayer)
        {
            var a = _pool.Get();
            a.Launch(pos, velocity, owner, damage, impulse, fromPlayer);
        }

        public void Release(Arrow a)
        {
            _pool.Release(a);
        }
    }
}
