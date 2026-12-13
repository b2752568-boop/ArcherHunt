using UnityEngine;
using ArcherGame.Core;

namespace ArcherGame.FX
{
    /// <summary>
    /// Кровь и искры: кольцевой буфер заранее созданных ParticleSystem + кольцевой буфер декалей на земле.
    /// Никаких Instantiate/Destroy в бою, жёсткий лимит частиц и декалей.
    /// Если кровь выключена в настройках — вместо неё нейтральные искры и без декалей.
    /// </summary>
    public sealed class BloodFx : MonoBehaviour
    {
        const int BurstCount = 12;
        const int DecalCount = 48;

        static BloodFx _i;

        ParticleSystem[] _bursts;
        Transform[] _decals;
        int _burstIdx, _decalIdx;

        static readonly Color BloodA = new Color(0.55f, 0.02f, 0.03f, 1f);
        static readonly Color BloodB = new Color(0.8f, 0.05f, 0.05f, 1f);
        static readonly Color SparkA = new Color(0.9f, 0.9f, 0.85f, 1f);
        static readonly Color SparkB = new Color(1f, 0.85f, 0.4f, 1f);
        static readonly Color DustA = new Color(0.55f, 0.45f, 0.32f, 1f);
        static readonly Color DustB = new Color(0.4f, 0.36f, 0.3f, 1f);

        void Awake()
        {
            _i = this;
            _bursts = new ParticleSystem[BurstCount];
            for (int i = 0; i < BurstCount; i++) _bursts[i] = MakeBurst(i);

            _decals = new Transform[DecalCount];
            var decalMat = Prims.Sprite(new Color(0.32f, 0.02f, 0.02f, 0.85f));
            for (int i = 0; i < DecalCount; i++)
            {
                var d = Prims.Visual("Decal" + i, transform, Prims.Quad, decalMat, Vector3.zero, Vector3.one);
                d.SetActive(false);
                _decals[i] = d.transform;
            }
        }

        void OnDestroy()
        {
            if (_i == this) _i = null;
        }

        ParticleSystem MakeBurst(int index)
        {
            var go = new GameObject("Burst" + index);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.gravityModifier = 1.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.02f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Prims.Sprite(Color.white);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        // ---------- публичный API ----------

        /// <summary>Попадание в живую цель. dir — направление ОТ цели (куда летят брызги).</summary>
        public static void Hit(Vector3 point, Vector3 dir, bool headshot, bool killed)
        {
            if (_i == null) return;
            int count = killed ? 40 : (headshot ? 28 : 16);
            if (GameSettings.BloodEnabled)
            {
                _i.Emit(point, dir, count, BloodA, BloodB);
                _i.Splat(point, killed ? 1.5f : 0.7f);
                if (killed) _i.Splat(point + dir * 0.6f, 1.0f);
            }
            else
            {
                _i.Emit(point, dir, count / 2, SparkA, SparkB);
            }
        }

        /// <summary>Попадание в мир (земля, дерево, камень).</summary>
        public static void Impact(Vector3 point, Vector3 normal)
        {
            if (_i == null) return;
            _i.Emit(point, normal, 8, DustA, DustB);
        }

        // ---------- внутренности ----------

        void Emit(Vector3 point, Vector3 dir, int count, Color a, Color b)
        {
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.up;
            var ps = _bursts[_burstIdx];
            _burstIdx = (_burstIdx + 1) % _bursts.Length;
            ps.transform.SetPositionAndRotation(point, Quaternion.LookRotation(dir));
            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            if (!ps.isPlaying) ps.Play();
            ps.Emit(count);
        }

        void Splat(Vector3 from, float size)
        {
            if (!PhysicsUtil.RaycastStatic(from + Vector3.up * 0.4f, Vector3.down, 4f, out var h)) return;
            var d = _decals[_decalIdx];
            _decalIdx = (_decalIdx + 1) % _decals.Length;
            d.gameObject.SetActive(true);
            d.SetPositionAndRotation(h.point + h.normal * 0.02f,
                Quaternion.LookRotation(-h.normal) * Quaternion.Euler(0f, 0f, Random.value * 360f));
            d.localScale = Vector3.one * (size * Random.Range(0.6f, 1.1f));
        }
    }
}
