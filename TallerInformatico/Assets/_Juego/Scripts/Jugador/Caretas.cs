using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Caretas de cartón con la foto de una cara. Se recortan solas por la silueta del PNG y se curvan un poco para rodear la cabeza.
    /// Para añadir otra: su PNG cuadrado y sin fondo en Resources/Cosmeticos/Caretas/[clave].png, su foto de la tienda (menú Taller) y su línea en el catálogo, tipo Cara.
    /// </summary>
    public static class Caretas
    {
        const int Rayos = 200, Anillos = 6, Muestra = 256;
        // medidas en metros sobre la cabeza de molde, como los demás accesorios (el origen está en los pies): el ancla de la cara las ajusta a cada personaje
        const float Alto = 0.66f, Altura = 1.584f, Sale = 0.544f, Grueso = 0.007f, Curva = 0.40f;

        static readonly Dictionary<string, Texture2D> fotos = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, (Mesh malla, Material[] materiales)> hechas = new Dictionary<string, (Mesh, Material[])>();

        /// <summary>La careta, colgada de su sitio (null si no hay foto con ese nombre).</summary>
        public static GameObject Crear(string clave, Transform sitio)
        {
            if (!hechas.TryGetValue(clave, out var h) || !h.malla || !h.materiales[0])
            {
                if (!fotos.TryGetValue(clave, out var foto) || !foto) foto = Resources.Load<Texture2D>("Cosmeticos/Caretas/" + clave);
                if (!foto) return null;
                var malla = Recortar(foto);
                if (!malla) return null;
                malla.name = "Careta " + clave;
                hechas[clave] = h = (malla, new[] { Papel(foto), Paleta.De(new Color(0.66f, 0.52f, 0.36f), 0.1f) });
            }
            var go = new GameObject(clave);
            go.transform.SetParent(sitio, false);
            go.AddComponent<MeshFilter>().sharedMesh = h.malla;
            go.AddComponent<MeshRenderer>().sharedMaterials = h.materiales;
            return go;
        }

        static Material Papel(Texture2D foto)
        {
            var m = Paleta.De(Color.white, 0.16f);
            m.name = "Foto de careta"; m.mainTexture = foto;
            return m;
        }

        /// <summary>Lo opaca que es la foto en cada punto, leída con la gráfica: así vale cualquier PNG, sin tocar cómo se importa.</summary>
        static float[] Silueta(Texture2D foto)
        {
            var rt = RenderTexture.GetTemporary(Muestra, Muestra, 0, RenderTextureFormat.ARGB32); var antes = RenderTexture.active;
            Graphics.Blit(foto, rt); RenderTexture.active = rt;
            var t = new Texture2D(Muestra, Muestra, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, Muestra, Muestra), 0, 0);
            RenderTexture.active = antes; RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels32(); var a = new float[px.Length];
            for (int i = 0; i < px.Length; i++) a[i] = px[i].a / 255f;
            if (Application.isPlaying) Object.Destroy(t); else Object.DestroyImmediate(t);
            return a;
        }

        static Mesh Recortar(Texture2D foto)
        {
            var a = Silueta(foto);
            float Opaco(Vector2 p)
            {
                float x = p.x * Muestra - 0.5f, y = p.y * Muestra - 0.5f; int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
                float En(int u, int v) => u < 0 || v < 0 || u >= Muestra || v >= Muestra ? 0 : a[v * Muestra + u];
                return Mathf.Lerp(Mathf.Lerp(En(i, j), En(i + 1, j), x - i), Mathf.Lerp(En(i, j + 1), En(i + 1, j + 1), x - i), y - j);
            }
            // el centro y el alto de la cara
            int x0 = Muestra, x1 = -1, y0 = Muestra, y1 = -1;
            for (int y = 0; y < Muestra; y++) for (int x = 0; x < Muestra; x++) if (a[y * Muestra + x] > 0.5f) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            if (x1 - x0 < 8 || y1 - y0 < 8) return null;
            var medio = new Vector2((x0 + x1 + 1) * 0.5f, (y0 + y1 + 1) * 0.5f) / Muestra; float escala = Alto * Muestra / (y1 - y0 + 1);
            // el borde: desde fuera hacia dentro en cada dirección, y luego alisado como lo dejarían unas tijeras
            var bruto = new float[Rayos]; var radio = new float[Rayos];
            for (int i = 0; i < Rayos; i++)
            {
                float g = i * Mathf.PI * 2 / Rayos, r = 0.72f; var d = new Vector2(Mathf.Cos(g), Mathf.Sin(g));
                while (r > 0.05f && Opaco(medio + d * r) < 0.5f) r -= 0.25f / Muestra;
                bruto[i] = r;
            }
            for (int i = 0; i < Rayos; i++) radio[i] = 0.25f * bruto[(i + Rayos - 1) % Rayos] + 0.5f * bruto[i] + 0.25f * bruto[(i + 1) % Rayos] - 0.003f;

            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var cara = new List<int>(); var carton = new List<int>();
            float z(float x, float y) => -(Curva - Mathf.Sqrt(Curva * Curva - x * x)) - 0.55f * y * y;
            void Punto(Vector2 q, float fondo, float lado)   // la foto se ve de frente: su izquierda queda a la derecha del personaje
            {
                float x = -(q.x - medio.x) * escala, y = (q.y - medio.y) * escala;
                v.Add(new Vector3(x, y + Altura, z(x, y) + Sale - fondo)); uv.Add(q);
                n.Add(new Vector3(x / Mathf.Sqrt(Curva * Curva - x * x), 1.1f * y, 1).normalized * lado);
            }
            Vector2 Borde(int i, float k) { float g = i * Mathf.PI * 2 / Rayos; return medio + new Vector2(Mathf.Cos(g), Mathf.Sin(g)) * (radio[i % Rayos] * k); }
            void Lado(List<int> t, float fondo, int sentido)
            {
                int c = v.Count; Punto(medio, fondo, sentido);
                for (int k = 1; k <= Anillos; k++) for (int i = 0; i < Rayos; i++) Punto(Borde(i, k / (float)Anillos), fondo, sentido);
                int P(int k, int i) => k == 0 ? c : c + 1 + (k - 1) * Rayos + i % Rayos;
                void Tri(int p, int q, int r) { t.Add(p); t.Add(sentido > 0 ? r : q); t.Add(sentido > 0 ? q : r); }
                for (int k = 0; k < Anillos; k++)
                    for (int i = 0; i < Rayos; i++) { Tri(P(k, i), P(k + 1, i), P(k + 1, i + 1)); if (k > 0) Tri(P(k, i), P(k + 1, i + 1), P(k, i + 1)); }
            }
            Lado(cara, 0, 1); Lado(carton, Grueso, -1);
            // el canto
            int b = v.Count;
            for (int i = 0; i <= Rayos; i++)
            {
                var q = Borde(i, 1); var fuera = new Vector3(-(q.x - medio.x), q.y - medio.y, 0).normalized;
                Punto(q, 0, 1); Punto(q, Grueso, 1); n[b + i * 2] = n[b + i * 2 + 1] = fuera;
                if (i < Rayos) { int o = b + i * 2; carton.AddRange(new[] { o, o + 2, o + 1, o + 1, o + 2, o + 3 }); }
            }
            var m = new Mesh { subMeshCount = 2 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(cara, 0); m.SetTriangles(carton, 1); m.RecalculateBounds();
            m.UploadMeshData(true);
            return m;
        }
    }
}
