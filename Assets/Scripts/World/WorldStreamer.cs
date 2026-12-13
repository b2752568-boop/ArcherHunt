using System.Collections.Generic;
using UnityEngine;
using ArcherGame.Core;
using ArcherGame.Enemies;
using ArcherGame.Player;

namespace ArcherGame.World
{
    /// <summary>Фиксированный лагерь врагов (для сюжетных заданий).</summary>
    public struct Camp
    {
        public Vector2 xz;
        public int bandits, archers, brutes;
    }

    /// <summary>
    /// Бесконечный-по-сути открытый мир: процедурный рельеф по чанкам 64×64 м вокруг игрока.
    /// За кадр строится не более одного чанка (нет фризов), чанки за пределами радиуса выгружаются,
    /// а враги выгруженного чанка удаляются (иначе провалятся под землю) и появятся снова при возвращении.
    /// Высота — чистая функция Height(x,z): по ней же ставим игрока, NPC и врагов.
    /// </summary>
    public sealed class WorldStreamer : MonoBehaviour
    {
        public const float ChunkSize = 64f;
        const int Res = 24;                 // квадов на чанк
        public int loadRadius = 2;          // 5×5 чанков
        public int maxAliveEnemies = 14;

        public static WorldStreamer Instance { get; private set; }

        sealed class Chunk
        {
            public GameObject go;
            public List<EnemyAI> enemies = new List<EnemyAI>(6);
        }

        readonly Dictionary<Vector2Int, Chunk> _chunks = new Dictionary<Vector2Int, Chunk>(32);
        readonly List<Vector2Int> _wanted = new List<Vector2Int>(32);
        readonly List<Camp> _camps = new List<Camp>(8);
        readonly List<EnemyDef> _defs = new List<EnemyDef>(3);

        Material _groundMat, _trunkMat, _leafMat, _rockMat;
        Vector2Int _lastCenter = new Vector2Int(int.MinValue, int.MinValue);
        float _nextScan;
        Transform _focus;

        // временные буферы, чтобы не аллоцировать при построении каждого чанка
        static readonly Vector3[] Verts = new Vector3[(Res + 1) * (Res + 1)];
        static readonly Vector3[] Norms = new Vector3[(Res + 1) * (Res + 1)];
        static readonly Vector2[] UVs = new Vector2[(Res + 1) * (Res + 1)];
        static readonly int[] Tris = new int[Res * Res * 6];

        public int LoadedChunks => _chunks.Count;

        void Awake()
        {
            Instance = this;
            _groundMat = Prims.Lit(new Color(0.28f, 0.42f, 0.2f));
            _trunkMat = Prims.Lit(new Color(0.3f, 0.2f, 0.1f));
            _leafMat = Prims.Lit(new Color(0.12f, 0.3f, 0.12f));
            _rockMat = Prims.Lit(new Color(0.42f, 0.42f, 0.4f));
            _defs.Add(EnemyDef.Bandit());
            _defs.Add(EnemyDef.Archer());
            _defs.Add(EnemyDef.Brute());
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void SetFocus(Transform t) { _focus = t; }
        public void AddCamp(Camp c) { _camps.Add(c); }

        // ---------- рельеф ----------

        public static float Height(float x, float z)
        {
            float big = (Mathf.PerlinNoise(x * 0.008f + 311.7f, z * 0.008f + 77.3f) - 0.5f) * 46f;
            float mid = (Mathf.PerlinNoise(x * 0.03f + 5.1f, z * 0.03f + 91.7f) - 0.5f) * 8f;
            float small = (Mathf.PerlinNoise(x * 0.12f, z * 0.12f) - 0.5f) * 0.8f;
            float d = Mathf.Sqrt(x * x + z * z);
            float mask = Mathf.SmoothStep(0f, 1f, (d - 28f) / 70f); // деревня на ровном месте
            return (big + mid) * mask + small * mask;
        }

        static Vector3 NormalAt(float x, float z)
        {
            const float e = 0.5f;
            float dx = Height(x + e, z) - Height(x - e, z);
            float dz = Height(x, z + e) - Height(x, z - e);
            return new Vector3(-dx, 2f * e, -dz).normalized;
        }

        // ---------- стриминг ----------

        void Update()
        {
            if (_focus == null) return;
            var c = new Vector2Int(Mathf.FloorToInt(_focus.position.x / ChunkSize), Mathf.FloorToInt(_focus.position.z / ChunkSize));
            if (c != _lastCenter) { _lastCenter = c; Rescan(c); }

            // строим максимум один чанк за кадр
            if (_wanted.Count > 0)
            {
                var key = _wanted[_wanted.Count - 1];
                _wanted.RemoveAt(_wanted.Count - 1);
                if (!_chunks.ContainsKey(key)) BuildChunk(key);
            }
        }

        void Rescan(Vector2Int center)
        {
            _wanted.Clear();
            // порядок: дальние первыми (берём с конца списка -> ближние строятся первыми)
            for (int r = loadRadius; r >= 0; r--)
                for (int dx = -r; dx <= r; dx++)
                    for (int dz = -r; dz <= r; dz++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != r) continue;
                        var k = new Vector2Int(center.x + dx, center.y + dz);
                        if (!_chunks.ContainsKey(k)) _wanted.Add(k);
                    }

            // выгрузка
            var toRemove = ListPool;
            toRemove.Clear();
            foreach (var kv in _chunks)
            {
                int d = Mathf.Max(Mathf.Abs(kv.Key.x - center.x), Mathf.Abs(kv.Key.y - center.y));
                if (d > loadRadius + 1) toRemove.Add(kv.Key);
            }
            for (int i = 0; i < toRemove.Count; i++) UnloadChunk(toRemove[i]);
        }

        static readonly List<Vector2Int> ListPool = new List<Vector2Int>(8);

        /// <summary>Синхронно загружает чанки вокруг точки — нужно перед появлением игрока, чтобы он не провалился.</summary>
        public void PreloadAround(Vector3 pos, int radius)
        {
            var c = new Vector2Int(Mathf.FloorToInt(pos.x / ChunkSize), Mathf.FloorToInt(pos.z / ChunkSize));
            for (int dx = -radius; dx <= radius; dx++)
                for (int dz = -radius; dz <= radius; dz++)
                {
                    var k = new Vector2Int(c.x + dx, c.y + dz);
                    if (!_chunks.ContainsKey(k)) BuildChunk(k);
                }
            _lastCenter = c;
        }

        void UnloadChunk(Vector2Int key)
        {
            if (!_chunks.TryGetValue(key, out var ch)) return;
            for (int i = 0; i < ch.enemies.Count; i++)
                if (ch.enemies[i] != null && !ch.enemies[i].IsDead) EnemyManager.Instance?.Despawn(ch.enemies[i]);
            if (ch.go != null)
            {
                var mf = ch.go.GetComponentsInChildren<MeshFilter>();
                for (int i = 0; i < mf.Length; i++)
                    if (mf[i].sharedMesh != null && mf[i].sharedMesh != Prims.Cube) Destroy(mf[i].sharedMesh);
                Destroy(ch.go);
            }
            _chunks.Remove(key);
        }

        // ---------- построение чанка ----------

        void BuildChunk(Vector2Int key)
        {
            var ch = new Chunk();
            var root = new GameObject("Chunk_" + key.x + "_" + key.y);
            root.transform.SetParent(transform, false);
            ch.go = root;
            _chunks[key] = ch;

            float ox = key.x * ChunkSize, oz = key.y * ChunkSize;
            float step = ChunkSize / Res;
            int vi = 0;
            for (int zi = 0; zi <= Res; zi++)
                for (int xi = 0; xi <= Res; xi++, vi++)
                {
                    float x = ox + xi * step, z = oz + zi * step;
                    Verts[vi] = new Vector3(x, Height(x, z), z);
                    Norms[vi] = NormalAt(x, z);
                    UVs[vi] = new Vector2(x * 0.1f, z * 0.1f);
                }
            int ti = 0;
            for (int zi = 0; zi < Res; zi++)
                for (int xi = 0; xi < Res; xi++)
                {
                    int a = zi * (Res + 1) + xi, b = a + 1, c = a + Res + 1, d = c + 1;
                    Tris[ti++] = a; Tris[ti++] = c; Tris[ti++] = b;
                    Tris[ti++] = b; Tris[ti++] = c; Tris[ti++] = d;
                }
            var mesh = new Mesh { name = "Terrain" };
            mesh.SetVertices(Verts);
            mesh.SetNormals(Norms);
            mesh.SetUVs(0, UVs);
            mesh.SetTriangles(Tris, 0);
            mesh.RecalculateBounds();

            var terrain = new GameObject("Terrain");
            terrain.transform.SetParent(root.transform, false);
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = terrain.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _groundMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            terrain.AddComponent<MeshCollider>().sharedMesh = mesh;
            terrain.isStatic = true;

            BuildProps(ch, key, ox, oz);
            SpawnEnemies(ch, key, ox, oz);
        }

        static int Hash(int x, int z, int salt)
        {
            unchecked
            {
                int h = x * 73856093 ^ z * 19349663 ^ salt * 83492791;
                h ^= h >> 13; h *= 1274126177; h ^= h >> 16;
                return h & 0x7fffffff;
            }
        }

        void BuildProps(Chunk ch, Vector2Int key, float ox, float oz)
        {
            var rng = new System.Random(Hash(key.x, key.y, 1));
            var trunks = new List<CombineInstance>(32);
            var leaves = new List<CombineInstance>(32);
            var rocks = new List<CombineInstance>(8);
            int count = 22;

            for (int i = 0; i < count; i++)
            {
                float x = ox + (float)rng.NextDouble() * ChunkSize;
                float z = oz + (float)rng.NextDouble() * ChunkSize;
                float dist = Mathf.Sqrt(x * x + z * z);
                if (dist < 24f) continue;                         // деревня свободна
                if (NormalAt(x, z).y < 0.78f) continue;            // не на крутом склоне
                float y = Height(x, z);
                float s = 0.8f + (float)rng.NextDouble() * 0.9f;

                if (rng.NextDouble() < 0.82)
                {
                    var tm = Matrix4x4.TRS(new Vector3(x, y + 1.6f * s, z), Quaternion.identity, new Vector3(0.45f, 1.6f * s, 0.45f));
                    trunks.Add(new CombineInstance { mesh = Prims.Cylinder, transform = tm });
                    var lm = Matrix4x4.TRS(new Vector3(x, y + 3.9f * s, z), Quaternion.identity, new Vector3(2.6f, 2.8f, 2.6f) * s);
                    leaves.Add(new CombineInstance { mesh = Prims.Sphere, transform = lm });
                    var col = new GameObject("TreeCol");
                    col.transform.SetParent(ch.go.transform, false);
                    col.transform.position = new Vector3(x, y + 1.5f, z);
                    var cap = col.AddComponent<CapsuleCollider>();
                    cap.radius = 0.4f; cap.height = 3f;
                }
                else
                {
                    var rm = Matrix4x4.TRS(new Vector3(x, y + 0.4f * s, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), new Vector3(1.6f, 1.1f, 1.3f) * s);
                    rocks.Add(new CombineInstance { mesh = Prims.Sphere, transform = rm });
                    var col = new GameObject("RockCol");
                    col.transform.SetParent(ch.go.transform, false);
                    col.transform.position = new Vector3(x, y + 0.4f * s, z);
                    col.AddComponent<SphereCollider>().radius = 0.7f * s;
                }
            }
            Combine(ch.go.transform, "Trunks", trunks, _trunkMat);
            Combine(ch.go.transform, "Leaves", leaves, _leafMat);
            Combine(ch.go.transform, "Rocks", rocks, _rockMat);
        }

        static void Combine(Transform parent, string name, List<CombineInstance> list, Material mat)
        {
            if (list.Count == 0) return;
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.CombineMeshes(list.ToArray(), true, true);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.isStatic = true;
        }

        void SpawnEnemies(Chunk ch, Vector2Int key, float ox, float oz)
        {
            var em = EnemyManager.Instance;
            if (em == null) return;

            // сюжетные лагеря
            for (int i = 0; i < _camps.Count; i++)
            {
                var c = _camps[i];
                if (c.xz.x < ox || c.xz.x >= ox + ChunkSize || c.xz.y < oz || c.xz.y >= oz + ChunkSize) continue;
                SpawnGroup(ch, c.xz, c.bandits, c.archers, c.brutes);
            }

            // случайные патрули: детерминированно по хэшу чанка, вдали от деревни
            float cx = ox + ChunkSize * 0.5f, cz = oz + ChunkSize * 0.5f;
            if (Mathf.Sqrt(cx * cx + cz * cz) > 120f && Hash(key.x, key.y, 7) % 3 == 0)
            {
                int h = Hash(key.x, key.y, 9);
                var p = new Vector2(ox + 12f + (h % 40), oz + 12f + ((h >> 8) % 40));
                SpawnGroup(ch, p, 1 + h % 3, (h >> 4) % 2, (h >> 6) % 5 == 0 ? 1 : 0);
            }
        }

        void SpawnGroup(Chunk ch, Vector2 xz, int bandits, int archers, int brutes)
        {
            var em = EnemyManager.Instance;
            int total = bandits + archers + brutes;
            for (int i = 0; i < total; i++)
            {
                if (em.AliveCount >= maxAliveEnemies) return;
                float a = i * 2.4f;
                float x = xz.x + Mathf.Cos(a) * 3f, z = xz.y + Mathf.Sin(a) * 3f;
                int type = i < bandits ? 0 : (i < bandits + archers ? 1 : 2);
                var ai = em.Spawn(_defs[type], new Vector3(x, Height(x, z) + 0.15f, z));
                ch.enemies.Add(ai);
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.25f);
            foreach (var kv in _chunks)
                Gizmos.DrawWireCube(new Vector3((kv.Key.x + 0.5f) * ChunkSize, 0f, (kv.Key.y + 0.5f) * ChunkSize), new Vector3(ChunkSize, 1f, ChunkSize));
        }
#endif
    }
}
