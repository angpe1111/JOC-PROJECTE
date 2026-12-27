using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// Dos cosas del ambiente que no están en la escena y se crean al empezar:
    /// · El techo con vigas, tubos y luces. Solo se dibuja para las cámaras que están dentro de la sala (primera persona y
    ///   cinemáticas); desde arriba no se ve, así que no tapa nada.
    /// · La luz del día: cada turno es a una hora y cambia poco a poco hasta la del final del turno.
    /// </summary>
    public class AmbienteSala : MonoBehaviour
    {
        const float X = 15.1f, Z = 10.1f, Losa = 3.62f, Viga = 3.12f, BajoTecho = 2.95f;
        readonly List<Renderer> techo = new List<Renderer>();
        bool visto = true;

        void Awake()
        {
            CrearTecho();
            Camera.onPreCull += AntesDeDibujar;
            Ver(false);
        }
        void OnDestroy() { Camera.onPreCull -= AntesDeDibujar; }

        void AntesDeDibujar(Camera c)
        {
            var p = c.transform.position;
            Ver(p.y < BajoTecho && Mathf.Abs(p.x) < X && Mathf.Abs(p.z) < Z && !c.orthographic);
        }
        void Ver(bool si)
        {
            if (visto == si) return;
            visto = si;
            for (int i = 0; i < techo.Count; i++) if (techo[i]) techo[i].forceRenderingOff = !si;
        }

        // ------------------------------------------------------------------ techo
        static readonly Dictionary<Color, List<CombineInstance>> grupos = new Dictionary<Color, List<CombineInstance>>();
        static Mesh cubo, tubo;

        static void Pieza(Mesh m, Vector3 p, Quaternion q, Vector3 e, Color c)
        {
            if (!grupos.TryGetValue(c, out var l)) grupos[c] = l = new List<CombineInstance>();
            l.Add(new CombineInstance { mesh = m, transform = Matrix4x4.TRS(p, q, e) });
        }
        static void Bloque(float x, float y, float z, float ax, float ay, float az, Color c) => Pieza(cubo, new Vector3(x, y, z), Quaternion.identity, new Vector3(ax, ay, az), c);
        static void Tubo(Vector3 a, Vector3 b, float d, Color c) => Pieza(tubo, (a + b) / 2, Quaternion.FromToRotation(Vector3.up, b - a), new Vector3(d, (b - a).magnitude / 2, d), c);

        static Mesh Malla(PrimitiveType t)
        {
            var g = GameObject.CreatePrimitive(t); var m = g.GetComponent<MeshFilter>().sharedMesh; g.SetActive(false); if (Application.isPlaying) Destroy(g); else DestroyImmediate(g); return m;
        }

        void CrearTecho()
        {
            grupos.Clear(); cubo = Malla(PrimitiveType.Cube); tubo = Malla(PrimitiveType.Cylinder);
            Color losa = new Color(0.34f, 0.37f, 0.40f), acero = new Color(0.55f, 0.24f, 0.13f), chapa = new Color(0.66f, 0.69f, 0.72f), rojo = new Color(0.74f, 0.13f, 0.10f), bandeja = new Color(0.24f, 0.27f, 0.31f),
                  luz = new Color(1f, 0.97f, 0.88f), azul = new Color(0.16f, 0.42f, 0.78f), amar = new Color(0.94f, 0.72f, 0.12f);
            Bloque(0, Losa + 0.05f, 0, X * 2, 0.1f, Z * 2, losa);
            // chapa ondulada: nervios a lo largo
            for (float z = -Z + 0.35f; z < Z; z += 0.7f) Bloque(0, Losa - 0.02f, z, X * 2, 0.05f, 0.22f, losa * 0.86f + Color.black * 0.14f);
            // remate sobre las paredes de fuera
            for (int s = -1; s <= 1; s += 2) { Bloque(0, 3.27f, s * Z, X * 2, 0.72f, 0.12f, losa); Bloque(s * X, 3.27f, 0, 0.12f, 0.72f, Z * 2, losa); }
            // vigas en I de lado a lado, con dos correas a lo largo
            for (int i = 0; i < 9; i++)
            {
                float x = -13.2f + i * 3.3f;
                Bloque(x, Viga, 0, 0.24f, 0.04f, Z * 2, acero); Bloque(x, Viga + 0.17f, 0, 0.06f, 0.30f, Z * 2, acero); Bloque(x, Viga + 0.34f, 0, 0.24f, 0.04f, Z * 2, acero);
                for (float z = -7.5f; z < 8f; z += 5f) for (int s = -1; s <= 1; s += 2) Bloque(x + s * 0.06f, Viga + 0.17f, z, 0.07f, 0.28f, 0.03f, acero);
            }
            for (int s = -1; s <= 1; s += 2) Bloque(0, Viga + 0.42f, s * 5.4f, X * 2, 0.1f, 0.14f, acero);
            // tubo grande de ventilación, con abrazaderas y rejillas
            Tubo(new Vector3(-X, 3.2f, 1.7f), new Vector3(X, 3.2f, 1.7f), 0.42f, chapa);
            for (float x = -14f; x < X; x += 2f) Tubo(new Vector3(x, 3.2f, 1.7f), new Vector3(x + 0.05f, 3.2f, 1.7f), 0.47f, bandeja);
            for (float x = -11.5f; x < 13f; x += 5.8f) { Bloque(x, 2.99f, 1.7f, 0.5f, 0.06f, 0.24f, bandeja); for (int k = 0; k < 4; k++) Bloque(x, 2.955f, 1.62f + k * 0.055f, 0.44f, 0.012f, 0.02f, chapa); }
            // agua contra incendios, con sus rociadores
            foreach (float z in new[] { -6.6f, 7.2f })
            {
                Tubo(new Vector3(-X, 3.06f, z), new Vector3(X, 3.06f, z), 0.07f, rojo);
                for (float x = -12f; x < X; x += 3.3f) { Tubo(new Vector3(x + 0.4f, 3.05f, z), new Vector3(x + 0.4f, 2.97f, z), 0.03f, chapa); Tubo(new Vector3(x + 0.4f, 2.972f, z), new Vector3(x + 0.4f, 2.962f, z), 0.09f, chapa); }
            }
            // bandeja de cables hasta los racks
            Bloque(0, 3.02f, -1.7f, X * 2, 0.02f, 0.34f, bandeja);
            for (int s = -1; s <= 1; s += 2) Bloque(0, 3.06f, -1.7f + s * 0.17f, X * 2, 0.08f, 0.02f, bandeja);
            var cables = new[] { azul, amar, rojo, azul, chapa };
            for (int i = 0; i < cables.Length; i++) Tubo(new Vector3(-X, 3.05f, -1.82f + i * 0.06f), new Vector3(X, 3.05f, -1.82f + i * 0.06f), 0.045f, cables[i]);
            // lámparas colgadas entre vigas
            for (int i = 0; i < 8; i++)
                foreach (float z in new[] { -8.3f, -4.2f, 4.0f, 8.6f })
                {
                    float x = -11.55f + i * 3.3f;
                    Bloque(x, 3.06f, z, 1.5f, 0.07f, 0.26f, chapa); Bloque(x, 3.018f, z, 1.4f, 0.025f, 0.18f, luz);
                    for (int s = -1; s <= 1; s += 2) Tubo(new Vector3(x + s * 0.6f, 3.09f, z), new Vector3(x + s * 0.6f, Losa, z), 0.015f, bandeja);
                }
            foreach (var g in grupos)
            {
                var m = new Mesh { name = "Techo", indexFormat = IndexFormat.UInt32 }; m.CombineMeshes(g.Value.ToArray(), true, true); m.UploadMeshData(true);
                var go = new GameObject("Techo"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
                var r = go.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.sharedMaterial = g.Key == luz ? Paleta.Luz(luz, 1.25f) : Paleta.De(g.Key);
                techo.Add(r);
            }
            grupos.Clear();
        }

        // ------------------------------------------------------------------ hora del día
        struct Hora { public Color luz, ambiente, niebla; public Vector2 sol; public Hora(Color l, Color a, Color n, float alto, float lado) { luz = l; ambiente = a; niebla = n; sol = new Vector2(alto, lado); } }
        static readonly Hora
            Amanecer = new Hora(new Color(1f, 0.86f, 0.70f), new Color(1.02f, 0.97f, 0.96f), new Color(0.14f, 0.11f, 0.13f), -9, -34),
            Manana = new Hora(new Color(1f, 0.97f, 0.90f), new Color(1f, 1f, 1f), new Color(0.09f, 0.11f, 0.15f), 0, -14),
            Mediodia = new Hora(new Color(1f, 1f, 0.98f), new Color(1.03f, 1.03f, 1.02f), new Color(0.09f, 0.12f, 0.17f), 6, 0),
            Tarde = new Hora(new Color(1f, 0.88f, 0.70f), new Color(1.02f, 0.97f, 0.93f), new Color(0.14f, 0.11f, 0.11f), -5, 20),
            Ocaso = new Hora(new Color(1f, 0.66f, 0.44f), new Color(0.95f, 0.86f, 0.90f), new Color(0.17f, 0.09f, 0.11f), -13, 38),
            Noche = new Hora(new Color(0.66f, 0.78f, 1f), new Color(0.84f, 0.92f, 1.08f), new Color(0.04f, 0.06f, 0.12f), 0, -10),
            Madrugada = new Hora(new Color(0.60f, 0.70f, 1f), new Color(0.80f, 0.86f, 1.10f), new Color(0.05f, 0.05f, 0.13f), -4, 14);

        NivelDef nivel; Quaternion solNormal; bool solGuardado; float proximo;

        void Update()
        {
            var gp = GestorPartida.Instancia; var ge = GestorEnergia.Instancia;
            if (Ciudad.Dentro) { nivel = null; return; }   // la hora de la ciudad la pone Ciudad
            if (!gp || !ge || !gp.NivelActual || nivel == gp.NivelActual && Time.time < proximo) return;
            nivel = gp.NivelActual; proximo = Time.time + 1f;   // cambia tan despacio que con una vez por segundo sobra
            var (a, b) = gp.EsTutorial ? (Manana, Manana) : gp.EsContrarreloj ? (Tarde, Noche) : gp.niveles.IndexOf(nivel) switch { 0 => (Amanecer, Manana), 1 => (Manana, Mediodia), 2 => (Noche, Madrugada), _ => (Tarde, Ocaso) };
            float k = Mathf.Clamp01(gp.ProgresoPartida);
            ge.Tintar(Color.Lerp(a.luz, b.luz, k), Color.Lerp(a.ambiente, b.ambiente, k));
            RenderSettings.fogColor = Color.Lerp(a.niebla, b.niebla, k);
            var sol = ge.luzPrincipal;
            if (!sol) return;
            if (!solGuardado) { solGuardado = true; solNormal = sol.transform.rotation; }
            var g = Vector2.Lerp(a.sol, b.sol, k);
            sol.transform.rotation = Quaternion.Euler(0, g.y, 0) * solNormal * Quaternion.Euler(g.x, 0, 0);
        }
    }
}
