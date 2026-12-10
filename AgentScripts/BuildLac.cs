// Constructeur de la scène « Lac ». Exécuté via :
//   unity command script run --file AgentScripts/BuildLac.cs --entry BuildLac.All --timeout 300
// Hors de Assets/ : ce fichier n'est pas compilé dans le jeu. Relance-le pour régénérer toute la scène.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BuildLac
{
    const string Root = "Assets/_Project";
    const string MatDir = Root + "/Materials";
    const string TexDir = Root + "/Textures";
    const string MeshDir = Root + "/Meshes";
    const string TerrainDir = Root + "/Terrain";
    const string SettingsDir = Root + "/Settings";
    const string ScenePath = "Assets/Scenes/Lac.unity";

    // ---------------------------------------------------------------- monde
    const float WorldHalf = 100f;          // terrain de 200 m × 200 m centré sur l'origine
    const float TerrainBaseY = -10f;
    const float TerrainHeight = 40f;
    const float LakeRadius = 26f;
    const float PathFactor = 1.36f;        // rayon du chemin = rayon du lac × facteur
    const float PathHalfWidth = 1.4f;
    static readonly Vector3 SunEuler = new Vector3(38f, -40f, 0f);

    static float LakeR(float ang) =>
        LakeRadius * (1f + 0.12f * Mathf.Sin(3f * ang + 0.5f) + 0.07f * Mathf.Sin(5f * ang + 1.3f) + 0.04f * Mathf.Sin(7f * ang + 4f));

    static float PathR(float ang) => LakeR(ang) * PathFactor;
    static float PathHeight(float ang) => 0.55f + 0.25f * Mathf.Sin(2f * ang + 1f) + 0.12f * Mathf.Sin(3f * ang + 2.2f);

    static float Smooth(float a, float b, float t)
    {
        t = Mathf.Clamp01((t - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    static float Noise(float x, float z, float f, float seed = 0f) => Mathf.PerlinNoise(x * f + 100f + seed, z * f + 200f + seed * 0.7f);

    /// <summary>Hauteur monde du relief (l'eau est à y = 0).</summary>
    public static float Height(float x, float z)
    {
        float ang = Mathf.Atan2(z, x);
        float d = Mathf.Sqrt(x * x + z * z);
        float t = d / LakeR(ang);

        // cuvette du lac, rive douce
        float bowl = Mathf.Lerp(-2.8f, 0.45f, Smooth(0.45f, 1.12f, t));
        // prairie ondulée
        float meadow = (Noise(x, z, 0.035f) - 0.5f) * 2.6f + (Noise(x, z, 0.11f, 5f) - 0.5f) * 0.5f;
        float h = bowl + meadow * Smooth(1.05f, 1.7f, t) + 0.9f * Smooth(1.2f, 2.2f, t);
        // collines sur le pourtour
        float e = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
        h += (11f + 8f * Noise(x, z, 0.02f, 9f)) * Smooth(66f, 97f, e);
        h += 6f * Smooth(45f, 90f, d) * Noise(x, z, 0.03f, 3f);

        // chemin aplani
        float pd = Mathf.Abs(d - PathR(ang));
        float w = 1f - Smooth(PathHalfWidth + 0.3f, PathHalfWidth + 3.5f, pd);
        h = Mathf.Lerp(h, PathHeight(ang), w);
        return h;
    }

    static float PathDistance(float x, float z)
    {
        float ang = Mathf.Atan2(z, x);
        return Mathf.Abs(Mathf.Sqrt(x * x + z * z) - PathR(ang));
    }

    // ---------------------------------------------------------------- palette
    // Une seule texture de couleurs unies : tous les décors partagent 2 matériaux (peu d'appels de rendu).
    const int PalCols = 8, PalRows = 4, PalCell = 8;
    static readonly string[] PaletteHex =
    {
        "#7CC84A", "#5DAE3B", "#3E8A2E", "#2F6E2A", "#8BD45A", "#2E6B3F", "#7A5230", "#5A3B22", // 0-7  herbes, feuillages, troncs
        "#9A9AA0", "#75767E", "#E63946", "#FF7EB6", "#D6336C", "#FFD23F", "#FAF7F0", "#9B5DE5", // 8-15 rochers, fleurs
        "#FF8C42", "#4CC9F0", "#F4A300", "#FFB7D5", "#FFD6E8", "#4F9D46", "#8A9A4B", "#6B4423", // 16-23 fleurs, cerisier, nénuphar, roseaux
        "#B9854F", "#8A5A33", "#4C9A3A", "#B497E8", "#FFFFFF", "#FFF1C9", "#3B7D3A", "#A7D86C", // 24-31 bois, tige, lavande, nuage
    };
    enum C
    {
        GrassL = 0, GrassM, GrassD, LeafD, LeafL, Pine, Trunk, BarkD,
        Rock, RockD, Red, Pink, Rose, Yellow, White, Purple,
        Orange, Blue, Center, Cherry, CherryL, Lily, Reed, Cattail,
        Wood, WoodD, Stem, Lavender, Cloud, Cream, LeafM, Lime
    }

    static Vector2 PalUV(C c)
    {
        int i = (int)c;
        int col = i % PalCols, row = i / PalCols;
        return new Vector2((col + 0.5f) / PalCols, 1f - (row + 0.5f) / PalRows);
    }

    // ---------------------------------------------------------------- maillage
    class MB
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int>[] sub;
        public Matrix4x4 m = Matrix4x4.identity;
        public MB(int subCount) { sub = new List<int>[subCount]; for (int i = 0; i < subCount; i++) sub[i] = new List<int>(); }
        public int Count => v.Count;

        public void Tri(Vector3 a, Vector3 b, Vector3 c, C col, int s = 0)
        {
            int i = v.Count;
            v.Add(m.MultiplyPoint3x4(a)); v.Add(m.MultiplyPoint3x4(b)); v.Add(m.MultiplyPoint3x4(c));
            var u = PalUV(col); uv.Add(u); uv.Add(u); uv.Add(u);
            sub[s].Add(i); sub[s].Add(i + 1); sub[s].Add(i + 2);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, C col, int s = 0) { Tri(a, b, c, col, s); Tri(a, c, d, col, s); }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = sub.Length;
            for (int i = 0; i < sub.Length; i++) mesh.SetTriangles(sub[i], i);
            mesh.RecalculateNormals();   // sommets non partagés → facettes low-poly
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    // icosphère low-poly déformée
    static readonly Vector3[] IcoV, Ico0V;
    static readonly int[] IcoT, Ico0T;
    static BuildLac()
    {
        float p = (1f + Mathf.Sqrt(5f)) / 2f;
        var verts = new List<Vector3>
        {
            new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0),
            new Vector3(0, -1, p), new Vector3(0, 1, p), new Vector3(0, -1, -p), new Vector3(0, 1, -p),
            new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1),
        };
        int[] tris =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
        };
        Ico0V = verts.ConvertAll(x => x.normalized).ToArray();
        Ico0T = (int[])tris.Clone();
        // une subdivision
        var cache = new Dictionary<long, int>();
        int Mid(int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int idx)) return idx;
            verts.Add((verts[a] + verts[b]) * 0.5f);
            cache[key] = verts.Count - 1;
            return verts.Count - 1;
        }
        var nt = new List<int>();
        for (int i = 0; i < tris.Length; i += 3)
        {
            int a = tris[i], b = tris[i + 1], c = tris[i + 2];
            int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
            nt.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
        }
        IcoV = verts.ConvertAll(x => x.normalized).ToArray();
        IcoT = nt.ToArray();
    }

    static void Blob(MB mb, Vector3 center, Vector3 scale, C col, System.Random rnd, float jitter = 0.18f, int s = 0, C? col2 = null, bool low = false)
    {
        var V = low ? Ico0V : IcoV;
        var T = low ? Ico0T : IcoT;
        var pts = new Vector3[V.Length];
        for (int i = 0; i < V.Length; i++)
        {
            float k = 1f + ((float)rnd.NextDouble() - 0.5f) * 2f * jitter;
            pts[i] = center + Vector3.Scale(V[i] * k, scale);
        }
        for (int i = 0; i < T.Length; i += 3)
        {
            C c = col2.HasValue && rnd.NextDouble() < 0.35 ? col2.Value : col;
            mb.Tri(pts[T[i]], pts[T[i + 1]], pts[T[i + 2]], c, s);
        }
    }

    static void Prism(MB mb, Vector3 a, Vector3 b, float r0, float r1, int sides, C col, int s = 0, bool capTop = false)
    {
        Vector3 axis = (b - a).normalized;
        Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        Vector3 w = Vector3.Cross(axis, u);
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
            Vector3 d0 = u * Mathf.Cos(a0) + w * Mathf.Sin(a0), d1 = u * Mathf.Cos(a1) + w * Mathf.Sin(a1);
            mb.Quad(a + d0 * r0, b + d0 * r1, b + d1 * r1, a + d1 * r0, col, s);
            if (capTop && r1 > 0f) mb.Tri(b, b + d1 * r1, b + d0 * r1, col, s);
        }
    }

    static void Box(MB mb, Vector3 c, Vector3 size, C col, int s = 0)
    {
        Vector3 h = size * 0.5f;
        Vector3 P(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
        mb.Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), col, s);     // haut
        mb.Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), col, s); // bas
        mb.Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), col, s);     // +z
        mb.Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), col, s); // -z
        mb.Quad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), col, s);     // +x
        mb.Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), col, s); // -x
    }

    // ---------------------------------------------------------------- éléments
    static void RoundTree(MB mb, Vector3 p, System.Random rnd, bool cherry)
    {
        float h = 3.2f + (float)rnd.NextDouble() * 1.8f;
        float s = 0.85f + (float)rnd.NextDouble() * 0.5f;
        Prism(mb, p + Vector3.down * 0.3f, p + Vector3.up * h, 0.28f * s, 0.16f * s, 6, C.Trunk);
        // branche
        Vector3 bdir = new Vector3((float)rnd.NextDouble() - 0.5f, 0.8f, (float)rnd.NextDouble() - 0.5f).normalized;
        Prism(mb, p + Vector3.up * h * 0.6f, p + Vector3.up * h * 0.6f + bdir * 1.4f * s, 0.11f * s, 0.06f * s, 5, C.Trunk);
        int blobs = 3 + rnd.Next(3);
        C main = cherry ? C.Cherry : (rnd.NextDouble() < 0.5 ? C.LeafM : C.GrassM);
        C alt = cherry ? C.CherryL : (rnd.NextDouble() < 0.5 ? C.LeafL : C.LeafD);
        Blob(mb, p + Vector3.up * (h + 0.6f * s), new Vector3(2.1f, 1.7f, 2.1f) * s, main, rnd, 0.2f, 0, alt);
        for (int i = 0; i < blobs; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (1.2f + (float)rnd.NextDouble() * 0.6f) * s;
            o.y = h - 0.2f + (float)rnd.NextDouble() * 1.4f * s;
            float r = (1.1f + (float)rnd.NextDouble() * 0.6f) * s;
            Blob(mb, p + o, new Vector3(r, r * 0.85f, r), main, rnd, 0.22f, 0, alt);
        }
    }

    static void PineTree(MB mb, Vector3 p, System.Random rnd)
    {
        float s = 0.85f + (float)rnd.NextDouble() * 0.6f;
        float h = 6.5f * s;
        Prism(mb, p + Vector3.down * 0.3f, p + Vector3.up * h * 0.35f, 0.3f * s, 0.22f * s, 6, C.BarkD);
        int tiers = 4;
        for (int i = 0; i < tiers; i++)
        {
            float y0 = h * (0.22f + i * 0.17f);
            float r = (2.0f - i * 0.38f) * s;
            Prism(mb, p + Vector3.up * y0, p + Vector3.up * (y0 + h * 0.32f), r, 0f, 8, i % 2 == 0 ? C.Pine : C.LeafD);
            Prism(mb, p + Vector3.up * y0, p + Vector3.up * (y0 - 0.01f), 0.01f, r, 8, C.Pine); // dessous
        }
    }

    static void Bush(MB mb, Vector3 p, System.Random rnd, bool roses)
    {
        float s = 0.7f + (float)rnd.NextDouble() * 0.6f;
        int n = 2 + rnd.Next(2);
        var centers = new List<Vector3>();
        for (int i = 0; i < n; i++)
        {
            Vector3 o = new Vector3((float)rnd.NextDouble() - 0.5f, 0f, (float)rnd.NextDouble() - 0.5f) * 1.1f * s;
            float r = (0.6f + (float)rnd.NextDouble() * 0.35f) * s;
            Vector3 c = p + o + Vector3.up * r * 0.7f;
            centers.Add(c);
            Blob(mb, c, new Vector3(r, r * 0.8f, r), roses ? C.LeafD : C.GrassM, rnd, 0.2f, 0, roses ? C.LeafM : C.GrassD);
        }
        if (!roses) return;
        C[] cols = { C.Red, C.Pink, C.Rose, C.White, C.Yellow };
        C col = cols[rnd.Next(cols.Length)];
        int flowers = 8 + rnd.Next(8);
        for (int i = 0; i < flowers; i++)
        {
            Vector3 c = centers[rnd.Next(centers.Count)];
            Vector3 dir = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() * 0.9f + 0.1f, (float)rnd.NextDouble() - 0.5f).normalized;
            float r = 0.62f * s;
            Blob(mb, c + dir * r, Vector3.one * 0.13f, col, rnd, 0.15f, 0, col == C.Red ? C.Rose : (C?)null, true);
        }
    }

    static void Rock(MB mb, Vector3 p, System.Random rnd, float size)
    {
        var sc = new Vector3(1f + (float)rnd.NextDouble() * 0.5f, 0.55f + (float)rnd.NextDouble() * 0.3f, 0.9f + (float)rnd.NextDouble() * 0.5f) * size;
        Blob(mb, p + Vector3.up * sc.y * 0.35f, sc, C.Rock, rnd, 0.22f, 0, C.RockD, size < 0.8f);
    }

    // sous-maillage 1 = matériau double face (feuilles fines)
    static void Flower(MB mb, Vector3 p, System.Random rnd, C petal)
    {
        float h = 0.3f + (float)rnd.NextDouble() * 0.35f;
        float lean = ((float)rnd.NextDouble() - 0.5f) * 0.12f;
        Vector3 top = p + new Vector3(lean, h, lean * 0.5f);
        Vector3 side = new Vector3(0.015f, 0f, 0f);
        mb.Tri(p - side, top, p + side, C.Stem, 1);
        // feuille
        float la = (float)rnd.NextDouble() * Mathf.PI * 2f;
        Vector3 ld = new Vector3(Mathf.Cos(la), 0.6f, Mathf.Sin(la)) * 0.12f;
        mb.Tri(p + Vector3.up * 0.05f, p + Vector3.up * 0.08f + ld + Vector3.Cross(ld, Vector3.up) * 0.3f, p + Vector3.up * 0.12f, C.Stem, 1);

        int petals = 5 + rnd.Next(2);
        float pr = 0.11f + (float)rnd.NextDouble() * 0.07f;
        float rot = (float)rnd.NextDouble() * Mathf.PI * 2f;
        for (int i = 0; i < petals; i++)
        {
            float a0 = rot + i * Mathf.PI * 2f / petals;
            float a1 = a0 + Mathf.PI * 2f / petals * 0.9f;
            float am = (a0 + a1) * 0.5f;
            Vector3 e0 = new Vector3(Mathf.Cos(a0), 0.25f, Mathf.Sin(a0)) * pr * 0.55f;
            Vector3 e1 = new Vector3(Mathf.Cos(a1), 0.25f, Mathf.Sin(a1)) * pr * 0.55f;
            Vector3 tip = new Vector3(Mathf.Cos(am), 0.35f, Mathf.Sin(am)) * pr;
            mb.Tri(top, top + e1, top + tip, petal, 1);
            mb.Tri(top, top + tip, top + e0, petal, 1);
        }
        C center = petal == C.Yellow || petal == C.Orange ? C.BarkD : C.Center;
        float cr = pr * 0.28f;
        mb.Tri(top + new Vector3(-cr, 0.02f, -cr), top + new Vector3(0f, 0.045f, cr), top + new Vector3(cr, 0.02f, -cr), center, 1);
    }

    static void Lavender(MB mb, Vector3 p, System.Random rnd)
    {
        int stems = 4 + rnd.Next(4);
        for (int i = 0; i < stems; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            Vector3 top = p + new Vector3(Mathf.Cos(a) * 0.12f, 0.45f + (float)rnd.NextDouble() * 0.2f, Mathf.Sin(a) * 0.12f);
            mb.Tri(p - new Vector3(0.01f, 0, 0), top, p + new Vector3(0.01f, 0, 0), C.LeafM, 1);
            for (int k = 0; k < 4; k++)
            {
                Vector3 c = Vector3.Lerp(p, top, 0.68f + k * 0.09f);
                float r = 0.03f;
                mb.Tri(c + new Vector3(-r, 0, 0), c + new Vector3(0, r * 1.8f, 0), c + new Vector3(r, 0, 0), k % 2 == 0 ? C.Purple : C.Lavender, 1);
                mb.Tri(c + new Vector3(0, 0, -r), c + new Vector3(0, r * 1.8f, 0), c + new Vector3(0, 0, r), C.Lavender, 1);
            }
        }
    }

    static void GrassTuft(MB mb, Vector3 p, System.Random rnd, float scale = 1f)
    {
        int blades = 4 + rnd.Next(4);
        C[] cols = { C.GrassL, C.GrassM, C.Lime, C.LeafM, C.GrassD };
        for (int i = 0; i < blades; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 b = p + dir * 0.08f * (float)rnd.NextDouble();
            float h = (0.25f + (float)rnd.NextDouble() * 0.3f) * scale;
            Vector3 tip = b + Vector3.up * h + dir * h * 0.35f;
            Vector3 side = Vector3.Cross(dir, Vector3.up) * 0.035f * scale;
            mb.Tri(b - side, tip, b + side, cols[rnd.Next(cols.Length)], 1);
        }
    }

    static void Reeds(MB mb, Vector3 p, System.Random rnd)
    {
        int n = 5 + rnd.Next(6);
        for (int i = 0; i < n; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            Vector3 b = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (float)rnd.NextDouble() * 0.5f;
            float h = 1.0f + (float)rnd.NextDouble() * 0.9f;
            Vector3 lean = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.15f;
            Vector3 tip = b + Vector3.up * h + lean;
            Vector3 side = Vector3.Cross(lean.normalized, Vector3.up) * 0.03f;
            mb.Tri(b - side, tip, b + side, rnd.NextDouble() < 0.5 ? C.Reed : C.GrassM, 1);
            if (rnd.NextDouble() < 0.45)
                Prism(mb, Vector3.Lerp(b, tip, 0.72f), Vector3.Lerp(b, tip, 0.88f), 0.045f, 0.045f, 5, C.Cattail, 0, true);
        }
    }

    static void LilyPad(MB mb, Vector3 p, System.Random rnd)
    {
        float r = 0.35f + (float)rnd.NextDouble() * 0.35f;
        float rot = (float)rnd.NextDouble() * Mathf.PI * 2f;
        int seg = 10;
        for (int i = 1; i < seg; i++) // un segment manquant = l'encoche
        {
            float a0 = rot + i * Mathf.PI * 2f / seg, a1 = rot + (i + 1) * Mathf.PI * 2f / seg;
            mb.Tri(p, p + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * r, p + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * r, i % 3 == 0 ? C.GrassD : C.Lily, 0);
        }
        if (rnd.NextDouble() < 0.3)
        {
            Vector3 c = p + Vector3.up * 0.02f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                mb.Tri(c + d * 0.04f, c + d * 0.16f + Vector3.up * 0.14f + Vector3.Cross(d, Vector3.up) * 0.05f, c + d * 0.16f + Vector3.up * 0.14f - Vector3.Cross(d, Vector3.up) * 0.05f, i % 2 == 0 ? C.Pink : C.CherryL, 1);
            }
        }
    }

    // ---------------------------------------------------------------- textures
    static Texture2D SaveTex(Texture2D t, string name)
    {
        string path = $"{TexDir}/{name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(t, path);
        return t;
    }

    static Texture2D PaletteTexture()
    {
        var t = new Texture2D(PalCols * PalCell, PalRows * PalCell, TextureFormat.RGBA32, false) { name = "Palette", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < PaletteHex.Length; i++)
        {
            ColorUtility.TryParseHtmlString(PaletteHex[i], out var c);
            int col = i % PalCols, row = i / PalCols;
            for (int y = 0; y < PalCell; y++)
            for (int x = 0; x < PalCell; x++)
                t.SetPixel(col * PalCell + x, (PalRows - 1 - row) * PalCell + y, c);
        }
        t.Apply();
        return SaveTex(t, "Palette");
    }

    static float TileNoise(float x, float y, int size, float freq, float seed)
    {
        // bruit périodique (tuilable) par mélange des 4 coins
        float u = x / size, v = y / size;
        float n00 = Mathf.PerlinNoise(x * freq + seed, y * freq + seed);
        float n10 = Mathf.PerlinNoise((x - size) * freq + seed, y * freq + seed);
        float n01 = Mathf.PerlinNoise(x * freq + seed, (y - size) * freq + seed);
        float n11 = Mathf.PerlinNoise((x - size) * freq + seed, (y - size) * freq + seed);
        return Mathf.Lerp(Mathf.Lerp(n00, n10, u), Mathf.Lerp(n01, n11, u), v);
    }

    static Texture2D GroundTexture(string name, string hexA, string hexB, float freq, float seed, float speckle, string speckHex = null)
    {
        const int size = 128;
        ColorUtility.TryParseHtmlString(hexA, out var a);
        ColorUtility.TryParseHtmlString(hexB, out var b);
        Color sp = Color.white;
        if (speckHex != null) ColorUtility.TryParseHtmlString(speckHex, out sp);
        var rnd = new System.Random(name.GetHashCode());
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 2 };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = TileNoise(x, y, size, freq, seed) * 0.7f + TileNoise(x, y, size, freq * 3f, seed + 7f) * 0.3f;
            Color c = Color.Lerp(a, b, Mathf.Clamp01((n - 0.3f) * 2.2f));
            if (speckHex != null && rnd.NextDouble() < speckle) c = Color.Lerp(c, sp, 0.6f);
            c *= 0.94f + (float)rnd.NextDouble() * 0.12f;
            c.a = 0.08f; // l'alpha sert de lissé (smoothness) au shader de terrain : sol mat
            t.SetPixel(x, y, c);
        }
        t.Apply(true);
        return SaveTex(t, name);
    }

    static Texture2D WaterNormalTexture()
    {
        const int size = 128;
        var hgt = new float[size, size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            hgt[x, y] = TileNoise(x, y, size, 0.09f, 3f) * 0.6f + TileNoise(x, y, size, 0.25f, 11f) * 0.4f;
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "WaterNormal", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        const float strength = 3.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = hgt[(x + 1) % size, y] - hgt[(x - 1 + size) % size, y];
            float dy = hgt[x, (y + 1) % size] - hgt[x, (y - 1 + size) % size];
            var n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
            float r = n.x * 0.5f + 0.5f, g = n.y * 0.5f + 0.5f, bl = n.z * 0.5f + 0.5f;
            // x stocké en R et en A : lisible en encodage RGB comme en DXT5nm (AG)
            t.SetPixel(x, y, new Color(r, g, bl, r));
        }
        t.Apply(true);
        return SaveTex(t, "WaterNormal");
    }

    static Texture2D RayTexture()
    {
        const int w = 32, h = 128;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "GodRay", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
            float side = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 2.2f);
            float len = Smooth(0f, 0.25f, v) * (1f - Smooth(0.45f, 1f, v));
            t.SetPixel(x, y, new Color(1f, 1f, 1f, side * len));
        }
        t.Apply();
        return SaveTex(t, "GodRay");
    }

    // ---------------------------------------------------------------- matériaux
    static Material Mat(string name, Shader shader)
    {
        string path = $"{MatDir}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        return mat;
    }

    static Material LitMat(string name, Color color, Texture tex, float smooth, bool doubleSided = false)
    {
        var mat = Mat(name, Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", color);
        mat.SetTexture("_BaseMap", tex);
        mat.SetFloat("_Smoothness", smooth);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_EnvironmentReflections", 0f);
        mat.SetFloat("_SpecularHighlights", 0f);
        mat.SetFloat("_Cull", doubleSided ? 0f : 2f);
        mat.doubleSidedGI = doubleSided;
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material WaterMat(Texture2D normal)
    {
        var mat = Mat("Eau", Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetFloat("_Surface", 1f);   // transparent
        mat.SetFloat("_Blend", 0f);     // alpha
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", 2f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)RenderQueue.Transparent;
        mat.SetShaderPassEnabled("DepthOnly", false);
        mat.SetShaderPassEnabled("ShadowCaster", false);
        mat.SetColor("_BaseColor", new Color(0.10f, 0.47f, 0.62f, 0.8f));
        mat.SetTexture("_BaseMap", null);
        mat.SetTextureScale("_BaseMap", new Vector2(9f, 9f));
        mat.SetTexture("_BumpMap", normal);
        mat.SetFloat("_BumpScale", 0.45f);
        mat.EnableKeyword("_NORMALMAP");
        mat.SetFloat("_Smoothness", 0.9f);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_EnvironmentReflections", 1f);
        mat.SetFloat("_SpecularHighlights", 1f);
        mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material RayMat(Texture2D tex)
    {
        var mat = Mat("RayonSoleil", Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", new Color(1f, 0.93f, 0.72f, 0.16f));
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 2f);     // additif
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.One);
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)RenderQueue.Transparent + 10;
        mat.SetShaderPassEnabled("DepthOnly", false);
        mat.SetShaderPassEnabled("ShadowCaster", false);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material SkyMat()
    {
        var sky = Mat("Ciel", Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunDisk", 2f);
        sky.SetFloat("_SunSize", 0.05f);
        sky.SetFloat("_SunSizeConvergence", 4f);
        sky.SetFloat("_AtmosphereThickness", 0.85f);
        sky.SetColor("_SkyTint", new Color(0.42f, 0.62f, 0.92f));
        sky.SetColor("_GroundColor", new Color(0.62f, 0.72f, 0.80f));
        sky.SetFloat("_Exposure", 1.3f);
        EditorUtility.SetDirty(sky);
        return sky;
    }

    // ---------------------------------------------------------------- utilitaires
    static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{child}")) AssetDatabase.CreateFolder(parent, child);
    }

    static Mesh SaveMesh(Mesh mesh)
    {
        string path = $"{MeshDir}/{mesh.name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material[] mats, ShadowCastingMode shadows, bool isStatic = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterials = mats;
        r.shadowCastingMode = shadows;
        if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        return go;
    }

    static Terrain _terrain;
    static float GroundY(float x, float z)
    {
        var td = _terrain.terrainData;
        float nx = (x + WorldHalf) / (2f * WorldHalf), nz = (z + WorldHalf) / (2f * WorldHalf);
        return td.GetInterpolatedHeight(nx, nz) + TerrainBaseY;
    }
    static float Steepness(float x, float z)
    {
        var td = _terrain.terrainData;
        return td.GetSteepness((x + WorldHalf) / (2f * WorldHalf), (z + WorldHalf) / (2f * WorldHalf));
    }

    // ---------------------------------------------------------------- entrée
    public static string All()
    {
        EnsureFolder("Assets", "_Project");
        EnsureFolder(Root, "Materials");
        EnsureFolder(Root, "Textures");
        EnsureFolder(Root, "Meshes");
        EnsureFolder(Root, "Terrain");
        EnsureFolder(Root, "Settings");
        EnsureFolder("Assets", "Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // matériaux
        var palette = PaletteTexture();
        var matPal = LitMat("Palette", Color.white, palette, 0.12f);
        var matPal2 = LitMat("PaletteDoubleFace", Color.white, palette, 0.08f, true);
        var matWater = WaterMat(WaterNormalTexture());
        var matRay = RayMat(RayTexture());
        var matCloud = LitMat("Nuage", Color.white, palette, 0.0f);
        matCloud.SetColor("_EmissionColor", new Color(0.55f, 0.58f, 0.62f));
        matCloud.EnableKeyword("_EMISSION");
        matCloud.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        var matSky = SkyMat();

        // lumière & ambiance
        var sunGo = new GameObject("Soleil");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.94f, 0.82f);
        sun.intensity = 1.35f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sunGo.transform.rotation = Quaternion.Euler(SunEuler);
        Vector3 toSun = -sunGo.transform.forward;

        RenderSettings.skybox = matSky;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.88f);
        RenderSettings.ambientEquatorColor = new Color(0.58f, 0.66f, 0.58f);
        RenderSettings.ambientGroundColor = new Color(0.32f, 0.36f, 0.26f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.74f, 0.84f, 0.93f);
        RenderSettings.fogStartDistance = 70f;
        RenderSettings.fogEndDistance = 420f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

        BuildTerrain();
        BuildWater(matWater);
        var colliders = new GameObject("Collisions").transform;
        BuildVegetation(matPal, matPal2, colliders);
        BuildJetty(matPal, colliders);
        BuildBarriers(colliders);
        BuildClouds(matCloud);
        BuildGodRays(matRay, toSun);
        var player = BuildPlayer(matPal);
        BuildCamera(player);
        BuildVolume();
        new GameObject("Commandes tactiles").AddComponent<TouchInput>();
        ConfigurePipeline();

        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
        foreach (var s in EditorBuildSettings.scenes) if (s.path != ScenePath) list.Add(s);
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        return "OK " + _stats;
    }

    static string _stats = "";

    // ---------------------------------------------------------------- terrain
    static void BuildTerrain()
    {
        const int res = 513;
        string tdPath = $"{TerrainDir}/Lac_TerrainData.asset";
        if (AssetDatabase.LoadAssetAtPath<TerrainData>(tdPath) != null) AssetDatabase.DeleteAsset(tdPath);
        var td = new TerrainData { heightmapResolution = res };
        td.size = new Vector3(2f * WorldHalf, TerrainHeight, 2f * WorldHalf);
        var h = new float[res, res];
        for (int iz = 0; iz < res; iz++)
        for (int ix = 0; ix < res; ix++)
        {
            float x = -WorldHalf + 2f * WorldHalf * ix / (res - 1);
            float z = -WorldHalf + 2f * WorldHalf * iz / (res - 1);
            h[iz, ix] = Mathf.Clamp01((Height(x, z) - TerrainBaseY) / TerrainHeight);
        }
        td.SetHeights(0, 0, h);
        AssetDatabase.CreateAsset(td, tdPath); // avant les couches, sinon les alphamaps ne sont pas sauvées

        // couches de texture
        TerrainLayer Layer(string name, Texture2D tex, float tile)
        {
            string path = $"{TerrainDir}/{name}.terrainlayer";
            if (AssetDatabase.LoadAssetAtPath<TerrainLayer>(path) != null) AssetDatabase.DeleteAsset(path);
            var l = new TerrainLayer { name = name, diffuseTexture = tex, tileSize = new Vector2(tile, tile), smoothness = 0f, metallic = 0f };
            AssetDatabase.CreateAsset(l, path);
            return l;
        }
        var lGrass = Layer("Herbe", GroundTexture("T_Herbe", "#4E9A2F", "#7CC243", 0.06f, 1f, 0.05f, "#A6D86A"), 6f);
        var lMoss = Layer("HerbeFoncee", GroundTexture("T_HerbeFoncee", "#2F6B26", "#4F8D34", 0.07f, 4f, 0.04f, "#6C4A2A"), 7f);
        var lPath = Layer("Chemin", GroundTexture("T_Chemin", "#B08D5E", "#CDAE7E", 0.09f, 8f, 0.08f, "#8C7A66"), 3f);
        var lSand = Layer("Sable", GroundTexture("T_Sable", "#BFA77A", "#D9C496", 0.08f, 12f, 0.05f, "#9C8A66"), 4f);
        td.terrainLayers = new[] { lGrass, lMoss, lPath, lSand };

        const int ares = 512;
        td.alphamapResolution = ares;
        var alpha = new float[ares, ares, 4];
        for (int iz = 0; iz < ares; iz++)
        for (int ix = 0; ix < ares; ix++)
        {
            float x = -WorldHalf + 2f * WorldHalf * (ix + 0.5f) / ares;
            float z = -WorldHalf + 2f * WorldHalf * (iz + 0.5f) / ares;
            float y = Height(x, z);
            float pd = PathDistance(x, z) + (Noise(x, z, 0.6f, 2f) - 0.5f) * 0.6f;
            float path = 1f - Smooth(PathHalfWidth - 0.2f, PathHalfWidth + 0.5f, pd);
            float sand = 1f - Smooth(0.15f, 0.6f, y + (Noise(x, z, 0.4f, 6f) - 0.5f) * 0.4f);
            float moss = Smooth(0.45f, 0.75f, Noise(x, z, 0.045f, 13f)) + Smooth(55f, 85f, Mathf.Sqrt(x * x + z * z)) * 0.6f;
            moss = Mathf.Clamp01(moss);
            float grass = 1f;
            // composition
            float wPath = path;
            float wSand = sand * (1f - wPath);
            float rest = 1f - wPath - wSand;
            float wMoss = rest * moss;
            float wGrass = rest * (1f - moss) * grass;
            alpha[iz, ix, 0] = wGrass;
            alpha[iz, ix, 1] = wMoss;
            alpha[iz, ix, 2] = wPath;
            alpha[iz, ix, 3] = wSand;
        }
        td.SetAlphamaps(0, 0, alpha);
        EditorUtility.SetDirty(td);

        var go = Terrain.CreateTerrainGameObject(td);
        go.name = "Terrain";
        go.transform.position = new Vector3(-WorldHalf, TerrainBaseY, -WorldHalf);
        _terrain = go.GetComponent<Terrain>();
        string tmPath = $"{MatDir}/Terrain.mat";
        var tmat = AssetDatabase.LoadAssetAtPath<Material>(tmPath);
        if (tmat == null) { tmat = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")); AssetDatabase.CreateAsset(tmat, tmPath); }
        _terrain.materialTemplate = tmat;
        _terrain.heightmapPixelError = 4f;
        _terrain.basemapDistance = 250f;
        _terrain.drawInstanced = false;
        _terrain.shadowCastingMode = ShadowCastingMode.On;
        _terrain.Flush();
    }

    static void BuildWater(Material mat)
    {
        // disque d'eau un peu plus grand que le lac
        var mb = new MB(1);
        const int seg = 96;
        float r = LakeRadius * 1.45f;
        var mesh = new Mesh { name = "Eau" };
        var verts = new List<Vector3> { Vector3.zero };
        var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
        var tris = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            float rr = Mathf.Max(LakeR(a) * 1.25f, 1f);
            var p = new Vector3(Mathf.Cos(a) * rr, 0f, Mathf.Sin(a) * rr);
            verts.Add(p);
            uvs.Add(new Vector2(p.x / (2f * r) + 0.5f, p.z / (2f * r) + 0.5f));
            if (i > 0) { tris.Add(0); tris.Add(i + 1); tris.Add(i); }
        }
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        SaveMesh(mesh);
        var go = MeshObject("Lac", null, mesh, new[] { mat }, ShadowCastingMode.Off, false);
        go.GetComponent<MeshRenderer>().receiveShadows = true;
        go.AddComponent<WaterSurface>();
    }

    // ---------------------------------------------------------------- végétation
    const int ChunkCount = 8; // 8 × 8 blocs de 25 m

    static void BuildVegetation(Material pal, Material pal2, Transform colliders)
    {
        var rnd = new System.Random(1234);
        float chunk = 2f * WorldHalf / ChunkCount;
        var big = new MB[ChunkCount, ChunkCount];
        var small = new MB[ChunkCount, ChunkCount];
        for (int i = 0; i < ChunkCount; i++)
        for (int j = 0; j < ChunkCount; j++) { big[i, j] = new MB(2); small[i, j] = new MB(2); }
        MB Big(Vector3 p) => big[Mathf.Clamp((int)((p.x + WorldHalf) / chunk), 0, ChunkCount - 1), Mathf.Clamp((int)((p.z + WorldHalf) / chunk), 0, ChunkCount - 1)];
        MB Small(Vector3 p) => small[Mathf.Clamp((int)((p.x + WorldHalf) / chunk), 0, ChunkCount - 1), Mathf.Clamp((int)((p.z + WorldHalf) / chunk), 0, ChunkCount - 1)];

        var occupied = new List<Vector4>(); // x, z, rayon
        bool Free(float x, float z, float r)
        {
            foreach (var o in occupied)
            {
                float dx = o.x - x, dz = o.y - z, rr = o.z + r;
                if (dx * dx + dz * dz < rr * rr) return false;
            }
            return true;
        }
        Vector3 RandPoint(float minD, float maxD)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float d = Mathf.Sqrt(Mathf.Lerp(minD * minD, maxD * maxD, (float)rnd.NextDouble()));
            return new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
        }
        void Capsule(Vector3 p, float r, float h)
        {
            var go = new GameObject("C");
            go.transform.SetParent(colliders, false);
            go.transform.position = p + Vector3.up * h * 0.5f;
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = r; c.height = h;
            go.isStatic = true;
        }

        int trees = 0, bushes = 0, rocks = 0, flowers = 0, tufts = 0;

        // --- arbres : forêt sur le pourtour + bosquets dans la prairie
        for (int n = 0; n < 2600 && trees < 230; n++)
        {
            Vector3 p = new Vector3(((float)rnd.NextDouble() * 2f - 1f) * 94f, 0f, ((float)rnd.NextDouble() * 2f - 1f) * 94f);
            float d = new Vector2(p.x, p.z).magnitude;
            float t = d / LakeR(Mathf.Atan2(p.z, p.x));
            if (t < 1.12f || PathDistance(p.x, p.z) < PathHalfWidth + 2.2f) continue;
            float density = Smooth(40f, 75f, d) * 0.9f + Smooth(0.45f, 0.7f, Noise(p.x, p.z, 0.05f, 21f)) * 0.7f;
            if (rnd.NextDouble() > density) continue;
            if (Steepness(p.x, p.z) > 32f) continue;
            if (!Free(p.x, p.z, 3.2f)) continue;
            p.y = GroundY(p.x, p.z);
            double kind = rnd.NextDouble();
            bool pine = d > 55f ? kind < 0.55 : kind < 0.2;
            bool cherry = !pine && (d < 60f ? kind > 0.86 : kind > 0.95);
            if (pine) PineTree(Big(p), p, rnd); else RoundTree(Big(p), p, rnd, cherry);
            Capsule(p, 0.35f, 4f);
            occupied.Add(new Vector4(p.x, p.z, 2.6f, 0));
            trees++;
        }
        // quelques cerisiers en fleurs remarquables au bord du chemin
        for (int i = 0; i < 7; i++)
        {
            float a = i * Mathf.PI * 2f / 7f + 0.4f;
            float r = PathR(a) + (i % 2 == 0 ? 5.5f : -5.0f);
            var p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            if (Height(p.x, p.z) < 0.3f) { r = PathR(a) + 5.5f; p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); }
            if (!Free(p.x, p.z, 2.5f)) continue;
            p.y = GroundY(p.x, p.z);
            RoundTree(Big(p), p, rnd, true);
            Capsule(p, 0.35f, 4f);
            occupied.Add(new Vector4(p.x, p.z, 2.6f, 0));
            trees++;
        }

        // --- buissons (dont rosiers le long du chemin)
        for (int n = 0; n < 4000 && bushes < 260; n++)
        {
            Vector3 p = RandPoint(LakeRadius * 1.0f, 92f);
            float y = Height(p.x, p.z);
            if (y < 0.35f) continue;
            float pd = PathDistance(p.x, p.z);
            if (pd < PathHalfWidth + 0.9f) continue;
            bool nearPath = pd < PathHalfWidth + 4f;
            if (!nearPath && rnd.NextDouble() < 0.55) continue;
            if (Steepness(p.x, p.z) > 30f || !Free(p.x, p.z, 1.1f)) continue;
            p.y = GroundY(p.x, p.z);
            bool roses = nearPath ? rnd.NextDouble() < 0.6 : rnd.NextDouble() < 0.2;
            Bush(Big(p), p, rnd, roses);
            if (roses) Capsule(p, 0.6f, 1.2f);
            occupied.Add(new Vector4(p.x, p.z, 1.0f, 0));
            bushes++;
        }

        // --- rochers (rive + prairie)
        for (int n = 0; n < 1500 && rocks < 70; n++)
        {
            bool shore = rnd.NextDouble() < 0.5;
            Vector3 p;
            if (shore)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float r = LakeR(a) * (0.92f + (float)rnd.NextDouble() * 0.2f);
                p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            }
            else p = RandPoint(LakeRadius * 1.2f, 90f);
            if (PathDistance(p.x, p.z) < PathHalfWidth + 1.2f || !Free(p.x, p.z, 1.2f)) continue;
            p.y = GroundY(p.x, p.z) - 0.1f;
            float size = 0.4f + (float)rnd.NextDouble() * (shore ? 0.9f : 1.4f);
            Rock(Big(p), p, rnd, size);
            if (size > 0.7f)
            {
                var go = new GameObject("R");
                go.transform.SetParent(colliders, false);
                go.transform.position = p + Vector3.up * size * 0.2f;
                go.AddComponent<SphereCollider>().radius = size * 0.85f;
                go.isStatic = true;
            }
            occupied.Add(new Vector4(p.x, p.z, size, 0));
            rocks++;
        }

        // --- fleurs : par massifs colorés (une couleur dominante par massif)
        C[] flowerCols = { C.Red, C.Pink, C.Rose, C.Yellow, C.White, C.Purple, C.Orange, C.Blue };
        for (int patch = 0; patch < 230; patch++)
        {
            Vector3 c = RandPoint(LakeRadius * 1.05f, 80f);
            if (Height(c.x, c.z) < 0.35f) continue;
            C main = flowerCols[rnd.Next(flowerCols.Length)];
            bool lavender = rnd.NextDouble() < 0.12;
            int count = 12 + rnd.Next(30);
            float spread = 1.5f + (float)rnd.NextDouble() * 3f;
            for (int k = 0; k < count; k++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float r = spread * Mathf.Sqrt((float)rnd.NextDouble());
                var p = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (PathDistance(p.x, p.z) < PathHalfWidth + 0.15f) continue;
                if (Height(p.x, p.z) < 0.3f) continue;
                p.y = GroundY(p.x, p.z) - 0.02f;
                if (lavender) Lavender(Small(p), p, rnd);
                else Flower(Small(p), p, rnd, rnd.NextDouble() < 0.82 ? main : flowerCols[rnd.Next(flowerCols.Length)]);
                flowers++;
            }
        }
        // fleurs éparses le long du chemin
        for (int n = 0; n < 1400; n++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
            float r = PathR(a) + side * (PathHalfWidth + 0.3f + (float)rnd.NextDouble() * 2.5f);
            var p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            if (Height(p.x, p.z) < 0.3f) continue;
            p.y = GroundY(p.x, p.z) - 0.02f;
            Flower(Small(p), p, rnd, flowerCols[rnd.Next(flowerCols.Length)]);
            flowers++;
        }

        // --- touffes d'herbe
        for (int n = 0; n < 16000; n++)
        {
            Vector3 p = RandPoint(LakeRadius * 0.95f, 96f);
            float y = Height(p.x, p.z);
            if (y < 0.15f) continue;
            if (PathDistance(p.x, p.z) < PathHalfWidth - 0.1f) continue;
            if (Noise(p.x, p.z, 0.08f, 31f) < 0.35f && rnd.NextDouble() < 0.6) continue;
            p.y = GroundY(p.x, p.z) - 0.03f;
            GrassTuft(Small(p), p, rnd, 0.8f + (float)rnd.NextDouble() * 0.6f);
            tufts++;
        }

        // --- roseaux et nénuphars
        int reeds = 0, lilies = 0;
        for (int n = 0; n < 600 && reeds < 60; n++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float r = LakeR(a) * (0.86f + (float)rnd.NextDouble() * 0.16f);
            var p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            float y = Height(p.x, p.z);
            if (y > 0.25f || y < -0.9f) continue;
            if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, JettyAngle * Mathf.Rad2Deg)) < 8f) continue;
            p.y = GroundY(p.x, p.z);
            Reeds(Small(p), p, rnd);
            reeds++;
        }
        for (int n = 0; n < 400 && lilies < 70; n++)
        {
            var c = RandPoint(4f, LakeRadius * 0.8f);
            if (Height(c.x, c.z) > -0.6f) continue;
            int k = 2 + rnd.Next(5);
            for (int i = 0; i < k; i++)
            {
                var p = c + new Vector3(((float)rnd.NextDouble() - 0.5f) * 2.5f, 0.03f, ((float)rnd.NextDouble() - 0.5f) * 2.5f);
                LilyPad(Small(p), p, rnd);
                lilies++;
            }
        }

        // --- assemblage par blocs
        var vegRoot = new GameObject("Vegetation").transform;
        int meshes = 0;
        long verts = 0;
        for (int i = 0; i < ChunkCount; i++)
        for (int j = 0; j < ChunkCount; j++)
        {
            if (big[i, j].Count > 0)
            {
                var m = SaveMesh(big[i, j].ToMesh($"Decor_{i}_{j}"));
                MeshObject(m.name, vegRoot, m, new[] { pal, pal2 }, ShadowCastingMode.On);
                meshes++; verts += m.vertexCount;
            }
            if (small[i, j].Count > 0)
            {
                var m = SaveMesh(small[i, j].ToMesh($"Fleurs_{i}_{j}"));
                var go = MeshObject(m.name, vegRoot, m, new[] { pal, pal2 }, ShadowCastingMode.Off);
                meshes++; verts += m.vertexCount;
            }
        }
        _stats = $"arbres={trees} buissons={bushes} rochers={rocks} fleurs={flowers} herbe={tufts} roseaux={reeds} nenuphars={lilies} maillages={meshes} sommets={verts}";
    }

    // ---------------------------------------------------------------- ponton
    const float JettyAngle = -2.2f; // radians

    static void BuildJetty(Material pal, Transform colliders)
    {
        float a = JettyAngle;
        Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));    // vers l'extérieur
        float start = PathR(a) - PathHalfWidth;                         // part du bord du chemin
        float end = LakeR(a) * 0.62f;                                    // s'avance dans le lac
        float deckY = 0.5f;
        float len = start - end;
        Vector3 mid = dir * (start + end) * 0.5f;
        var root = new GameObject("Ponton").transform;
        root.position = new Vector3(mid.x, 0f, mid.z);
        root.rotation = Quaternion.LookRotation(-dir, Vector3.up);       // +z local vers le centre du lac

        var mb = new MB(1);
        const float width = 2.2f;
        int planks = Mathf.CeilToInt(len / 0.32f);
        var rnd = new System.Random(5);
        for (int i = 0; i < planks; i++)
        {
            float z = -len * 0.5f + (i + 0.5f) * len / planks;
            float ground = GroundY(root.TransformPoint(0, 0, z).x, root.TransformPoint(0, 0, z).z);
            float y = Mathf.Max(deckY, ground + 0.08f);
            Box(mb, new Vector3(0f, y - 0.04f, z), new Vector3(width, 0.08f, len / planks - 0.04f), i % 3 == 0 ? C.WoodD : C.Wood);
        }
        for (int i = 0; i <= 4; i++)
        {
            float z = -len * 0.5f + i * len / 4f;
            foreach (float x in new[] { -width * 0.5f + 0.1f, width * 0.5f - 0.1f })
                Box(mb, new Vector3(x, -1.2f, z), new Vector3(0.18f, 2.6f, 0.18f), C.WoodD);
        }
        // rambarde sur la moitié avant
        foreach (float x in new[] { -width * 0.5f + 0.06f, width * 0.5f - 0.06f })
        {
            Box(mb, new Vector3(x, deckY + 0.85f, len * 0.05f), new Vector3(0.08f, 0.08f, len * 0.9f), C.Wood);
            for (int i = 0; i <= 6; i++)
                Box(mb, new Vector3(x, deckY + 0.45f, -len * 0.4f + i * len * 0.9f / 6f), new Vector3(0.1f, 0.85f, 0.1f), C.WoodD);
        }
        mb.m = Matrix4x4.identity;
        var mesh = SaveMesh(mb.ToMesh("Ponton"));
        var vis = MeshObject("Ponton_Mesh", root, mesh, new[] { pal }, ShadowCastingMode.On);
        vis.transform.localPosition = Vector3.zero;

        // collisions : plateau + rambardes + bout
        var deck = new GameObject("Ponton_Col");
        deck.transform.SetParent(root, false);
        var bc = deck.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, deckY - 0.5f, 0f);
        bc.size = new Vector3(width, 1f, len);
        foreach (float x in new[] { -width * 0.5f, width * 0.5f })
        {
            var rail = deck.AddComponent<BoxCollider>();
            rail.center = new Vector3(x, deckY + 1f, len * 0.05f);
            rail.size = new Vector3(0.15f, 2f, len * 0.9f);
        }
        var endCol = deck.AddComponent<BoxCollider>();
        endCol.center = new Vector3(0f, deckY + 1f, len * 0.5f);
        endCol.size = new Vector3(width, 2f, 0.15f);
    }

    // ---------------------------------------------------------------- barrières invisibles
    static void BuildBarriers(Transform colliders)
    {
        // rive : on ne peut pas s'enfoncer dans l'eau profonde
        const int seg = 120;
        var root = new GameObject("Rive").transform;
        root.SetParent(colliders, false);
        for (int i = 0; i < seg; i++)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / seg;
            if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, JettyAngle * Mathf.Rad2Deg)) < 3f) continue; // passage du ponton
            // rayon où le fond atteint -0.45 m
            float r = LakeR(a);
            for (float s = 1.2f; s > 0.3f; s -= 0.01f)
            {
                float rr = LakeR(a) * s;
                if (Height(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr) < -0.45f) { r = rr; break; }
            }
            float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
            float chord = 2f * r * Mathf.Sin((a1 - a0) * 0.5f) + 0.4f;
            var go = new GameObject("B");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(Mathf.Cos(a) * r, -1.2f, Mathf.Sin(a) * r);
            go.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(chord, 3f, 0.4f); // sommet à y = 0.3, sous le plateau du ponton
            go.isStatic = true;
        }
        // bords du monde
        var edge = new GameObject("Bords").transform;
        edge.SetParent(colliders, false);
        for (int i = 0; i < 4; i++)
        {
            var go = new GameObject("E");
            go.transform.SetParent(edge, false);
            var bc = go.AddComponent<BoxCollider>();
            bool x = i < 2;
            float s = i % 2 == 0 ? 1f : -1f;
            go.transform.position = x ? new Vector3(s * 92f, 10f, 0f) : new Vector3(0f, 10f, s * 92f);
            bc.size = x ? new Vector3(1f, 60f, 200f) : new Vector3(200f, 60f, 1f);
        }
    }

    // ---------------------------------------------------------------- ciel
    static void BuildClouds(Material mat)
    {
        var rnd = new System.Random(77);
        var root = new GameObject("Nuages").transform;
        for (int c = 0; c < 12; c++)
        {
            var mb = new MB(1);
            int puffs = 5 + rnd.Next(5);
            float len = 14f + (float)rnd.NextDouble() * 16f;
            for (int i = 0; i < puffs; i++)
            {
                float x = ((float)i / (puffs - 1) - 0.5f) * len;
                float r = (5f + (float)rnd.NextDouble() * 4f) * (1f - Mathf.Abs(x) / len * 0.9f);
                Blob(mb, new Vector3(x, r * 0.15f, ((float)rnd.NextDouble() - 0.5f) * 6f), new Vector3(r, r * 0.6f, r * 0.9f), C.Cloud, rnd, 0.12f, 0, C.Cream);
            }
            var mesh = SaveMesh(mb.ToMesh($"Nuage_{c}"));
            var go = MeshObject($"Nuage_{c}", root, mesh, new[] { mat }, ShadowCastingMode.Off, false);
            go.GetComponent<MeshRenderer>().receiveShadows = false;
            float a = c * Mathf.PI * 2f / 12f + (float)rnd.NextDouble() * 0.5f;
            float d = 130f + (float)rnd.NextDouble() * 120f;
            go.transform.position = new Vector3(Mathf.Cos(a) * d, 42f + (float)rnd.NextDouble() * 26f, Mathf.Sin(a) * d);
            go.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
            var drift = go.AddComponent<CloudDrift>();
            drift.wind = new Vector3(1.4f, 0f, 0.5f);
            drift.wrapRadius = 280f;
        }
    }

    static void BuildGodRays(Material mat, Vector3 toSun)
    {
        // quad unité : x ∈ [-0.5, 0.5], y ∈ [0, 1]
        var mesh = new Mesh { name = "RayonQuad" };
        mesh.SetVertices(new List<Vector3> { new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 0, 0), new Vector3(0.5f, 1, 0), new Vector3(-0.5f, 1, 0) });
        mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
        mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        SaveMesh(mesh);

        var rnd = new System.Random(99);
        var root = new GameObject("Rayons de soleil").transform;
        int placed = 0;
        for (int n = 0; n < 200 && placed < 16; n++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float d = n < 100 ? 34f + (float)rnd.NextDouble() * 30f : 5f + (float)rnd.NextDouble() * 20f;
            var p = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
            p.y = Mathf.Max(0f, GroundY(p.x, p.z)) - 0.5f;
            var go = MeshObject($"Rayon_{placed}", root, mesh, new[] { mat }, ShadowCastingMode.Off, false);
            go.GetComponent<MeshRenderer>().receiveShadows = false;
            float length = 22f + (float)rnd.NextDouble() * 14f;
            float width = 1.6f + (float)rnd.NextDouble() * 2.8f;
            go.transform.position = p;
            go.transform.localScale = new Vector3(width, length, 1f);
            go.transform.rotation = Quaternion.LookRotation(Vector3.forward, toSun);
            var ray = go.AddComponent<GodRay>();
            ray.axis = toSun;
            ray.baseAlpha = 0.12f + (float)rnd.NextDouble() * 0.1f;
            placed++;
        }
    }

    // ---------------------------------------------------------------- joueur & caméra
    static GameObject BuildPlayer(Material pal)
    {
        float a = JettyAngle + 0.35f;
        float r = PathR(a);
        var p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
        p.y = GroundY(p.x, p.z) + 0.05f;
        var go = new GameObject("Joueur");
        go.layer = 2; // Ignore Raycast : la caméra ne se cogne pas dessus
        go.transform.position = p;
        // regarde le long du chemin, vers le ponton
        Vector3 tangent = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
        go.transform.rotation = Quaternion.LookRotation(tangent, Vector3.up);
        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.7f;
        cc.radius = 0.32f;
        cc.center = new Vector3(0f, 0.85f, 0f);
        cc.stepOffset = 0.35f;
        cc.slopeLimit = 42f;
        go.AddComponent<ThirdPersonController>();

        // personnage animé (sorcière si elle est importée, sinon robot Starter Assets), sinon silhouette low-poly
        if (!SetupCharacter(go))
        {
            var mb = new MB(1);
            var rnd = new System.Random(3);
            Prism(mb, new Vector3(0f, 0.05f, 0f), new Vector3(0f, 1.0f, 0f), 0.36f, 0.24f, 10, C.Rose, 0, true);   // robe
            Prism(mb, new Vector3(0f, 1.0f, 0f), new Vector3(0f, 1.25f, 0f), 0.24f, 0.2f, 10, C.Pink, 0, true);    // buste
            Blob(mb, new Vector3(0f, 1.47f, 0f), new Vector3(0.21f, 0.23f, 0.21f), C.Cream, rnd, 0.03f);           // tête
            Blob(mb, new Vector3(0f, 1.56f, -0.04f), new Vector3(0.23f, 0.17f, 0.23f), C.BarkD, rnd, 0.05f);      // cheveux
            Blob(mb, new Vector3(0.08f, 1.5f, 0.19f), Vector3.one * 0.035f, C.BarkD, rnd, 0f);                     // yeux
            Blob(mb, new Vector3(-0.08f, 1.5f, 0.19f), Vector3.one * 0.035f, C.BarkD, rnd, 0f);
            Blob(mb, new Vector3(0.12f, 1.62f, 0.1f), Vector3.one * 0.06f, C.Red, rnd, 0.1f);                       // fleur dans les cheveux
            var mesh = SaveMesh(mb.ToMesh("Joueur"));
            var vis = MeshObject("Silhouette", go.transform, mesh, new[] { pal }, ShadowCastingMode.On, false);
            vis.layer = 2;
        }
        return go;
    }


    const string SA = "Assets/Starter Assets/Runtime/ThirdPersonController/Character";
    const string SorciereDir = "Assets/_Project/Personnages/Sorciere";

    // Installe le modèle animé sous "Joueur". Renvoie false si aucun modèle n'est disponible.
    static bool SetupCharacter(GameObject go)
    {
        var cc = go.GetComponent<CharacterController>();
        var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(SA + "/Animations/StarterAssetsThirdPerson.controller");
        string modelPath = SorciereDir + "/Sorciere.fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        bool sorciere = model != null;
        if (!sorciere) { modelPath = SA + "/Models/Armature.fbx"; model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath); }
        if (model == null || ctrl == null) return false;

        var vis = (GameObject)PrefabUtility.InstantiatePrefab(model);
        vis.name = "Personnage";
        vis.transform.SetParent(go.transform, false);
        foreach (var t in vis.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
        var anim = vis.GetComponent<Animator>();
        if (anim == null) anim = vis.AddComponent<Animator>();
        Avatar avatar = null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(modelPath)) if (o is Avatar av) avatar = av;
        anim.avatar = avatar;
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        go.GetComponent<ThirdPersonController>().animator = anim;

        if (sorciere)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SorciereDir + "/Sorciere.mat");
            var face = AssetDatabase.LoadAssetAtPath<Material>(SorciereDir + "/Sorciere_visage.mat");
            vis.AddComponent<SkirtDynamics>();
            foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = r.name.Contains("tete") && face != null ? face : mat;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
            }
            // sorcière : 1,45 m chapeau compris
            cc.height = 1.3f; cc.radius = 0.24f; cc.center = new Vector3(0f, 0.67f, 0f);
        }
        else
        {
            // matériaux copiés dans _Project (les originaux du paquet restent intacts)
            EnsureFolder(MatDir, "Personnage");
            foreach (var smr in vis.GetComponentsInChildren<Renderer>(true))
            {
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string dst = $"{MatDir}/Personnage/{mats[i].name}.mat";
                    var copy = AssetDatabase.LoadAssetAtPath<Material>(dst);
                    if (copy == null) { AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(mats[i]), dst); copy = AssetDatabase.LoadAssetAtPath<Material>(dst); }
                    mats[i] = copy;
                }
                smr.sharedMaterials = mats;
            }
            cc.height = 1.8f; cc.radius = 0.28f; cc.center = new Vector3(0f, 0.93f, 0f);
        }

        var ev = vis.AddComponent<CharacterAnimationEvents>();
        var steps = new List<AudioClip>();
        for (int i = 1; i <= 10; i++)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SA}/Sfx/Player_Footstep_{i:00}.wav");
            if (clip != null) steps.Add(clip);
        }
        ev.footsteps = steps.ToArray();
        ev.landing = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SA}/Sfx/Player_Land.wav");
        return true;
    }

    static float CameraHeight(GameObject player) =>
        player.GetComponentInChildren<Animator>() != null && player.GetComponent<CharacterController>().height < 1.5f ? 1.15f : 1.5f;

    // Remplace seulement le personnage dans la scène ouverte, sans tout régénérer.
    public static string SwapCharacter()
    {
        var go = GameObject.Find("Joueur");
        if (go == null) return "Joueur introuvable";
        for (int i = go.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(go.transform.GetChild(i).gameObject);
        if (!SetupCharacter(go)) return "aucun modèle";
        var tpc = Object.FindAnyObjectByType<ThirdPersonCamera>();
        if (tpc != null) tpc.targetOffset = new Vector3(0f, CameraHeight(go), 0f);
        EditorSceneManager.MarkSceneDirty(go.scene);
        EditorSceneManager.SaveScene(go.scene);
        return "personnage : " + go.transform.GetChild(0).name + " / " + go.GetComponentInChildren<Animator>().avatar.name;
    }

    static void BuildCamera(GameObject player)
    {
        var go = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 600f;
        cam.fieldOfView = 55f;
        go.AddComponent<AudioListener>();
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        var tpc = go.AddComponent<ThirdPersonCamera>();
        tpc.target = player.transform;
        tpc.targetOffset = new Vector3(0f, CameraHeight(player), 0f);
        tpc.pitch = 12f;
        tpc.distance = 5.5f;
        tpc.yaw = player.transform.eulerAngles.y;
        // position initiale cohérente en mode édition
        Quaternion rot = Quaternion.Euler(tpc.pitch, tpc.yaw, 0f);
        Vector3 center = player.transform.position + tpc.targetOffset;
        go.transform.SetPositionAndRotation(center + rot * Vector3.back * tpc.distance, rot);
        player.GetComponent<ThirdPersonController>().cameraTransform = go.transform;
    }

    static void BuildVolume()
    {
        string path = $"{SettingsDir}/LacVolume.asset";
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        T Add<T>() where T : VolumeComponent
        {
            var c = profile.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }
        var tm = Add<Tonemapping>();
        tm.mode.Override(TonemappingMode.Neutral);
        var bloom = Add<Bloom>();
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(0.45f);
        bloom.scatter.Override(0.65f);
        bloom.tint.Override(new Color(1f, 0.95f, 0.85f));
        var ca = Add<ColorAdjustments>();
        ca.postExposure.Override(0.1f);
        ca.contrast.Override(8f);
        ca.saturation.Override(14f);
        var vig = Add<Vignette>();
        vig.intensity.Override(0.18f);
        vig.smoothness.Override(0.5f);
        EditorUtility.SetDirty(profile);

        var go = new GameObject("Post-traitement");
        var v = go.AddComponent<Volume>();
        v.isGlobal = true;
        v.sharedProfile = profile;
    }

    static void ConfigurePipeline()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }))
        {
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (rp == null) continue;
            rp.shadowDistance = 70f;
            EditorUtility.SetDirty(rp);
        }
    }
}
