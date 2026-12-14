using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Minimapa (abajo a la derecha): una foto del aula desde arriba hecha al empezar,
    /// con los jugadores, los equipos averiados, el jefe y el becario encima.
    /// Lo dibuja el HUD con <see cref="Dibujar"/>.
    /// </summary>
    public class Minimapa : MonoBehaviour
    {
        public static Minimapa Instancia { get; private set; }

        [Tooltip("Zona del mundo que se ve (x, z, ancho, fondo)")]
        public Rect mundo = new Rect(-15f, -10f, 30f, 20f);

        RenderTexture foto;
        readonly List<Npc> npcs = new List<Npc>();
        float buscarNpcs;
        static Texture2D blanco;

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; if (foto) foto.Release(); }

        void Start() { HacerFoto(); }

        /// <summary>Foto ortográfica del mapa (sin jugadores ni personajes).</summary>
        public void HacerFoto()
        {
            if (foto == null) foto = new RenderTexture(900, 600, 16) { name = "Minimapa" };
            var go = new GameObject("Cámara minimapa");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = mundo.height / 2f;
            cam.aspect = mundo.width / mundo.height;
            cam.transform.SetPositionAndRotation(new Vector3(mundo.center.x, 30f, mundo.center.y), Quaternion.Euler(90, 0, 0));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f);
            cam.nearClipPlane = 0.5f; cam.farClipPlane = 40f;
            cam.targetTexture = foto;
            cam.enabled = false;
            // los personajes no salen en la foto
            var ocultos = new List<Renderer>();
            foreach (var j in Jugador.Todos)
                if (j) foreach (var r in j.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; ocultos.Add(r); }
            foreach (var n in FindObjectsByType<Npc>(FindObjectsInactive.Exclude))
                foreach (var r in n.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; ocultos.Add(r); }
            cam.Render();
            foreach (var r in ocultos) if (r) r.enabled = true;
            Destroy(go);
        }

        Vector2 APantalla(Vector3 p, Rect r)
        {
            float u = Mathf.InverseLerp(mundo.xMin, mundo.xMax, p.x);
            float v = Mathf.InverseLerp(mundo.yMin, mundo.yMax, p.z);
            return new Vector2(r.x + u * r.width, r.y + (1 - v) * r.height);
        }

        static void Punto(Vector2 c, float tam, Color col)
        {
            if (!blanco) { blanco = new Texture2D(1, 1); blanco.SetPixel(0, 0, Color.white); blanco.Apply(); }
            var antes = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - tam / 2, c.y - tam / 2, tam, tam), blanco);
            GUI.color = antes;
        }

        /// <summary>Lo pinta en el rectángulo (coordenadas del HUD).</summary>
        public void Dibujar(Rect r)
        {
            Punto(r.center, 0, Color.clear);   // crea la textura blanca
            var antes = GUI.color;
            Tema.Marco(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), Tema.Panel, Tema.Linea);
            if (foto) GUI.DrawTexture(r, foto, ScaleMode.StretchToFill, false, 0, new Color(1, 1, 1, 0.94f), 0, 4f);
            GUI.color = antes;

            bool parpadeo = Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f;
            // equipos averiados
            var ga = GestorAverias.Instancia;
            if (ga)
                foreach (var s in ga.Rotos)
                {
                    if (!s) continue;
                    var c = s.EnLlamas ? new Color(1f, 0.5f, 0f) : s.Estado == Servidor.EstadoServidor.Caido ? new Color(0.9f, 0f, 0f) : new Color(1f, 0.2f, 0.2f);
                    if (s.EnLlamas || parpadeo) Punto(APantalla(s.transform.position, r), 11, c);
                }
            // jefe y becario
            if (Time.unscaledTime > buscarNpcs)
            {
                buscarNpcs = Time.unscaledTime + 1f;
                npcs.Clear();
                npcs.AddRange(FindObjectsByType<Npc>(FindObjectsInactive.Exclude));
            }
            foreach (var n in npcs)
                if (n && n.isActiveAndEnabled)
                    Punto(APantalla(n.transform.position, r), 9, n is Jefe ? Tema.Acento : n is Becario ? Tema.Ok : Tema.Apagado);
            // jugadores (el tuyo, blanco y más grande, con una rayita hacia donde mira)
            foreach (var j in Jugador.Todos)
            {
                if (!j) continue;
                bool yo = j == Jugador.Local;
                var p = APantalla(j.transform.position, r);
                if (yo)
                {
                    var f = j.transform.forward; var dir = new Vector2(f.x, -f.z).normalized;
                    for (int k = 1; k <= 3; k++) Punto(p + dir * (5 + k * 3), 4, Color.white);
                }
                Punto(p, yo ? 14 : 11, Color.black);
                Punto(p, yo ? 10 : 8, yo ? Color.white : Tema.Info);
            }
        }
    }
}
