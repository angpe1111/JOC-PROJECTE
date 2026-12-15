using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Minimapa (abajo a la derecha) y mapa grande (tecla "Mapa", N por defecto).
    /// Encima de una foto del aula hecha desde arriba al empezar: nombres de las salas, lo que ve la cámara,
    /// los jugadores como flechas, las averías con un anillo que late y los eventos del aula.
    /// Lo dibuja el HUD con <see cref="Dibujar"/>.
    /// </summary>
    public class Minimapa : MonoBehaviour
    {
        public static Minimapa Instancia { get; private set; }

        [Tooltip("Zona del mundo que se ve (x, z, ancho, fondo)")]
        public Rect mundo = new Rect(-15f, -10f, 30f, 20f);

        /// <summary>¿Está abierto el mapa grande?</summary>
        public bool Grande { get; private set; }

        // salas: nombre y centro (x, z)
        static readonly (string nombre, Vector2 pos)[] Salas =
        {
            ("SERVIDORES", new Vector2(8.5f, 5.9f)), ("TALLER", new Vector2(-9.5f, 6.8f)), ("ALMACÉN", new Vector2(-10f, -3.2f)),
            ("SERVIDORES", new Vector2(9.4f, -4.9f)), ("PASILLO", new Vector2(0f, 0.6f)), ("ASEOS", new Vector2(0f, -6f)),
        };

        RenderTexture foto;
        readonly List<Npc> npcs = new List<Npc>();
        float buscarNpcs;
        static Texture2D blanco, circulo, anillo, flecha;
        GUIStyle sala, leyenda, letra;

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; if (foto) foto.Release(); }

        void Start() { HacerFoto(); }

        void Update()
        {
            var j = Jugador.Local;
            if (j && Input.GetKeyDown(Teclas.Tecla(0, Teclas.Accion.Mapa))) Grande = !Grande;
            var gp = GestorPartida.Instancia;
            if (Grande && gp && !gp.Jugando) Grande = false;
        }

        /// <summary>Foto ortográfica del mapa (sin personajes, textos ni partículas).</summary>
        public void HacerFoto()
        {
            if (foto == null) foto = new RenderTexture(1200, 800, 16) { name = "Minimapa", antiAliasing = 4 };
            var go = new GameObject("Cámara minimapa");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = mundo.height / 2f;
            cam.aspect = mundo.width / mundo.height;
            cam.transform.SetPositionAndRotation(new Vector3(mundo.center.x, 30f, mundo.center.y), Quaternion.Euler(90, 0, 0));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Tema.Fondo;
            cam.nearClipPlane = 0.5f; cam.farClipPlane = 40f;
            cam.targetTexture = foto;
            cam.enabled = false;
            var ocultos = new List<Renderer>();
            void Ocultar(Renderer r) { if (r && r.enabled) { r.enabled = false; ocultos.Add(r); } }
            foreach (var j in Jugador.Todos) if (j) foreach (var r in j.GetComponentsInChildren<Renderer>()) Ocultar(r);
            foreach (var n in FindObjectsByType<Npc>(FindObjectsInactive.Exclude)) foreach (var r in n.GetComponentsInChildren<Renderer>()) Ocultar(r);
            foreach (var t in FindObjectsByType<TextMesh>(FindObjectsInactive.Exclude)) Ocultar(t.GetComponent<Renderer>());
            foreach (var p in FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Exclude)) Ocultar(p);
            cam.Render();
            foreach (var r in ocultos) if (r) r.enabled = true;
            Destroy(go);
        }

        // ------------------------------------------------------------------ dibujo
        Vector2 APantalla(Vector3 p, Rect r)
        {
            float u = Mathf.InverseLerp(mundo.xMin, mundo.xMax, p.x);
            float v = Mathf.InverseLerp(mundo.yMin, mundo.yMax, p.z);
            return new Vector2(r.x + u * r.width, r.y + (1 - v) * r.height);
        }

        static void Texturas()
        {
            if (blanco) return;
            blanco = Texture2D.whiteTexture;
            circulo = Disco(64, false);
            anillo = Disco(64, true);
            flecha = new Texture2D(48, 48, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 48; y++)
                for (int x = 0; x < 48; x++)
                {
                    // flecha hacia arriba (punta en y alta) con muesca atrás
                    float u = (x - 23.5f) / 24f, v = (y - 23.5f) / 24f;
                    bool dentro = v < 0.95f - Mathf.Abs(u) * 1.9f && v > -0.85f + Mathf.Abs(u) * 0.9f;
                    flecha.SetPixel(x, y, dentro ? Color.white : Color.clear);
                }
            flecha.Apply();
        }

        static Texture2D Disco(int n, bool hueco)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01((1f - d) * c);
                    if (hueco) a *= Mathf.Clamp01((d - 0.78f) * c);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            return t;
        }

        static void Pintar(Texture t, Vector2 c, float tam, Color col, float angulo = 0)
        {
            var antes = GUI.color; var m = GUI.matrix;
            if (angulo != 0) Tema.Girar(angulo, c);
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - tam / 2, c.y - tam / 2, tam, tam), t);
            GUI.color = antes; GUI.matrix = m;
        }

        static void Linea(Vector2 a, Vector2 b, float grosor, Color col)
        {
            var d = b - a;
            float largo = d.magnitude;
            if (largo < 0.5f) return;
            var antes = GUI.color; var m = GUI.matrix;
            Tema.Girar(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            GUI.color = col;
            GUI.DrawTexture(new Rect(a.x, a.y - grosor / 2, largo, grosor), blanco);
            GUI.color = antes; GUI.matrix = m;
        }

        void Estilos(float escala)
        {
            if (sala == null)
            {
                sala = Tema.Texto(14, Tema.ConAlfa(Tema.Tinta, 0.55f), true, TextAnchor.MiddleCenter);
                leyenda = Tema.Texto(13, Tema.Apagado, false, TextAnchor.MiddleLeft);
                letra = Tema.Texto(11, Tema.Fondo, true, TextAnchor.MiddleCenter);
            }
            sala.fontSize = Mathf.RoundToInt(13 * escala);
            letra.fontSize = Mathf.RoundToInt(10 * escala);
        }

        /// <summary>Lo pinta en el rectángulo (coordenadas del HUD). En grande, ocupa el centro de la pantalla.</summary>
        public void Dibujar(Rect r, float W = 0, float H = 0)
        {
            Texturas();
            if (Grande && W > 0)
            {
                float alto = H * 0.78f, ancho = alto * mundo.width / mundo.height;
                if (ancho > W * 0.9f) { ancho = W * 0.9f; alto = ancho * mundo.height / mundo.width; }
                Tema.Caja(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, 0.55f), 0);
                r = new Rect((W - ancho) / 2, (H - alto) / 2 - 10, ancho, alto);
            }
            float esc = r.width / 375f;
            Estilos(Mathf.Clamp(esc, 1f, 2.2f));

            Tema.Marco(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), Tema.Panel, Tema.Linea);
            if (foto) GUI.DrawTexture(r, foto, ScaleMode.StretchToFill, false, 0, new Color(0.78f, 0.8f, 0.86f, 1f), 0, 4f);

            // nombres de las salas
            foreach (var (nombre, pos) in Salas)
                GUI.Label(new Rect(APantalla(new Vector3(pos.x, 0, pos.y), r) - new Vector2(70, 10), new Vector2(140, 20)), Idioma.T(nombre), sala);

            // lo que se ve en pantalla (el trapecio de la cámara sobre el suelo)
            foreach (var j in Jugador.Todos)
            {
                if (!j || !j.EsPropio || !j.camara || !j.vistaCenital) continue;
                var cam = j.camara;
                var esquinas = new Vector2[4];
                var vp = new[] { new Vector3(0, 0), new Vector3(1, 0), new Vector3(1, 1), new Vector3(0, 1) };
                bool ok = true;
                for (int i = 0; i < 4; i++)
                {
                    var rayo = cam.ViewportPointToRay(vp[i]);
                    if (rayo.direction.y > -0.01f) { ok = false; break; }
                    float t = -rayo.origin.y / rayo.direction.y;
                    var p = rayo.origin + rayo.direction * t;
                    var s = APantalla(p, r);
                    esquinas[i] = new Vector2(Mathf.Clamp(s.x, r.xMin, r.xMax), Mathf.Clamp(s.y, r.yMin, r.yMax));
                }
                if (!ok) continue;
                // rectángulo recto que abarca lo visible (las líneas giradas se descolocaban con la escala del HUD)
                float x0 = Mathf.Min(esquinas[0].x, esquinas[1].x, esquinas[2].x, esquinas[3].x), x1 = Mathf.Max(esquinas[0].x, esquinas[1].x, esquinas[2].x, esquinas[3].x);
                float y0 = Mathf.Min(esquinas[0].y, esquinas[1].y, esquinas[2].y, esquinas[3].y), y1 = Mathf.Max(esquinas[0].y, esquinas[1].y, esquinas[2].y, esquinas[3].y);
                var c = Tema.ConAlfa(Tema.Tinta, 0.35f); float g = 1.5f;
                Tema.Caja(new Rect(x0, y0, x1 - x0, g), c, 0); Tema.Caja(new Rect(x0, y1 - g, x1 - x0, g), c, 0);
                Tema.Caja(new Rect(x0, y0, g, y1 - y0), c, 0); Tema.Caja(new Rect(x1 - g, y0, g, y1 - y0), c, 0);
            }

            float pulso = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            // eventos del aula y mostrador
            var gau = GestorAula.Instancia;
            if (gau && gau.impresora && gau.impresora.Atascada) Icono(APantalla(gau.impresora.transform.position, r), "!", Tema.Acento, esc, pulso);
            var gt = FindFirstTickets();
            if (gt && gt.TicketActivo && gt.portatil) Icono(APantalla(gt.portatil.transform.position, r), "?", Tema.Info, esc, pulso);

            // equipos averiados: anillo que late (más grande y rojo si está caído o arde)
            var ga = GestorAverias.Instancia;
            if (ga)
                foreach (var s in ga.Rotos)
                {
                    if (!s) continue;
                    var p = APantalla(s.transform.position, r);
                    bool caido = s.Estado == Servidor.EstadoServidor.Caido;
                    var c = s.EnLlamas ? Tema.Hex(0xFF8A2A) : caido ? Tema.Peligro : Tema.Acento;
                    float urg = s.EnLlamas || caido ? 1f : 1f - s.FraccionRestante;
                    Pintar(anillo, p, (14 + 16 * pulso * (0.5f + urg)) * esc, Tema.ConAlfa(c, 0.85f - 0.5f * pulso));
                    Pintar(circulo, p, 8 * esc, c);
                }

            // jefe y becario
            if (Time.unscaledTime > buscarNpcs)
            {
                buscarNpcs = Time.unscaledTime + 1f;
                npcs.Clear();
                npcs.AddRange(FindObjectsByType<Npc>(FindObjectsInactive.Exclude));
            }
            foreach (var n in npcs)
            {
                if (!n || !n.isActiveAndEnabled || n is Cliente) continue;
                var p = APantalla(n.transform.position, r);
                var c = n is Jefe ? Tema.Acento : n is Becario ? Tema.Ok : Tema.Apagado;
                Pintar(circulo, p, 13 * esc, c);
                GUI.Label(new Rect(p.x - 10 * esc, p.y - 10 * esc, 20 * esc, 20 * esc), n is Jefe ? "J" : n is Becario ? "B" : "P", letra);
            }

            // jugadores: flecha hacia donde miran
            foreach (var j in Jugador.Todos)
            {
                if (!j) continue;
                bool yo = j == Jugador.Local, segundo = j == JugadoresLocales.Segundo;
                var p = APantalla(j.transform.position, r);
                var f = j.transform.forward;
                float ang = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
                var col = ColorJugador.De(j);   // cada uno con su color (el de la ropa y el aro); el tuyo con borde blanco
                Pintar(flecha, p, (yo ? 25 : 20) * esc, yo ? Color.white : Tema.ConAlfa(Color.black, 0.7f), ang);
                Pintar(flecha, p, (yo ? 19 : 16) * esc, col, ang);
            }

            // leyenda (en el grande) o pista de la tecla (en el pequeño)
            if (Grande && W > 0)
            {
                float y = r.yMax + 16, x = r.x;
                void Entrada(Texture t, Color c, string texto) { Pintar(t, new Vector2(x + 8, y + 9), 14, c); var tx = Idioma.T(texto); GUI.Label(new Rect(x + 22, y, 200, 18), tx, leyenda); x += 30 + tx.Length * 7.5f; }
                Entrada(flecha, Jugador.Local ? ColorJugador.De(Jugador.Local) : Color.white, "Tú");
                Entrada(circulo, Tema.Acento, "Avería");
                Entrada(circulo, Tema.Peligro, "Caído");
                Entrada(circulo, Tema.Hex(0xFF8A2A), "Fuego");
                Entrada(circulo, Tema.Acento, "J jefe");
                Entrada(circulo, Tema.Ok, "B becario");
                Entrada(circulo, Tema.Info, "? usuario en soporte");
                Entrada(circulo, Tema.Acento, "! impresora atascada");
                GUI.Label(new Rect(r.xMax - 260, y, 260, 18), Idioma.T($"{Teclas.Nombre(Teclas.Tecla(0, Teclas.Accion.Mapa))} para cerrar"), leyenda);
            }
            else
                GUI.Label(new Rect(r.x, r.yMax + 6, r.width, 18), Idioma.T($"{Teclas.Nombre(Teclas.Tecla(0, Teclas.Accion.Mapa))}: mapa grande"), leyenda);
        }

        void Icono(Vector2 p, string signo, Color c, float esc, float pulso)
        {
            Pintar(anillo, p, (16 + 10 * pulso) * esc, Tema.ConAlfa(c, 0.8f - 0.4f * pulso));
            Pintar(circulo, p, 14 * esc, c);
            GUI.Label(new Rect(p.x - 10 * esc, p.y - 10 * esc, 20 * esc, 20 * esc), signo, letra);
        }

        GestorTickets tickets;
        GestorTickets FindFirstTickets() { if (!tickets) tickets = FindFirstObjectByType<GestorTickets>(); return tickets; }
    }
}
