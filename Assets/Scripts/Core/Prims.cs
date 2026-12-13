using System.Collections.Generic;
using UnityEngine;

namespace ArcherGame.Core
{
    /// <summary>
    /// Кэш встроенных мешей и материалов. Примитивы берутся один раз, визуал собирается
    /// из MeshFilter+MeshRenderer без лишних коллайдеров. Материалы кэшируются по цвету.
    /// </summary>
    public static class Prims
    {
        static Mesh _cube, _sphere, _cylinder, _quad;
        static Material _baseLit;
        static readonly Dictionary<uint, Material> LitCache = new Dictionary<uint, Material>(32);
        static readonly Dictionary<uint, Material> SpriteCache = new Dictionary<uint, Material>(8);

        public static Mesh Cube => _cube != null ? _cube : (_cube = Grab(PrimitiveType.Cube));
        public static Mesh Sphere => _sphere != null ? _sphere : (_sphere = Grab(PrimitiveType.Sphere));
        public static Mesh Cylinder => _cylinder != null ? _cylinder : (_cylinder = Grab(PrimitiveType.Cylinder));
        public static Mesh Quad => _quad != null ? _quad : (_quad = Grab(PrimitiveType.Quad));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _cube = _sphere = _cylinder = _quad = null;
            _baseLit = null;
            LitCache.Clear();
            SpriteCache.Clear();
        }

        static Mesh Grab(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            if (_baseLit == null) _baseLit = go.GetComponent<MeshRenderer>().sharedMaterial;
            Object.DestroyImmediate(go);
            return mesh;
        }

        static uint Pack(Color c)
        {
            Color32 k = c;
            return ((uint)k.r << 24) | ((uint)k.g << 16) | ((uint)k.b << 8) | k.a;
        }

        /// <summary>Освещаемый материал (Standard из встроенного примитива), с GPU instancing.</summary>
        public static Material Lit(Color color)
        {
            uint key = Pack(color);
            if (LitCache.TryGetValue(key, out var m) && m != null) return m;
            if (_baseLit == null) Grab(PrimitiveType.Cube);
            m = new Material(_baseLit) { color = color, enableInstancing = true };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.12f);
            LitCache[key] = m;
            return m;
        }

        /// <summary>Неосвещаемый материал для FX, декалей и маяков (Sprites/Default всегда есть в билде).</summary>
        public static Material Sprite(Color color)
        {
            uint key = Pack(color);
            if (SpriteCache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find("Sprites/Default")) { color = color };
            SpriteCache[key] = m;
            return m;
        }

        /// <summary>Создаёт визуальный объект (меш + материал) без коллайдера.</summary>
        public static GameObject Visual(string name, Transform parent, Mesh mesh, Material mat,
            Vector3 localPos, Vector3 localScale, bool castShadows = false)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On
                                              : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
