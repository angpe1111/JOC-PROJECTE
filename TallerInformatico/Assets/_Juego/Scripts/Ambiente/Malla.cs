using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// Hace mallas a mano para la ciudad del reparto: el color va en los vértices y cómo se pinta cada superficie (ventanas, baldosas,
    /// calzada, agua...), en las uv. Todo comparte el material <see cref="Pintura"/>, así que una manzana entera es una sola pieza.
    /// </summary>
    public class Malla
    {
        // estilos del sombreador Taller/Ciudad
        public const float Liso = 0, Casa = 1, Oficina = 2, Tienda = 3, Cristal = 4, Lamas = 5, Ladrillo = 6, Agua = 7, Brilla = 8, DeNoche = 9, Suelo = 10, Baldosa = 11, Teja = 12, Calzada = 13, Viva = 14, Mate = 15, Laca = 15.9f;

        static Material pintura;
        /// <summary>Solo para pruebas sin compilar el juego entero.</summary>
        public static Material PinturaDePrueba;
        public static Material Pintura
        {
            get
            {
                if (PinturaDePrueba) return PinturaDePrueba;
                if (!pintura) { pintura = Resources.Load<Material>("Shaders/PinturaCiudad"); if (!pintura) pintura = EquipoSala.Pintura; }
                return pintura;
            }
        }

        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Color32> c = new List<Color32>();
        readonly List<Vector4> u = new List<Vector4>();
        readonly List<int> t = new List<int>();
        /// <summary>Dónde se pone lo siguiente que se dibuje.</summary>
        public Matrix4x4 m = Matrix4x4.identity;
        float est, sem, pinta;
        public int Vertices => v.Count;

        /// <summary>Cómo se pinta lo que viene ahora.</summary>
        public Malla E(float estilo, float semilla = 0) { est = estilo; sem = semilla; return this; }
        /// <summary>Cuánto coge el color de cada coche (0 = su propio color, 1 = todo).</summary>
        public Malla P(float cuanto) { pinta = cuanto; return this; }
        public Malla En(Vector3 p, float giroY = 0) { m = Matrix4x4.TRS(p, Quaternion.Euler(0, giroY, 0), Vector3.one); return this; }
        public Malla En(Vector3 p, Quaternion q) { m = Matrix4x4.TRS(p, q, Vector3.one); return this; }

        void V(Vector3 p, Vector3 nor, Color col, float a, float b) { v.Add(p); n.Add(nor); col.a = pinta; c.Add(col); u.Add(new Vector4(a, b, est, sem)); }

        /// <summary>Un cuadrado visto de frente: abajo izquierda, arriba izquierda, arriba derecha, abajo derecha.</summary>
        public Malla Cuad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col, float u0, float v0, float u1, float v1)
        {
            a = m.MultiplyPoint3x4(a); b = m.MultiplyPoint3x4(b); d = m.MultiplyPoint3x4(d); e = m.MultiplyPoint3x4(e);
            var nor = Vector3.Cross(b - a, d - a); if (nor.sqrMagnitude < 1e-10f) nor = Vector3.Cross(d - a, e - a); nor.Normalize();
            int i = v.Count; V(a, nor, col, u0, v0); V(b, nor, col, u0, v1); V(d, nor, col, u1, v1); V(e, nor, col, u1, v0);
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); return this;
        }
        public Malla Cuad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col, float ancho = 1, float alto = 1) => Cuad(a, b, d, e, col, 0, 0, ancho, alto);
        public Malla Tri(Vector3 a, Vector3 b, Vector3 d, Color col)
        {
            a = m.MultiplyPoint3x4(a); b = m.MultiplyPoint3x4(b); d = m.MultiplyPoint3x4(d); var nor = Vector3.Cross(b - a, d - a).normalized;
            int i = v.Count; V(a, nor, col, 0, 0); V(b, nor, col, 0, 1); V(d, nor, col, 1, 1); t.Add(i); t.Add(i + 1); t.Add(i + 2); return this;
        }
        /// <summary>Pared de 'a' a 'b' (de izquierda a derecha según se mira desde fuera), con sus huecos y pisos.</summary>
        public Malla Muro(Vector3 a, Vector3 b, float alto, Color col, float huecos = 1, float pisos = 1) => Cuad(a, a + Vector3.up * alto, b + Vector3.up * alto, b, col, huecos, pisos);
        /// <summary>Suelo rectangular mirando hacia arriba. Las uv van en metros.</summary>
        public Malla Piso(float x0, float z0, float x1, float z1, float y, Color col, float metros = 1) =>
            Cuad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), col, x0 / metros, z0 / metros, x1 / metros, z1 / metros);

        public Malla Caja(Vector3 centro, Vector3 tam, Color col, Color? tapa = null, bool fondo = false)
        {
            float x0 = centro.x - tam.x / 2, x1 = centro.x + tam.x / 2, y0 = centro.y - tam.y / 2, y1 = centro.y + tam.y / 2, z0 = centro.z - tam.z / 2, z1 = centro.z + tam.z / 2;
            Cuad(new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), col, tam.x, tam.y);
            Cuad(new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), col, tam.x, tam.y);
            Cuad(new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), col, tam.z, tam.y);
            Cuad(new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), col, tam.z, tam.y);
            Cuad(new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), tapa ?? col, tam.x, tam.z);
            if (fondo) Cuad(new Vector3(x0, y0, z1), new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), col * 0.8f, tam.x, tam.z);
            return this;
        }
        public Malla Caja(float x, float y, float z, float ax, float ay, float az, Color col) => Caja(new Vector3(x, y, z), new Vector3(ax, ay, az), col);

        /// <summary>Tronco de pirámide: medio ancho y medio largo abajo y arriba, con la parte de arriba adelantada 'd'.</summary>
        public Malla Tronco(float y0, float y1, Vector2 a, Vector2 b, float d, Color lados, Color tapa, Color? frente = null, Color? detras = null)
        {
            Vector3 A(float sx, float sz) => new Vector3(sx * a.x, y0, sz * a.y); Vector3 B(float sx, float sz) => new Vector3(sx * b.x, y1, sz * b.y + d);
            Cuad(A(-1, -1), B(-1, -1), B(1, -1), A(1, -1), detras ?? lados); Cuad(A(1, 1), B(1, 1), B(-1, 1), A(-1, 1), frente ?? lados);
            Cuad(A(1, -1), B(1, -1), B(1, 1), A(1, 1), lados); Cuad(A(-1, 1), B(-1, 1), B(-1, -1), A(-1, -1), lados);
            Cuad(B(-1, -1), B(-1, 1), B(1, 1), B(1, -1), tapa); return this;
        }

        /// <summary>Cilindro o cono de pie, con la base en 'p'.</summary>
        public Malla Cil(Vector3 p, float r0, float r1, float alto, int k, Color abajo, Color? arriba = null, bool tapa = true)
        {
            var ar = arriba ?? abajo; int i = v.Count; float inc = (r0 - r1) / Mathf.Max(0.001f, alto);
            for (int j = 0; j <= k; j++)
            {
                float a = j * Mathf.PI * 2 / k; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var nor = m.MultiplyVector(new Vector3(d.x, inc, d.z)).normalized;
                V(m.MultiplyPoint3x4(p + d * r0), nor, abajo, j, 0); V(m.MultiplyPoint3x4(p + d * r1 + Vector3.up * alto), nor, ar, j, 1);
                if (j == k) break; int q = i + j * 2; t.Add(q); t.Add(q + 1); t.Add(q + 3); t.Add(q); t.Add(q + 3); t.Add(q + 2);
            }
            if (!tapa || r1 < 0.001f) return this;
            int o = v.Count; var up = m.MultiplyVector(Vector3.up).normalized; V(m.MultiplyPoint3x4(p + Vector3.up * alto), up, ar, 0, 0);
            for (int j = 0; j <= k; j++) { float a = j * Mathf.PI * 2 / k; V(m.MultiplyPoint3x4(p + new Vector3(Mathf.Cos(a) * r1, alto, Mathf.Sin(a) * r1)), up, ar, 0, 0); if (j < k) { t.Add(o); t.Add(o + j + 2); t.Add(o + j + 1); } }
            return this;
        }
        /// <summary>Cilindro tumbado a lo ancho (una rueda), con las dos tapas.</summary>
        public Malla Rueda(Vector3 p, float r, float ancho, Color goma, Color llanta)
        {
            var antes = m;
            for (int s = -1; s <= 1; s += 2)
            {
                m = antes * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, s * -90f), Vector3.one);
                Cil(Vector3.zero, r, r, ancho / 2, 12, goma); Cil(new Vector3(0, ancho / 2 - 0.02f, 0), r * 0.6f, r * 0.5f, 0.035f, 10, llanta);
            }
            m = antes; return this;
        }
        /// <summary>Bola suave, con el color cambiando de abajo arriba. Con 'bulto' sale abollada (copas de los árboles, nubes, rocas).</summary>
        public Malla Bola(Vector3 p, Vector3 r, Color abajo, Color arriba, int lon = 9, int lat = 6, float bulto = 0, int semilla = 0)
        {
            int i = v.Count; float o = semilla * 3.17f;
            for (int y = 0; y <= lat; y++)
                for (int x = 0; x <= lon; x++)
                {
                    float a = x * Mathf.PI * 2 / lon, b = y * Mathf.PI / lat; var d = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                    float k = 1 + bulto * (Mathf.PerlinNoise(d.x * 1.7f + 9 + o, d.z * 1.7f + d.y * 1.3f + 5) - 0.5f) * 2;
                    V(m.MultiplyPoint3x4(p + Vector3.Scale(d, r) * k), m.MultiplyVector(new Vector3(d.x / r.x, d.y / r.y, d.z / r.z)).normalized, Color.Lerp(abajo, arriba, d.y * 0.5f + 0.5f), 0, 0);
                    if (y == lat || x == lon) continue; int q = i + y * (lon + 1) + x, w = q + lon + 1; t.Add(q); t.Add(w); t.Add(w + 1); t.Add(q); t.Add(w + 1); t.Add(q + 1);
                }
            return this;
        }
        /// <summary>Barra entre dos puntos (cables, vigas, patas).</summary>
        public Malla Barra(Vector3 a, Vector3 b, float grueso, Color col)
        {
            var antes = m; var d = b - a; if (d.sqrMagnitude < 1e-6f) return this;
            m = antes * Matrix4x4.TRS((a + b) / 2, Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.98f ? Vector3.right : Vector3.up), Vector3.one);
            Caja(Vector3.zero, new Vector3(grueso, grueso, d.magnitude), col, null, true); m = antes; return this;
        }
        /// <summary>Un perfil (z, y) estirado a lo ancho entre x0 y x1. Los puntos, en el sentido de las agujas del reloj visto desde la derecha (+x).</summary>
        public Malla Perfil(Vector2[] q, float x0, float x1, Color canto, Color lados)
        {
            for (int i = 0; i < q.Length; i++)
            {
                var a = q[i]; var b = q[(i + 1) % q.Length]; if ((a - b).sqrMagnitude < 1e-8f) continue;
                Cuad(new Vector3(x0, a.y, a.x), new Vector3(x0, b.y, b.x), new Vector3(x1, b.y, b.x), new Vector3(x1, a.y, a.x), canto, x1 - x0, (a - b).magnitude);
            }
            for (int i = 1; i < q.Length - 1; i++)
            {
                Tri(new Vector3(x1, q[0].y, q[0].x), new Vector3(x1, q[i].y, q[i].x), new Vector3(x1, q[i + 1].y, q[i + 1].x), lados);
                Tri(new Vector3(x0, q[0].y, q[0].x), new Vector3(x0, q[i + 1].y, q[i + 1].x), new Vector3(x0, q[i].y, q[i].x), lados);
            }
            return this;
        }

        public Mesh Hacer(string nombre)
        {
            var x = new Mesh { name = nombre }; if (v.Count > 65000) x.indexFormat = IndexFormat.UInt32;
            x.SetVertices(v); x.SetNormals(n); x.SetColors(c); x.SetUVs(0, u); x.SetTriangles(t, 0); x.RecalculateBounds(); return x;
        }
        /// <summary>La pone en la escena como una pieza quieta.</summary>
        public MeshRenderer Poner(string nombre, Transform padre, bool sombra = true)
        {
            if (v.Count == 0) return null;
            var g = new GameObject(nombre); g.transform.SetParent(padre, false); var x = Hacer(nombre); x.UploadMeshData(true); g.AddComponent<MeshFilter>().sharedMesh = x;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Pintura; r.shadowCastingMode = sombra ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }
        /// <summary>Una pieza más con una malla ya hecha (coches, conos, árboles...).</summary>
        public static MeshRenderer Copia(Mesh malla, Transform padre, Vector3 p, Quaternion q, bool sombra = true)
        {
            var g = new GameObject(malla.name); g.transform.SetParent(padre, false); g.transform.localPosition = p; g.transform.localRotation = q; g.AddComponent<MeshFilter>().sharedMesh = malla;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Pintura; r.shadowCastingMode = sombra ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }
        static readonly MaterialPropertyBlock bloque = new MaterialPropertyBlock(); static readonly int idColor = Shader.PropertyToID("_Color");
        /// <summary>El color de un coche en concreto.</summary>
        public static void Pintar(Renderer r, Color color) { bloque.Clear(); bloque.SetColor(idColor, color); r.SetPropertyBlock(bloque); }
    }
}
