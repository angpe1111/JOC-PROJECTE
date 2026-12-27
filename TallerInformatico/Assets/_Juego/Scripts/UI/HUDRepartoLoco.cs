using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Lo que se mueve en la pantalla del reparto: la cadena de trucos, las cuatro letras del modo loco, los potenciadores que se llevan puestos,
    /// las rayas de velocidad, la vida de los camiones y los retos según van avanzando.
    /// </summary>
    public partial class HUD
    {
        static readonly Color Fuego1 = Tema.Hex(0xFFD23C), Fuego2 = Tema.Hex(0xFF5A1F), Morado = Tema.Hex(0xB58CFF);
        /// <summary>Del amarillo al rojo y, a partir de x8, morado.</summary>
        static Color ColorCadena(int por) => por >= 8 ? Color.Lerp(Tema.Hex(0xE255FF), Fuego2, 0.5f + 0.5f * Mathf.Sin(Time.time * 9)) : Color.Lerp(Tema.Acento, Tema.Peligro, (por - 1) / 6f);

        /// <summary>La cadena: por cuánto se multiplica, lo que le queda, cuántos llevas y lo que van dando los últimos trucos.</summary>
        void Cadena(Reparto.Racha r, float x, float y)
        {
            float queda = Mathf.Clamp01((r.hasta - Time.time) / Reparto.DuraCombo); int por = Reparto.Por(r.combo); var c = new Vector2(x + 66, y - 74);
            if (r.combo > 1 && queda > 0)
            {
                float k = 1 + 0.5f * Mathf.Exp(-r.tTruco * 9), tiembla = Opciones.SinSacudidas ? 0 : Mathf.InverseLerp(3, 9, por) * 2.5f; var col = ColorCadena(por); c += new Vector2(Mathf.Sin(Time.time * 51), Mathf.Cos(Time.time * 43)) * tiembla;
                if (r.tTruco < 0.35f) { float u = r.tTruco / 0.35f, l = 120 + 70 * u; Tema.Caja(new Rect(c.x - l / 2, c.y - l / 2, l, l), Tema.ConAlfa(col, 0.35f * (1 - u)), l / 2); }
                Tema.Caja(new Rect(c.x - 62, c.y - 62, 124, 124), Tema.Hex(0x0B1A21, 0.78f), 62); Rueda(c, 55, queda, queda < 0.3f && Mathf.Repeat(Time.time * 6, 1) < 0.5f ? Color.white : col, 36, 10); RepartoIntro.Letra(new Rect(c.x - 100, c.y - 58, 200, 104), $"x{por}", Mathf.RoundToInt((por > 9 ? 50 : 58) * k), Tema.Tinta, -6, TextAnchor.MiddleCenter, 4);
                metrosSt.fontSize = 22; RepartoIntro.Letra(new Rect(c.x - 50, c.y + 20, 100, 30), r.combo.ToString(), 22, col, 0, TextAnchor.MiddleCenter, 2);
                if (r.tHito < 1.5f && r.palabra != null) { float e = 1 - Mathf.Pow(1 - Mathf.Clamp01(r.tHito / 0.16f), 3), a = Mathf.Clamp01((1.5f - r.tHito) * 4); RepartoIntro.Letra(new Rect(c.x + 74, c.y - 54, 700, 96), Idioma.T(r.palabra), Mathf.RoundToInt(66 * Mathf.Lerp(2, 1, e)), Tema.ConAlfa(col, a), -5, TextAnchor.MiddleLeft, 5); }
            }
            else if (r.tCierra < 1.7f) Remate(c, r.tCierra, Idioma.T("¡Cadena de {0}!", r.rotaDe), $"+{r.premio} €", Verde);
            else if (r.tRota < 1.4f) Remate(c + new Vector2(Mathf.Sin(Time.time * 60) * 6 * Mathf.Clamp01(1 - r.tRota * 3), 0), r.tRota, Idioma.T("¡Cadena rota!"), null, Tema.Peligro);
            int fila = 0; for (int i = r.lista.Count - 1; i >= 0; i--)
            {
                var p = r.lista[i]; float t = Time.time - p.cuando; if (t > 2.2f) break; float entra = 1 - Mathf.Pow(1 - Mathf.Clamp01(t / 0.16f), 3), a = Mathf.Clamp01((2.2f - t) * 2.5f) * (fila == 0 ? 1 : 0.7f - 0.12f * fila); float px = x - 340 * (1 - entra), py = y + fila * 48; string txt = Idioma.T(p.texto); propinaSt.normal.textColor = Tema.ConAlfa(Tema.Tinta, a); float an = propinaSt.CalcSize(new GUIContent(txt)).x; Tema.Caja(new Rect(px + 20, py + 4, an + 150, 38), Tema.Hex(0x0B1A21, 0.74f * a), 8); DiscoSitio(new Vector2(px + 23, py + 23), 44, p.icono, ColorCadena(p.por), a);
                GUI.Label(new Rect(px + 54, py, an + 10, 44), txt, propinaSt); propinaSt.normal.textColor = Tema.ConAlfa(Tema.Acento, a); GUI.Label(new Rect(px + 66 + an, py, 110, 44), $"+{p.euros} €", propinaSt); propinaSt.normal.textColor = Tema.Tinta; fila++;
            }
        }
        void Remate(Vector2 c, float t, string que, string cuanto, Color col)
        {
            float a = Mathf.Clamp01((1.5f - t) * 4) * Mathf.Clamp01(t * 14), k = Mathf.Lerp(1.6f, 1, 1 - Mathf.Pow(1 - Mathf.Clamp01(t / 0.16f), 3)); RepartoIntro.Letra(new Rect(c.x - 56, c.y - 50, 800, 60), que, Mathf.RoundToInt(42 * k), Tema.ConAlfa(col, a), -4, TextAnchor.MiddleLeft, 4); if (cuanto != null) RepartoIntro.Letra(new Rect(c.x - 56, c.y + 4, 500, 54), cuanto, Mathf.RoundToInt(44 * k), Tema.ConAlfa(Tema.Acento, a), -4, TextAnchor.MiddleLeft, 4);
        }

        /// <summary>Cuatro casillas que se van llenando de fuego. Con las cuatro, modo loco: lo que queda se ve en cuánto siguen encendidas.</summary>
        void BarraLoca(Reparto.Racha r, float cx, float y)
        {
            var f = r.f; bool va = f.tLoco > 0; float lleno = Mathf.Clamp01(va ? f.tLoco / Reparto.DuraLoco : r.loco); const float L = 54, S = 62; float x = cx - S * 2 + 4; string letras = Idioma.T("¡LOCO!").Trim('¡', '!'); bool dibujo = letras.Length != 4 || Idioma.DerechaAIzquierda; bool casi = !va && lleno > 0.78f;
            Tema.Caja(new Rect(x - 10, y - 8, S * 4 + 12, L + 16), Tema.Hex(0x0B1A21, va ? 0.85f : 0.62f), 18); if (casi || va) Tema.Marco(new Rect(x - 10, y - 8, S * 4 + 12, L + 16), Color.clear, Color.Lerp(Fuego1, Fuego2, 0.5f + 0.5f * Mathf.Sin(Time.time * (va ? 22 : 11))));
            for (int i = 0; i < 4; i++)
            {
                float parte = Mathf.Clamp01(lleno * 4 - i); float salta = va ? Mathf.Abs(Mathf.Sin(Time.time * 9 - i * 0.7f)) * 9 : casi && parte > 0 ? Mathf.Abs(Mathf.Sin(Time.time * 6 - i * 0.6f)) * 3 : 0; var q = new Rect(x + i * S, y - salta, L, L); Tema.Caja(q, Tema.Hex(0x16303B), 11);
                if (parte > 0) { float h = (L - 6) * parte; Tema.Caja(new Rect(q.x + 3, q.yMax - 3 - h, L - 6, h), va ? Color.Lerp(Fuego1, Fuego2, 0.5f + 0.5f * Mathf.Sin(Time.time * 14 + i)) : Color.Lerp(Fuego2, Fuego1, parte >= 1 ? 0.55f : parte * 0.4f), 8); }
                var tinta = parte > 0.55f ? Tema.TintaOscura : Tema.Hex(0x6E94A2); if (dibujo) Tema.Icono(new Rect(q.x + 11, q.y + 10, 32, 32), "llama", tinta); else { matriculaSt.fontSize = 38; matriculaSt.normal.textColor = tinta; GUI.Label(new Rect(q.x - 10, q.y - 1, L + 20, L), letras[i].ToString(), matriculaSt); matriculaSt.fontSize = 76; matriculaSt.normal.textColor = Tema.TintaOscura; }
            }
        }

        /// <summary>Lo que se lleva puesto, con lo que le queda a cada cosa.</summary>
        void Puestos(Furgo f, float x, float y, bool columna)
        {
            int n = 0; void Uno(int p, float queda) { if (queda <= 0) return; var c = new Vector2(x + (columna ? 0 : n * 86), y - (columna ? n * 86 : 0)); var col = Reparto.ColorPoder(p); bool acaba = queda < 2 && Mathf.Repeat(queda * 4, 1) < 0.5f; Tema.Caja(new Rect(c.x - 39, c.y - 39, 78, 78), Tema.Hex(0x0B1A21, 0.75f), 39); Rueda(c, 34, queda / Reparto.DuraPoder[p], acaba ? Color.white : col, 26, 7); DiscoSitio(c, 52, Reparto.IconosPoder[p], acaba ? Color.white : col); n++; }
            Uno((int)Reparto.Poder.Overclock, f.tOver); Uno((int)Reparto.Poder.Gigante, f.tGigante); Uno((int)Reparto.Poder.Iman, f.tIman); Uno((int)Reparto.Poder.Doble, f.tDoble); Uno((int)Reparto.Poder.Escudo, f.tEscudo);
        }

        static Texture2D rayaVel; static readonly float[] azarRaya = new float[40];
        /// <summary>Rayas hacia los bordes con el turbo, y el borde caliente en modo loco. Sin destellos.</summary>
        void Rayas(Furgo f, Rect z)
        {
            bool loco = f.tLoco > 0; float fuerza = Mathf.Clamp01((f.Rapidez - 17) / 7) * (f.turbo > 0 ? 1 : 0.35f); if (loco) fuerza = Mathf.Max(fuerza, 0.7f); if (f.tLoco > 0 && f.tLoco < 0.5f) fuerza *= f.tLoco * 2;
            if (loco) { float a = 0.34f * Mathf.Clamp01(f.tLoco * 2) * (0.85f + 0.15f * Mathf.Sin(Time.time * 8)); Borde(z, Tema.ConAlfa(Fuego2, a)); } if (fuerza < 0.05f || Opciones.SinSacudidas) return;
            if (!rayaVel) { rayaVel = new Texture2D(32, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; for (int x = 0; x < 32; x++) for (int y = 0; y < 4; y++) rayaVel.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(x / 31f, 1.4f) * (y == 0 || y == 3 ? 0.35f : 1))); rayaVel.Apply(); for (int i = 0; i < azarRaya.Length; i++) azarRaya[i] = Random.value; }
            var c = new Vector2(z.x + z.width / 2, z.height * 0.46f); float radio = Mathf.Sqrt(z.width * z.width + z.height * z.height) / 2; GUI.BeginGroup(z); c.x -= z.x; var antes = GUI.color;
            for (int i = 0; i < azarRaya.Length; i++) { float h = azarRaya[i], t = Mathf.Repeat(Time.time * (1.7f + h) + h * 7, 1), an = (i + h * 0.8f) * 360f / azarRaya.Length; float d = Mathf.Lerp(0.62f, 1.05f, t) * radio, l = Mathf.Lerp(80, 260, t); var m = GUI.matrix; Tema.Girar(an, c); GUI.color = Tema.ConAlfa(loco ? Color.Lerp(Fuego1, Fuego2, h) : Color.white, (loco ? 0.55f : 0.26f) * fuerza * Mathf.Clamp01(t * 4) * Mathf.Clamp01((1 - t) * 5)); GUI.DrawTexture(new Rect(c.x + d, c.y - 2, l, 3 + h * 4), rayaVel); GUI.matrix = m; }
            GUI.color = antes; GUI.EndGroup();
        }
        static Texture2D bordeTex;
        static void Borde(Rect z, Color c)
        {
            if (!bordeTex) { const int N = 64; bordeTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = (x + 0.5f) / N * 2 - 1, v = (y + 0.5f) / N * 2 - 1, d = Mathf.Sqrt(u * u * 0.9f + v * v * 0.9f); bordeTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.InverseLerp(0.62f, 1.3f, d), 1.4f))); } bordeTex.Apply(); }
            var a = GUI.color; GUI.color = c; GUI.DrawTexture(z, bordeTex); GUI.color = a;
        }

        /// <summary>Lo que avanza un reto, un momento; y los primeros segundos, los tres.</summary>
        void RetosEnMarcha(GestorPartida gp, float x, float y)
        {
            float t = Time.time - RepartoGaraje.CuandoUltimo; if (gp.Fase == GestorPartida.Estado.CuentaAtras || gp.Aguantado < 5) { float a = gp.Fase == GestorPartida.Estado.CuentaAtras ? 1 : Mathf.Clamp01((5 - gp.Aguantado) * 2.5f); for (int i = 0; i < 3; i++) FilaReto(RepartoGaraje.Leer(i), x - 460 * (1 - Mathf.Clamp01(a)), y + i * 66, 440, a); return; }
            if (t < 2.6f && RepartoGaraje.Ultimo != null) { float a = Mathf.Clamp01(t * 7) * Mathf.Clamp01((2.6f - t) * 4); FilaReto(RepartoGaraje.Ultimo, x - 60 * (1 - a), y, 440, a); }
        }
        void FilaReto(RepartoGaraje.Reto r, float x, float y, float an, float alfa, bool hecho = false)
        {
            var antes = GUI.color; GUI.color = new Color(1, 1, 1, alfa); var q = new Rect(x, y, an, 60); Tema.Caja(q, Tema.Hex(0x0B1A21, 0.80f * alfa), 12); DiscoSitio(new Vector2(x + 32, y + 30), 44, hecho ? "hecho" : r.icono, hecho ? Verde : Morado, alfa); sitioSt.fontSize = 20; Ajustada(new Rect(x + 64, y + 5, an - 160, 28), r.texto, sitioSt); sitioSt.fontSize = 24;
            var b = new Rect(x + 64, y + 38, an - 160, 11); Tema.Caja(b, Tema.Fondo, 5); if (r.Parte > 0) Tema.Caja(new Rect(b.x + 2, b.y + 2, (b.width - 4) * r.Parte, b.height - 4), hecho ? Verde : Morado, 3); RepartoIntro.Letra(new Rect(q.xMax - 92, y + 2, 84, 30), $"{r.va}/{r.meta}", 19, Tema.ConAlfa(Tema.Tinta, alfa), 0, TextAnchor.MiddleRight); RepartoIntro.Letra(new Rect(q.xMax - 92, y + 29, 84, 28), $"+{r.premio} €", 18, Tema.ConAlfa(Tema.Acento, alfa), 0, TextAnchor.MiddleRight); GUI.color = antes;
        }
    }
}
