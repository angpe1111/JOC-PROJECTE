using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// El garaje del reparto: a la izquierda lo que la hace correr más, en medio la furgoneta dando vueltas con lo que lleva puesto,
    /// y a la derecha lo que se abre al subir de nivel. Se llega desde «Más modos» y al acabar cada reparto.
    /// </summary>
    public partial class HUD
    {
        bool garaje; float tCompra = -9; int comprada = -1; string pasaPor;

        void PaginaGaraje(GestorPartida gp, float W, float H, System.Action volver)
        {
            EstilosMenu(); EstilosTienda(); EstilosReparto(); Cabecera(W, H, "GARAJE", "garaje"); float m = Mathf.Max(30, W / 2 - 900), y = 146, an = 560; bool fin = gp.Fase == GestorPartida.Estado.Fin && gp.EsReparto;
            // ---- lo que la mejora ----
            for (int i = 0; i < RepartoGaraje.Mejoras; i++)
            {
                var r = new Rect(m, y + i * 184, an, 170); int n = RepartoGaraje.Nivel(i), p = RepartoGaraje.Precio(i); bool llega = p > 0 && Progreso.Dinero >= p; float late = comprada == i ? Mathf.Clamp01(1 - (Time.unscaledTime - tCompra) * 1.6f) : 0; Tema.Placa(r, Color.Lerp(Tema.Panel, Tema.Hex(0x2F6A4C), late), true);
                Tema.Ranura(new Rect(r.x + 20, r.y + 20, 96, 96)); Tema.Icono(new Rect(r.x + 38, r.y + 38, 60, 60), RepartoGaraje.Iconos[i], Color.Lerp(Tema.Acento, Color.white, late)); Etiq(new Rect(r.x + 134, r.y + 14, an - 150, 40), RepartoGaraje.Nombres[i], titulo); Etiq(new Rect(r.x + 134, r.y + 56, an - 154, 56), RepartoGaraje.Que[i], pequeno);
                for (int k = 0; k < RepartoGaraje.Tope; k++) { var q = new Rect(r.x + 22 + k * 62, r.y + 128, 54, 18); Tema.Caja(q, Tema.Fondo, 6); if (k < n) Tema.Caja(new Rect(q.x + 3, q.y + 3, q.width - 6, q.height - 6), k == n - 1 ? Color.Lerp(Tema.Acento, Color.white, late) : Tema.Acento, 4); else if (k == n && llega) Tema.Caja(new Rect(q.x + 3, q.y + 3, q.width - 6, q.height - 6), Tema.ConAlfa(Tema.Acento, 0.18f + 0.14f * Mathf.Sin(Time.unscaledTime * 5)), 4); }
                var b = new Rect(r.xMax - 204, r.y + 112, 184, 46); if (p == 0) { Tema.Icono(new Rect(b.x + 20, b.y + 8, 30, 30), "hecho", Tema.Ok); Etiq(new Rect(b.x + 58, b.y + 6, 130, 34), "Al máximo", normal); } else { bool antes = GUI.enabled; GUI.enabled = llega; if (Boton(b, $"{p} €", llega ? botonComprar : null, "moneda") && RepartoGaraje.Comprar(i)) { comprada = i; tCompra = Time.unscaledTime; GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Logro); } GUI.enabled = antes; }
            }
            // ---- la furgoneta ----
            var c = new Rect(m + an + 24, y, W - 2 * m - an * 2 - 48, 470); Tema.Caja(new Rect(c.x - 5, c.y - 5, c.width + 10, c.height + 10), Tema.Hex(0x0A1B23), 10); var v = EscaparateFurgo.Vista(RepartoGaraje.Paquete()); if (v) GUI.DrawTexture(c, v, ScaleMode.ScaleAndCrop, false); var e = Event.current; if (e.type == EventType.MouseDrag && c.Contains(e.mousePosition)) { EscaparateFurgo.Girar(-e.delta.x * 0.5f); e.Use(); }
            float ny = c.yMax + 18; BarraNivel(new Rect(c.x, ny, c.width, 74), RepartoGaraje.Xp); ny += 88; for (int i = 0; i < 3; i++) FilaReto(RepartoGaraje.Leer(i), c.x, ny + i * 62, c.width, 1);
            // ---- lo que se le pone ----
            var d = new Rect(W - m - an, y, an, 600); Tema.Placa(d, Tema.Panel, true); float ay = d.y + 16; string[] grupos = { "En el techo", "Humo al derrapar", "Claxon" }; int mio = RepartoGaraje.MiNivel; string dice = null;
            for (int g = 0; g < 3; g++)
            {
                Etiq(new Rect(d.x + 24, ay, 400, 34), grupos[g], normal); ay += 40; int n = 0; const float L = 94, S = 103;
                foreach (var a in RepartoGaraje.Adornos)
                {
                    if (a.clase != g) continue; var q = new Rect(d.x + 24 + n % 5 * S, ay + n / 5 * S, L, L); n++; bool abre = mio >= a.nivel, puesto = RepartoGaraje.Puesto(g) == a.cual, encima = q.Contains(e.mousePosition); if (encima) dice = abre ? Idioma.T(a.nombre) : $"{Idioma.T(a.nombre)} · {Idioma.T("Nivel {0}", a.nivel)}";
                    if (GUI.Button(q, GUIContent.none, GUIStyle.none)) { if (abre) { RepartoGaraje.Poner(a); GestorSonido.Instancia?.TocarLocal(g == RepartoGaraje.Claxon ? RepartoGaraje.SonidoClaxon(a.cual) : GestorSonido.Sonido.Coger); } else GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Error); }
                    Tema.Ranura(q, puesto ? Tema.Hex(0x2A5868) : Tema.Hex(0x0E2630)); if (puesto || encima) Tema.Marco(q, Color.clear, puesto ? Tema.Acento : Tema.ConAlfa(Tema.Crema, 0.6f)); var col = a.clase == RepartoGaraje.Humo && a.cual == 4 ? Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.3f, 1), 0.6f, 1) : a.color; Tema.Icono(new Rect(q.x + (abre ? 17 : 23), q.y + (abre ? 17 : 8), abre ? 60 : 48, abre ? 60 : 48), a.icono, abre ? col : Tema.ConAlfa(Tema.Apagado, 0.45f));
                    if (!abre) { Tema.Caja(new Rect(q.x + 12, q.yMax - 32, L - 24, 26), Tema.Fondo, 8); Tema.Icono(new Rect(q.x + 19, q.yMax - 28, 18, 18), "estrella", Morado); RepartoIntro.Letra(new Rect(q.x + 36, q.yMax - 34, 44, 27), a.nivel.ToString(), 20, Tema.Tinta, 0, TextAnchor.MiddleCenter); }
                }
                ay += (n + 4) / 5 * S + 10;
            }
            if (dice != null) { var t = new Rect(d.x, d.yMax + 14, d.width, 34); GUI.Label(t, dice, centroNormal); }
            float by = H - 92; if (fin && !Red.EsCliente) { if (Boton(new Rect(W / 2 - 350, by, 400, 60), "Otra ronda (R)", botonGrande, "repetir")) { volver(); gp.Repetir(); } if (Boton(new Rect(W / 2 + 70, by, 280, 60), "Volver")) volver(); } else if (Boton(new Rect(W / 2 - 160, by, 320, 60), "Volver")) volver();
        }

        /// <summary>El nivel de repartidor, lo que falta para el siguiente y qué se abre.</summary>
        void BarraNivel(Rect r, int xp, float sube = 0)
        {
            int n = RepartoGaraje.NivelCon(xp, out float parte); Tema.Caja(r, Tema.Hex(0x0B1A21, 0.85f), 14); var c = new Vector2(r.x + 40, r.y + r.height / 2); float l = 58 * (1 + 0.3f * sube); Tema.Caja(new Rect(c.x - l / 2, c.y - l / 2, l, l), Color.Lerp(Morado, Color.white, sube), l / 2); RepartoIntro.Letra(new Rect(c.x - 40, c.y - 32, 80, 62), n.ToString(), 34, Tema.TintaOscura);
            RepartoIntro.Letra(new Rect(r.x + 82, r.y + 6, r.width - 200, 32), Idioma.T("Nivel de repartidor"), 21, Tema.Tinta, 0, TextAnchor.MiddleLeft); var b = new Rect(r.x + 82, r.y + 44, r.width - 172, 16); Tema.Caja(b, Tema.Fondo, 7); if (parte > 0.01f) Tema.Caja(new Rect(b.x + 3, b.y + 3, (b.width - 6) * parte, b.height - 6), Color.Lerp(Morado, Color.white, sube), 5);
            // lo próximo que se abre
            RepartoGaraje.Adorno sig = null; foreach (var a in RepartoGaraje.Adornos) if (a.nivel > n && (sig == null || a.nivel < sig.nivel)) sig = a; if (sig == null) return; var q = new Vector2(r.xMax - 42, c.y); DiscoSitio(q, 50, sig.icono, Color.Lerp(sig.color, Tema.Panel, 0.35f)); Tema.Caja(new Rect(q.x + 2, q.y + 8, 32, 24), Tema.Fondo, 8); RepartoIntro.Letra(new Rect(q.x + 2, q.y + 6, 32, 26), sig.nivel.ToString(), 17, Tema.Tinta);
        }

        /// <summary>En «Más modos», debajo de la tarjeta del reparto: el garaje y por qué nivel se va.</summary>
        bool TarjetaGaraje(Rect r)
        {
            EstilosReparto(); int n = RepartoGaraje.NivelCon(RepartoGaraje.Xp, out float parte); bool puede = false; for (int i = 0; i < RepartoGaraje.Mejoras; i++) if (RepartoGaraje.Precio(i) is int p && p > 0 && p <= Progreso.Dinero) puede = true;
            bool va = Boton(new Rect(r.x + 6, r.y + 5, 220, r.height - 10), "Garaje", puede ? botonComprar : null, "garaje"); RepartoIntro.Letra(new Rect(r.x + 246, r.y, 60, r.height), n.ToString(), 26, Morado, 0, TextAnchor.MiddleLeft); var b = new Rect(r.x + 286, r.y + r.height / 2 - 6, 150, 13); Tema.Caja(b, Tema.Fondo, 6); if (parte > 0.01f) Tema.Caja(new Rect(b.x + 2, b.y + 2, (b.width - 4) * parte, b.height - 4), Morado, 4);
            for (int i = 0; i < 3; i++) { var t = RepartoGaraje.Leer(i); var c = new Vector2(r.x + 474 + i * 62, r.y + r.height / 2); Tema.Caja(new Rect(c.x - 22, c.y - 22, 44, 44), Tema.Fondo, 22); if (t.Parte > 0) Rueda(c, 20, t.Parte, Morado, 20, 4); IconoSitio(new Rect(c.x - 12, c.y - 12, 24, 24), t.icono, Tema.Crema); } return va;
        }
    }

    /// <summary>La furgoneta en una plataforma que gira, con lo que lleve puesto: la foto que enseña el garaje.</summary>
    public class EscaparateFurgo : MonoBehaviour
    {
        static EscaparateFurgo yo; Furgo f; Camera cam; RenderTexture rt; Transform plato; float hasta, giro, arrastre; int vestido = -1; bool activo = true; Color color;
        static readonly Color Fondo = new Color(0.075f, 0.19f, 0.24f, 1);

        public static Texture Vista(int paquete)
        {
            if (!yo) Crear(); yo.hasta = Time.unscaledTime + 0.25f; if (!yo.activo) yo.Activar(true); var c = Jugador.Local ? ColorJugador.De(Jugador.Local) : ColorJugador.Colores[0]; if (c != yo.color) { yo.color = c; yo.f.Pintar(c); } if (yo.vestido != paquete) { yo.vestido = paquete; RepartoGaraje.Vestir(yo.f, paquete); } return yo.rt;
        }
        public static void Girar(float g) { if (yo) yo.arrastre += g; }

        static void Crear()
        {
            yo = new GameObject("Escaparate del garaje").AddComponent<EscaparateFurgo>(); yo.transform.position = new Vector3(-900, -300, -900); yo.rt = new RenderTexture(960, 640, 24, RenderTextureFormat.ARGB32) { name = "Garaje", antiAliasing = 4 };
            yo.plato = new GameObject("Plato").transform; yo.plato.SetParent(yo.transform, false); var m = new Malla(); m.E(0).P(0).Cil(new Vector3(0, -0.22f, 0), 3.5f, 3.4f, 0.2f, 48, new Color(0.13f, 0.30f, 0.37f), new Color(0.17f, 0.37f, 0.45f)); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; m.En(new Vector3(Mathf.Cos(a) * 3.2f, -0.012f, Mathf.Sin(a) * 3.2f), -i * 15).Caja(Vector3.zero, new Vector3(0.28f, 0.02f, 0.42f), i % 2 == 0 ? new Color(0.95f, 0.68f, 0.18f) : new Color(0.08f, 0.10f, 0.12f)); }
            m.En(Vector3.zero, 0f).E(0).Cil(new Vector3(0, -0.4f, 0), 12, 12, 0.1f, 32, new Color(0.075f, 0.19f, 0.24f)); Malla.Copia(m.Hacer("Plato del garaje"), yo.plato, Vector3.zero, Quaternion.identity);
            yo.f = Furgo.Crear(null, ColorJugador.Colores[0]); Furgo.Todas.Remove(yo.f); yo.f.DeCine = true; yo.f.transform.SetParent(yo.plato, false); yo.f.transform.localPosition = Vector3.zero;
            yo.cam = new GameObject("Cámara").AddComponent<Camera>(); yo.cam.transform.SetParent(yo.transform, false); yo.cam.transform.localPosition = new Vector3(0, 3.5f, 9.2f); yo.cam.transform.LookAt(yo.transform.position + Vector3.up * 1.35f); yo.cam.fieldOfView = 34; yo.cam.nearClipPlane = 0.3f; yo.cam.farClipPlane = 40; yo.cam.clearFlags = CameraClearFlags.SolidColor; yo.cam.backgroundColor = Fondo; yo.cam.targetTexture = yo.rt; var era = RenderTexture.active; RenderTexture.active = yo.rt; GL.Clear(true, true, Fondo); RenderTexture.active = era;
            foreach (var (sitio, fuerza, tono) in new[] { (new Vector3(4, 6, 6), 2.1f, new Color(1f, 0.95f, 0.88f)), (new Vector3(-6, 4, 2), 1.2f, new Color(0.65f, 0.82f, 1f)), (new Vector3(0, 5, -6), 0.8f, new Color(1f, 0.75f, 0.5f)) }) { var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(yo.transform, false); l.transform.localPosition = sitio; l.type = LightType.Point; l.range = 18; l.intensity = fuerza; l.color = tono; }
        }
        void Activar(bool si) { activo = si; foreach (Transform h in transform) h.gameObject.SetActive(si); }
        void Update()
        {
            if (Time.unscaledTime > hasta) { if (activo) Activar(false); return; } giro += Time.unscaledDeltaTime * 22; plato.localRotation = Quaternion.Euler(0, giro + arrastre + 25, 0);
        }
        void OnDestroy() { if (rt) rt.Release(); if (yo == this) yo = null; }
    }
}
