using System.Collections.Generic;
using UnityEngine;
using ArcherGame.Core;
using ArcherGame.Combat;
using ArcherGame.FX;

namespace ArcherGame.Enemies
{
    /// <summary>
    /// Спавн врагов, переключение в ragdoll и ограничение числа трупов (самые старые убираются).
    /// Ограничение живых врагов вокруг игрока защищает FPS на слабых телефонах.
    /// </summary>
    public sealed class EnemyManager : MonoBehaviour
    {
        public static EnemyManager Instance { get; private set; }

        const int MaxCorpses = 8;
        const float CorpseLife = 25f;

        sealed class Corpse
        {
            public GameObject go;
            public float removeAt;
        }

        readonly Dictionary<EnemyAI, EnemyFactory.Bone[]> _bones = new Dictionary<EnemyAI, EnemyFactory.Bone[]>(32);
        readonly Queue<Corpse> _corpses = new Queue<Corpse>(16);
        readonly List<EnemyAI> _alive = new List<EnemyAI>(64);

        public int AliveCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _alive.Count; i++) if (_alive[i] != null && !_alive[i].IsDead) c++;
                return c;
            }
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public EnemyAI Spawn(EnemyDef def, Vector3 pos)
        {
            var ai = EnemyFactory.Create(def, pos, out var bones);
            ai.transform.SetParent(transform, true);
            _bones[ai] = bones;
            _alive.Add(ai);
            return ai;
        }

        public void OnEnemyDied(EnemyAI ai, DamageInfo info)
        {
            if (!_bones.TryGetValue(ai, out var bones)) return;
            _bones.Remove(ai);
            _alive.Remove(ai);
            EnableRagdoll(bones, info);

            _corpses.Enqueue(new Corpse { go = ai.gameObject, removeAt = Time.time + CorpseLife });
            while (_corpses.Count > MaxCorpses) RemoveCorpse(_corpses.Dequeue());
        }

        void EnableRagdoll(EnemyFactory.Bone[] bones, DamageInfo info)
        {
            // суставы: лёгкие лимиты, чтобы тело падало естественно, но не «ломалось»
            for (int i = 0; i < bones.Length; i++)
            {
                var b = bones[i];
                b.col.isTrigger = false;
                b.rb.isKinematic = false;
                b.rb.interpolation = RigidbodyInterpolation.None;
                b.rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                if (b.parent != null)
                {
                    var j = b.tr.gameObject.AddComponent<CharacterJoint>();
                    j.connectedBody = b.parent.GetComponent<Rigidbody>();
                    j.enablePreprocessing = false;
                    j.enableProjection = true;
                    j.lowTwistLimit = new SoftJointLimit { limit = -25f };
                    j.highTwistLimit = new SoftJointLimit { limit = 25f };
                    j.swing1Limit = new SoftJointLimit { limit = 35f };
                    j.swing2Limit = new SoftJointLimit { limit = 35f };
                }
            }

            // удар: толкаем ближайшую к точке попадания кость сильнее, остальные слегка
            Vector3 dir = info.direction.sqrMagnitude > 0.01f ? info.direction.normalized : Vector3.forward;
            float best = float.MaxValue;
            int bestIdx = 0;
            for (int i = 0; i < bones.Length; i++)
            {
                float d = (bones[i].tr.position - info.point).sqrMagnitude;
                if (d < best) { best = d; bestIdx = i; }
            }
            for (int i = 0; i < bones.Length; i++)
            {
                float k = i == bestIdx ? 1f : 0.35f;
                bones[i].rb.AddForce(dir * info.impulse * k, ForceMode.Impulse);
            }
            bones[bestIdx].rb.AddForceAtPosition(dir * info.impulse * (info.headshot ? 1.4f : 1f), info.point, ForceMode.Impulse);
        }

        /// <summary>Убрать живого врага без событий (выгрузка чанка).</summary>
        public void Despawn(EnemyAI ai)
        {
            if (ai == null) return;
            _bones.Remove(ai);
            _alive.Remove(ai);
            Destroy(ai.gameObject);
        }

        void Update()
        {
            if (_corpses.Count > 0 && Time.time >= _corpses.Peek().removeAt)
                RemoveCorpse(_corpses.Dequeue());
        }

        void RemoveCorpse(Corpse c)
        {
            if (c != null && c.go != null) Destroy(c.go);
        }

        /// <summary>Очистка всех врагов — используется при возрождении игрока/перезапуске.</summary>
        public void ClearAll()
        {
            foreach (var kv in _bones) if (kv.Key != null) Destroy(kv.Key.gameObject);
            _bones.Clear();
            _alive.Clear();
            while (_corpses.Count > 0) RemoveCorpse(_corpses.Dequeue());
        }
    }
}
