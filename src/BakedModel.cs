using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace CasinoHeist
{
    internal static class BakedModel
    {
        static readonly Dictionary<string, (Mesh mesh, Material mat)> Parts = new Dictionary<string, (Mesh, Material)>();
        static BinaryReader Open(string key)
        {
            var stream = typeof(Plugin).Assembly.GetManifestResourceStream("CasinoHeist." + key + ".bin.gz");
            return new BinaryReader(new GZipStream(stream, CompressionMode.Decompress));
        }
        public static void Load()
        {
            if (Parts.Count == 28) return;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Shader shader = cube.GetComponent<Renderer>().sharedMaterial.shader;
            UnityEngine.Object.DestroyImmediate(cube);
            foreach (string key in new[] { "room", "dealer" })
            {
                using var atlas = Open(key + "_atlas");
                if (Encoding.ASCII.GetString(atlas.ReadBytes(4)) != "BMA1") throw new InvalidDataException(key);
                int size = atlas.ReadInt32();
                var pixels = new Color32[size * size];
                byte[] bytes = atlas.ReadBytes(pixels.Length * 3);
                for (int i = 0, j = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(bytes[j++], bytes[j++], bytes[j++], 255);
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = key, hideFlags = HideFlags.HideAndDontSave };
                texture.filterMode = FilterMode.Trilinear;
                texture.anisoLevel = 12;
                texture.mipMapBias = -.65f;
                texture.SetPixels32(pixels);
                texture.Apply(true, true);
                var mat = new Material(shader) { mainTexture = texture, hideFlags = HideFlags.HideAndDontSave };
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", .21f);
                using var r = Open(key + "_mesh");
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BMV1") throw new InvalidDataException(key);
                int nodes = r.ReadInt32();
                for (int g = 0; g < nodes; g++)
                {
                    string name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                    int n = r.ReadInt32(), count = r.ReadInt32();
                    var pos = new Vector3[n];
                    var norms = new Vector3[n];
                    var uv = new Vector2[n];
                    var tris = new int[count];
                    Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    for (int j = 0; j < n; j++)
                    {
                        pos[j] = V();
                        norms[j] = V();
                        uv[j] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    }
                    for (int j = 0; j < count; j++) tris[j] = r.ReadInt32();
                    var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave, vertices = pos, normals = norms, uv = uv, triangles = tris };
                    mesh.RecalculateBounds();
                    mesh.UploadMeshData(true);
                    var surface = mat;
                    if (name == "Head" && mat.HasProperty("_Glossiness"))
                    {
                        surface = new Material(mat) { hideFlags = HideFlags.HideAndDontSave };
                        surface.SetFloat("_Glossiness", .48f);
                    }
                    if (name == "Glow" || name == "Marquee")
                    {
                        surface = new Material(mat) { hideFlags = HideFlags.HideAndDontSave };
                        surface.EnableKeyword("_EMISSION");
                        surface.SetColor("_EmissionColor", name == "Marquee" ? new Color(1.35f, .48f, .075f) : new Color(.39f, .19f, .052f));
                    }
                    Parts[name] = (mesh, surface);
                }
            }
        }
        internal static Transform Part(string key, Transform parent, Vector3 position)
        {
            var go = new GameObject(key);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            if (Parts.TryGetValue(key, out var p))
            {
                go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = p.mat;
            }
            return go.transform;
        }
    }
}
