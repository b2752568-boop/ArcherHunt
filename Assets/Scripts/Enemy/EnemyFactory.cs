using UnityEngine;
using ArcherGame.Core;
using ArcherGame.Combat;

namespace ArcherGame.Enemies
{
    /// <summary>
    /// Собирает врага из примитивов: корень с CharacterController + 7 костей-«частей тела»
    /// (Rigidbody kinematic + коллайдер + HitZone). При смерти EnemyManager включает физику и добавляет суставы.
    /// Замените на префаб с настоящей моделью: достаточно сохранить HitZone на костях.
    /// </summary>
    public static class EnemyFactory
    {
        public sealed class Bone
        {
            public Transform tr;
            public Rigidbody rb;
            public Collider col;
            public Transform parent; // для суставов
            public Vector3 jointAxis;
        }

        public static EnemyAI Create(EnemyDef def, Vector3 pos, out Bone[] bones)
        {
            var root = new GameObject("Enemy_" + def.id);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, Random.value * 360f, 0f);
            float s = def.scale;

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f * s;
            cc.radius = 0.32f * s;
            cc.center = new Vector3(0f, 0.9f * s, 0f);
            cc.stepOffset = 0.4f;

            var health = root.AddComponent<Health>();
            health.Init(def.maxHealth);

            var skin = Prims.Lit(def.skin);
            var cloth = Prims.Lit(def.cloth);
            var dark = Prims.Lit(def.cloth * 0.55f + new Color(0.03f, 0.03f, 0.03f));

            bones = new Bone[7];
            // 0 таз, 1 торс, 2 голова, 3 рука Л, 4 рука П, 5 нога Л, 6 нога П
            bones[0] = MakeBone(root.transform, "Pelvis", health, dark, Prims.Cube, new Vector3(0f, 0.95f, 0f) * s, new Vector3(0.38f, 0.22f, 0.24f) * s, 0.7f, false, 8f * s, null);
            bones[1] = MakeBone(root.transform, "Torso", health, cloth, Prims.Cube, new Vector3(0f, 1.3f, 0f) * s, new Vector3(0.48f, 0.55f, 0.26f) * s, 1f, false, 12f * s, bones[0]);
            bones[2] = MakeBone(root.transform, "Head", health, skin, Prims.Sphere, new Vector3(0f, 1.74f, 0f) * s, new Vector3(0.25f, 0.28f, 0.25f) * s, 2.5f, true, 4f * s, bones[1]);
            bones[3] = MakeBone(root.transform, "ArmL", health, skin, Prims.Cube, new Vector3(-0.34f, 1.3f, 0f) * s, new Vector3(0.12f, 0.6f, 0.12f) * s, 0.7f, false, 3f * s, bones[1]);
            bones[4] = MakeBone(root.transform, "ArmR", health, skin, Prims.Cube, new Vector3(0.34f, 1.3f, 0f) * s, new Vector3(0.12f, 0.6f, 0.12f) * s, 0.7f, false, 3f * s, bones[1]);
            bones[5] = MakeBone(root.transform, "LegL", health, dark, Prims.Cube, new Vector3(-0.13f, 0.5f, 0f) * s, new Vector3(0.16f, 0.9f, 0.16f) * s, 0.7f, false, 6f * s, bones[0]);
            bones[6] = MakeBone(root.transform, "LegR", health, dark, Prims.Cube, new Vector3(0.13f, 0.5f, 0f) * s, new Vector3(0.16f, 0.9f, 0.16f) * s, 0.7f, false, 6f * s, bones[0]);

            // кости не должны блокировать собственный CharacterController
            for (int i = 0; i < bones.Length; i++)
                Physics.IgnoreCollision(cc, bones[i].col, true);

            var ai = root.AddComponent<EnemyAI>();
            ai.Init(def, health, cc);
            return ai;
        }

        static Bone MakeBone(Transform root, string name, Health owner, Material mat, Mesh mesh,
            Vector3 localPos, Vector3 size, float mult, bool head, float mass, Bone parent)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(root, false);
            t.localPosition = localPos;

            // визуал и коллайдер на одном объекте; масштаб = размер части тела
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.localScale = size;

            Collider col;
            if (mesh == Prims.Sphere) col = go.AddComponent<SphereCollider>();
            else col = go.AddComponent<BoxCollider>();

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

            var zone = go.AddComponent<HitZone>();
            zone.owner = owner;
            zone.body = rb;
            zone.multiplier = mult;
            zone.isHead = head;

            return new Bone { tr = t, rb = rb, col = col, parent = parent != null ? parent.tr : null };
        }
    }
}
