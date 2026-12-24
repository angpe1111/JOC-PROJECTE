using System;
using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Avisos con dibujos en vez de palabras: "[llama] B4 [flecha] [p:Extintor]" sale como una llama, B4, una flecha y la foto del
    /// extintor. [dibujo] es uno de Resources/UI, [p:pieza] la foto de esa pieza y [t:acción] la tecla que tenga puesta quien lo lee.
    /// Viajan como un texto cualquiera: llegan igual por la red y no hay que traducirlos.
    /// </summary>
    public static class AvisoDibujos
    {
        struct Trozo { public string texto; public IconoDe.Cosa que; public Teclas.Accion? tecla; }
        static readonly Dictionary<string, List<Trozo>> leidos = new Dictionary<string, List<Trozo>>();
        static GUIStyle letra, letraTecla;

        public static bool Es(string s) => s != null && s.IndexOf('[') >= 0 && Leer(s).Exists(t => t.texto == null);

        static List<Trozo> Leer(string s)
        {
            if (leidos.TryGetValue(s, out var l)) return l;
            if (leidos.Count > 200) leidos.Clear();   // los que llevan puntos cambian mucho
            l = new List<Trozo>();
            int ini = 0;
            void Texto(int hasta) { var t = s.Substring(ini, hasta - ini).Trim(); if (t.Length > 0) l.Add(new Trozo { texto = t }); }
            for (int i = 0; i < s.Length; i++)
            {
                int fin = s[i] == '[' ? s.IndexOf(']', i) : -1;
                if (fin < 0 || !Uno(s.Substring(i + 1, fin - i - 1), out var t)) continue;   // un corchete normal (en un nombre, por ejemplo)
                Texto(i);
                l.Add(t);
                i = fin; ini = fin + 1;
            }
            Texto(s.Length);
            return leidos[s] = l;
        }

        static bool Uno(string n, out Trozo t)
        {
            t = default;
            if (n.StartsWith("t:")) { bool vale = Enum.TryParse(n.Substring(2), out Teclas.Accion a); t.tecla = a; return vale; }
            if (n.StartsWith("p:"))
            {
                n = n.Substring(2);
                var gp = GestorPartida.Instancia;
                var d = gp ? gp.catalogoObjetos.Find(o => o && o.nombre == n) : null;
                if (d) t.que = d; else t.texto = Idioma.T(n);
                return true;
            }
            if (n.Length == 0 || !Tema.Dibujo(n)) return false;
            t.que = IconoDe.Dibujo(n, ColorDe(n));
            return true;
        }

        static Color ColorDe(string dibujo)
        {
            switch (dibujo)
            {
                case "llama": return Tema.Hex(0xFF8A2A);
                case "hecho": return Tema.Ok;
                case "aviso": case "cruz": case "bateria": return Tema.Peligro;
                case "gente": case "hackear": case "gota": return Tema.Info;
                case "rayo": case "corona": return Tema.Acento;
                case "caja": return Tema.Hex(0xD9A25C);
                case "flecha": return Tema.Apagado;
                default: return Tema.Tinta;
            }
        }

        static float Ancho(Trozo t, float alto) =>
            t.tecla != null ? Mathf.Max(alto * 0.8f, letraTecla.CalcSize(new GUIContent(Tecla(t))).x + alto * 0.35f)
            : t.texto != null ? letra.CalcSize(new GUIContent(t.texto)).x
            : t.que.pieza ? alto : alto * 0.66f;
        static string Tecla(Trozo t) => Teclas.Nombre(Teclas.Tecla(0, t.tecla.Value));

        /// <summary>Lo escribe en una fila de ese alto, a partir de x y centrado en cy. Devuelve lo que ocupa.</summary>
        public static float Fila(float x, float cy, float alto, string s, float alfa = 1f, bool soloMedir = false)
        {
            if (letra == null)
            {
                letra = Tema.Texto(28, Tema.Tinta, true, TextAnchor.MiddleLeft);
                letraTecla = Tema.Texto(22, Tema.TintaOscura, true, TextAnchor.MiddleCenter);
            }
            letra.fontSize = Mathf.RoundToInt(alto * 0.5f); letraTecla.fontSize = Mathf.RoundToInt(alto * 0.4f);
            float ini = x, hueco = alto * 0.22f;
            foreach (var t in Leer(s))
            {
                float an = Ancho(t, alto);
                if (soloMedir) { }
                else if (t.tecla != null)
                {
                    var r = new Rect(x, cy - alto * 0.4f, an, alto * 0.8f);
                    Tema.Tecla(r, false);
                    GUI.Label(new Rect(r.x, r.y - 2, r.width, r.height - 2), Tecla(t), letraTecla);
                }
                else if (t.texto != null) GUI.Label(new Rect(x, cy - alto / 2, an + 4, alto), t.texto, letra);
                else if (t.que.pieza) Tema.Foto(new Rect(x, cy - alto / 2, alto, alto), t.que.pieza, alfa);
                else Tema.Icono(new Rect(x, cy - alto * 0.33f, alto * 0.66f, alto * 0.66f), t.que.icono, Tema.ConAlfa(t.que.color, alfa));
                x += an + hueco;
            }
            return x - ini - hueco;
        }

        /// <summary>El aviso del centro de la pantalla, en su placa.</summary>
        public static void Grande(Vector2 c, string s)
        {
            if (Event.current.type != EventType.Repaint) return;
            const float alto = 56;
            float an = Fila(0, 0, alto, s, 1f, true);
            Tema.Placa(new Rect(c.x - an / 2 - 26, c.y - 36, an + 52, 72), Tema.ConAlfa(Tema.Panel, 0.95f), true);
            Fila(c.x - an / 2, c.y, alto, s);
        }
    }
}
