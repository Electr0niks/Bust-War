using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>
    /// M6: builds low poly meshes from simple shapes (GDD section 11: clean, beveled shapes, no textures). Normals are
    /// blended across soft angles only: a cut edge looks rounded and catches the light, big faces stay flat. One model = one mesh asset with a submesh per material, so a whole body part is one renderer.
    /// </summary>
    public sealed class LowPolyModel
    {
        private const string MeshDir = GreyboxKit.Root + "/Meshes";

        private readonly List<Material> _materials = new List<Material>();
        private readonly List<List<Vector3>> _soups = new List<List<Vector3>>(); // triangles, three points each

        private readonly List<List<Vector2>> _winds = new List<List<Vector2>>(); // uv of each point: phase, freedom to move
        private readonly HashSet<Material> _upright = new HashSet<Material>();

        private const float SmoothAngleDeg = 47f; // just above the 45 degrees of a cut edge

        /// <summary>Height where the wind has no hold, and the distance to the point that moves most (negative: hangs). 0: still.</summary>
        public float WindRoot, WindHeight, WindPhase;

        /// <summary>Where the next shapes go (a group of shapes drawn around its own origin).</summary>
        public Matrix4x4 Place = Matrix4x4.identity;

        /// <summary>Uneven band between two rings of the same number of points, closed at the bottom if asked.</summary>
        public LowPolyModel Band(Material mat, Vector3[] upper, Vector3[] lower, bool closeBottom)
        {
            Vector3 up = Average(upper), down = Average(lower), inside = (up + down) * 0.5f;
            for (int i = 0; i < upper.Length; i++)
            {
                int k = (i + 1) % upper.Length;
                Quad(mat, Matrix4x4.identity, inside, upper[i], upper[k], lower[k], lower[i]);
                if (closeBottom) Tri(mat, Matrix4x4.identity, inside, down, lower[i], lower[k]);
            }
            return this;
        }

        /// <summary>Blade of grass: lit like the ground it grows on, seen from both sides (the material must not cull).</summary>
        public LowPolyModel Blade(Material mat, Vector3 foot, float yawDeg, float width, float height, float lean)
        {
            _upright.Add(mat);
            Quaternion turn = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 side = turn * Vector3.right * (width * 0.5f), front = turn * Vector3.forward * lean;
            Vector3 middle = foot + front * 0.35f + Vector3.up * (height * 0.55f);
            Vector3 behind = foot - turn * Vector3.forward;
            Quad(mat, Matrix4x4.identity, behind, foot - side, foot + side, middle + side * 0.7f, middle - side * 0.7f);
            Tri(mat, Matrix4x4.identity, behind, middle - side * 0.7f, middle + side * 0.7f, foot + front + Vector3.up * height);
            return this;
        }

        private static int Round(int sides) => sides >= 7 && sides < 16 ? sides * 2 : sides; // fewer sides: a shape of its own

        private static Vector3 Average(Vector3[] points)
        {
            Vector3 sum = Vector3.zero;
            foreach (Vector3 p in points) sum += p;
            return sum / points.Length;
        }

        /// <summary>Box with cut edges.</summary>
        public LowPolyModel Box(Material mat, Vector3 center, Vector3 size, Vector3 euler = default, float bevel = 0.04f)
        {
            Vector3 h = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.8f);
            Matrix4x4 m = Matrix4x4.TRS(center, Quaternion.Euler(euler), Vector3.one);

            // The corner (signs) as seen from the face of one axis: full size there, cut on the two others.
            Vector3 P(int axis, Vector3 sign)
            {
                var p = new Vector3(sign.x * (h.x - b), sign.y * (h.y - b), sign.z * (h.z - b));
                p[axis] = sign[axis] * h[axis];
                return p;
            }

            for (int a = 0; a < 3; a++)
            {
                int c = (a + 1) % 3, d = (a + 2) % 3;
                for (int sa = -1; sa <= 1; sa += 2)
                {
                    Vector3 S(int sc, int sd)
                    {
                        Vector3 s = Vector3.zero;
                        s[a] = sa; s[c] = sc; s[d] = sd;
                        return s;
                    }
                    Quad(mat, m, Vector3.zero, P(a, S(-1, -1)), P(a, S(1, -1)), P(a, S(1, 1)), P(a, S(-1, 1)));
                    // Cut edge shared with the next axis' face.
                    for (int sc = -1; sc <= 1; sc += 2)
                        Quad(mat, m, Vector3.zero, P(a, S(sc, -1)), P(a, S(sc, 1)), P(c, S(sc, 1)), P(c, S(sc, -1)));
                }
            }
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        var s = new Vector3(x, y, z);
                        Tri(mat, m, Vector3.zero, P(0, s), P(1, s), P(2, s));
                    }
            return this;
        }

        /// <summary>Flat ring (or disc with inner 0) facing up: patterns on a floor, side by side at one height.</summary>
        public LowPolyModel Ring(Material mat, Vector3 center, float inner, float outer, int sides)
        {
            Matrix4x4 m = Matrix4x4.Translate(center);
            Vector3 P(int i, float r)
            {
                float a = (i + 0.5f) / sides * Mathf.PI * 2f;
                return new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
            }
            for (int i = 0; i < sides; i++)
                Quad(mat, m, Vector3.down, P(i, inner), P(i + 1, inner), P(i + 1, outer), P(i, outer));
            return this;
        }

        /// <summary>Cylinder, truncated cone or cone (top radius 0) along Y.</summary>
        public LowPolyModel Frustum(Material mat, Vector3 center, float bottomRadius, float topRadius, float height, int sides,
            Vector3 euler = default, Vector3? scale = null)
        {
            sides = Round(sides);
            Matrix4x4 m = Matrix4x4.TRS(center, Quaternion.Euler(euler), scale ?? Vector3.one);
            float y = height * 0.5f;
            Vector3 Ring(int i, float r, float at)
            {
                float a = (i + 0.5f) / sides * Mathf.PI * 2f;
                return new Vector3(Mathf.Sin(a) * r, at, Mathf.Cos(a) * r);
            }
            for (int i = 0; i < sides; i++)
            {
                Quad(mat, m, Vector3.zero, Ring(i, bottomRadius, -y), Ring(i + 1, bottomRadius, -y), Ring(i + 1, topRadius, y), Ring(i, topRadius, y));
                Tri(mat, m, Vector3.zero, Vector3.down * y, Ring(i, bottomRadius, -y), Ring(i + 1, bottomRadius, -y));
                Tri(mat, m, Vector3.zero, Vector3.up * y, Ring(i, topRadius, y), Ring(i + 1, topRadius, y));
            }
            return this;
        }

        /// <summary>Ball, or the part of it above fromLatitude (0: a half ball, like a helmet).</summary>
        public LowPolyModel Ball(Material mat, Vector3 center, Vector3 radii, int segments = 8, int rings = 5, float fromLatitudeDeg = -90f)
        {
            if (segments >= 7) { segments = Round(segments); rings *= 2; }
            Matrix4x4 m = Matrix4x4.TRS(center, Quaternion.identity, radii);
            Vector3 P(int seg, int ring)
            {
                float lat = Mathf.Lerp(fromLatitudeDeg, 90f, (float)ring / rings) * Mathf.Deg2Rad;
                float lon = (float)seg / segments * Mathf.PI * 2f;
                return new Vector3(Mathf.Sin(lon) * Mathf.Cos(lat), Mathf.Sin(lat), Mathf.Cos(lon) * Mathf.Cos(lat));
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segments; s++)
                    Quad(mat, m, Vector3.down * 0.01f, P(s, r), P(s + 1, r), P(s + 1, r + 1), P(s, r + 1));
            return this;
        }

        /// <summary>Half ring (or any arc) standing in the XY plane, from +X over the top.</summary>
        public LowPolyModel Arc(Material mat, Vector3 center, float radius, float tube, float arcDeg, int segments, int sides,
            Vector3 euler = default, Vector3? scale = null)
        {
            Matrix4x4 m = Matrix4x4.TRS(center, Quaternion.Euler(euler), scale ?? Vector3.one);
            Vector3 Mid(float i)
            {
                float a = i / segments * arcDeg * Mathf.Deg2Rad;
                return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
            }
            Vector3 P(int i, int s)
            {
                float b = (s + 0.5f) / sides * Mathf.PI * 2f;
                Vector3 mid = Mid(i);
                return mid + mid.normalized * (Mathf.Cos(b) * tube) + Vector3.forward * (Mathf.Sin(b) * tube);
            }
            for (int i = 0; i < segments; i++)
                for (int s = 0; s < sides; s++)
                    Quad(mat, m, Mid(i + 0.5f), P(i, s), P(i + 1, s), P(i + 1, s + 1), P(i, s + 1));
            if (arcDeg < 359f)
                for (int s = 0; s < sides; s++)
                {
                    Tri(mat, m, Mid(0.5f), Mid(0), P(0, s), P(0, s + 1));
                    Tri(mat, m, Mid(segments - 0.5f), Mid(segments), P(segments, s), P(segments, s + 1));
                }
            return this;
        }

        /// <summary>Saves the mesh (same asset on every run) and puts it in the scene under parent.</summary>
        public Renderer Build(Transform parent, string objectName, string meshName, Vector3 position = default, Vector3 euler = default)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(meshName);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = _materials.ToArray();
            return renderer;
        }

        private Mesh SaveMesh(string name)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            System.IO.Directory.CreateDirectory(MeshDir);
            string path = $"{MeshDir}/{name}.asset";
            // Rewritten in place: the scenes keep their reference, and the graphics card gets the new sub-meshes
            // (copying a new mesh over the old asset left it drawing the old ranges with the new materials).
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = name };
            else mesh.Clear(false);
            var winds = new List<Vector2>();
            for (int s = 0; s < _soups.Count; s++)
            {
                points.AddRange(_soups[s]);
                winds.AddRange(_winds[s]);
                AddNormals(_soups[s], _upright.Contains(_materials[s]), normals);
            }
            mesh.indexFormat = points.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, winds);
            mesh.subMeshCount = _soups.Count;
            int start = 0;
            for (int s = 0; s < _soups.Count; s++)
            {
                var indices = new int[_soups[s].Count];
                for (int i = 0; i < indices.Length; i++) indices[i] = start + i;
                mesh.SetTriangles(indices, s);
                start += indices.Length;
            }
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void AddNormals(List<Vector3> soup, bool upright, List<Vector3> normals)
        {
            if (upright)
            {
                for (int i = 0; i < soup.Count; i++) normals.Add(Vector3.up);
                return;
            }
            // Faces around each point; longer vectors for larger faces, which keeps the large ones flat.
            var around = new Dictionary<Vector3Int, List<Vector3>>();
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 2000f);
            for (int i = 0; i < soup.Count; i += 3)
            {
                Vector3 face = Vector3.Cross(soup[i + 1] - soup[i], soup[i + 2] - soup[i]);
                for (int k = 0; k < 3; k++)
                {
                    Vector3Int key = Key(soup[i + k]);
                    if (!around.TryGetValue(key, out List<Vector3> faces)) around.Add(key, faces = new List<Vector3>());
                    faces.Add(face);
                }
            }
            float limit = Mathf.Cos(SmoothAngleDeg * Mathf.Deg2Rad);
            for (int i = 0; i < soup.Count; i += 3)
            {
                Vector3 own = Vector3.Cross(soup[i + 1] - soup[i], soup[i + 2] - soup[i]).normalized;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 sum = Vector3.zero;
                    foreach (Vector3 face in around[Key(soup[i + k])])
                        if (Vector3.Dot(face.normalized, own) >= limit) sum += face;
                    normals.Add(sum.sqrMagnitude > 0f ? sum.normalized : own);
                }
            }
        }

        private void Quad(Material mat, in Matrix4x4 m, Vector3 inside, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Tri(mat, m, inside, a, b, c);
            Tri(mat, m, inside, a, c, d);
        }

        // Always turned away from a point inside the shape, so shapes never worry about winding.
        private void Tri(Material mat, in Matrix4x4 m, Vector3 inside, Vector3 a, Vector3 b, Vector3 c)
        {
            Matrix4x4 world = Place * m;
            a = world.MultiplyPoint3x4(a); b = world.MultiplyPoint3x4(b); c = world.MultiplyPoint3x4(c);
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return; // flat triangle (tip of a cone)
            if (Vector3.Dot(n, (a + b + c) / 3f - world.MultiplyPoint3x4(inside)) < 0f) (b, c) = (c, b);
            int index = _materials.IndexOf(mat);
            if (index < 0)
            {
                index = _materials.Count;
                _materials.Add(mat);
                _soups.Add(new List<Vector3>());
                _winds.Add(new List<Vector2>());
            }
            _soups[index].Add(a); _soups[index].Add(b); _soups[index].Add(c);
            _winds[index].Add(Wind(a)); _winds[index].Add(Wind(b)); _winds[index].Add(Wind(c));
        }

        private Vector2 Wind(Vector3 p) =>
            WindHeight == 0f ? Vector2.zero : new Vector2(WindPhase, Mathf.Clamp01((p.y - WindRoot) / WindHeight));
    }
}
