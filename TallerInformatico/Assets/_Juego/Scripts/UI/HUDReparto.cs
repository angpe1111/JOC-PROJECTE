using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// «Reparto loco» en pantalla: el reloj en una matrícula, el dinero en un taxímetro, la tarjeta del encargo, el turbo, las propinas
    /// encadenadas, la aguja de arreglar, el plano de la ciudad con el camino y, al acabar, el carné con la nota.
    /// Con dos en el mismo teclado cada mitad lleva lo suyo; el reloj, el dinero y el plano son de los dos.
    /// </summary>
    public partial class HUD
    {
        GUIStyle matriculaSt, eurosSt, notaReSt, metrosSt, propinaSt, velocidadSt, kmSt, sitioSt, selloSt; float eurosVistos; bool conCadena; Texture2D plano; static readonly List<Vector2> sinRuta = new List<Vector2>();
        static readonly Color Azulon = Tema.Hex(0x1D4E9E), Verde = Tema.Hex(0x5BE08A);

        void EstilosReparto()
        {
            EstilosContrarreloj(); EstilosTeclas(); if (matriculaSt != null) return;
            matriculaSt = Tema.Texto(76, Tema.TintaOscura, true, TextAnchor.MiddleCenter); eurosSt = Tema.Texto(60, Tema.Acento, true, TextAnchor.MiddleRight); notaReSt = Tema.Texto(26, Tema.Tinta, true, TextAnchor.MiddleCenter); metrosSt = Tema.Texto(20, Tema.Tinta, true, TextAnchor.MiddleCenter);
            propinaSt = Tema.Texto(26, Tema.Tinta, true, TextAnchor.MiddleLeft); velocidadSt = Tema.Texto(52, Tema.Tinta, true, TextAnchor.MiddleCenter); kmSt = Tema.Texto(16, Tema.Apagado, true, TextAnchor.MiddleCenter); sitioSt = Tema.Texto(24, Tema.Tinta, true, TextAnchor.MiddleLeft); selloSt = Tema.Texto(150, Tema.Peligro, true, TextAnchor.MiddleCenter);
            foreach (var s in new[] { matriculaSt, eurosSt, velocidadSt, propinaSt, metrosSt, notaReSt, selloSt }) { s.wordWrap = false; s.clipping = TextClipping.Overflow; }
        }
        /// <summary>Los iconos de la calle que no están en los menús (farmacia, helado, pan...) salen de la imagen de la ciudad.</summary>
        static void IconoSitio(Rect r, string nombre, Color c)
        {
            if (Tema.Dibujo(nombre)) { Tema.Icono(r, nombre, c); return; } var t = Malla.Pintura ? Malla.Pintura.mainTexture : null; if (!t) return; var antes = GUI.color; GUI.color = antes * c; GUI.DrawTextureWithTexCoords(r, t, CiudadLetras.Icono(nombre), true); GUI.color = antes;
        }
        static void DiscoSitio(Vector2 c, float lado, string icono, Color color, float alfa = 1)
        {
            var r = new Rect(c.x - lado / 2, c.y - lado / 2, lado, lado); Tema.Caja(new Rect(r.x - 2, r.y - 2, lado + 4, lado + 4), Tema.Hex(0x05090B, 0.6f * alfa), lado / 2 + 2); Tema.Caja(r, Tema.ConAlfa(color, alfa), lado / 2); float l = lado * 0.62f; IconoSitio(new Rect(c.x - l / 2, c.y - l / 2, l, l), icono, Tema.ConAlfa(Tema.TintaOscura, alfa));
        }

        void PantallaReparto(GestorPartida gp, float W, float H)
        {
            EstilosReparto(); var re = Reparto.Instancia; bool pinta = Event.current.type == EventType.Repaint;
            if (RepartoIntro.EnMarcha) { eurosVistos = 0; if (pinta) RepartoIntro.Instancia.Dibujar(W, H); return; }
            if (gp.Fase == GestorPartida.Estado.Fin) { if (garaje) PaginaGaraje(gp, W, H, () => garaje = false); else FinReparto(gp, re, W, H); return; } garaje = false;
            if (!pinta || !Ciudad.Instancia) return; bool dos = JugadoresLocales.Segundo && !JugadoresLocales.Compartida, todosEnEscena = true;
            foreach (var j in Jugador.Todos)
            {
                if (!j || !j.EsPropio || !j.camara || !j.camara.enabled) continue; var f = Furgo.De(j); if (!f) continue; var cr = j.camara.rect; var zona = new Rect(cr.x * W, 0, cr.width * W, H);
                if (CentroPatasArriba.EscenaDe(f)) { EscenaCentro(zona, H); continue; } todosEnEscena = false; Conductor(gp, re, j, f, zona, dos ? 0.8f : 1, dos && j != Jugador.Local);
            }
            if (dos) Tema.Caja(new Rect(W / 2 - 3, 0, 6, H), Tema.Fondo, 0); if (todosEnEscena && !dos) return;
            RelojReparto(gp, re, dos ? W / 2 - 160 : 24, 20); EurosReparto(re, W - 334, 20); PlanoReparto(re, dos ? new Rect(W / 2 - 160, H - 270, 320, 256) : new Rect(W - 384, H - 312, 360, 288));
            RetosEnMarcha(gp, 24, dos ? 20 : 146); Cuenta321(gp, W, H); if (gp.Fase == GestorPartida.Estado.CuentaAtras) Truco(W, dos ? 150 : 40);
        }
        static readonly (string icono, string texto)[] trucos = { ("llama", "Derrapa, salta y roza coches: llenas el turbo y las letras"), ("turbo", "Con el turbo puesto, los coches salen volando"), ("reloj", "Pisa el gas justo en el ¡YA! y sales disparado"), ("patata", "Embiste a la competencia y suelta lo que ha robado"), ("moneda", "Al furgón de oro, ni agua: cada golpe es pasta"), ("fragil", "El paquete frágil paga el doble si llega entero"), ("bomba", "¿Batería hinchada? Corre, que explota") };
        /// <summary>Un consejo distinto en cada tres, dos, uno.</summary>
        void Truco(float W, float y)
        {
            var (icono, texto) = trucos[Mathf.Max(0, Reparto.Rondas - 1) % trucos.Length]; string s = Idioma.T(texto); sitioSt.fontSize = 28; float an = Mathf.Min(W * 0.6f, sitioSt.CalcSize(new GUIContent(s)).x + 120); var r = new Rect(W / 2 - an / 2, y, an, 70); Tema.Caja(r, Tema.Hex(0x0B1A21, 0.86f), 18); DiscoSitio(new Vector2(r.x + 40, r.y + 35), 48, icono, Fuego1); Ajustada(new Rect(r.x + 78, r.y + 14, an - 96, 42), s, sitioSt); sitioSt.fontSize = 24;
        }

        // ================================================================ reloj y dinero
        /// <summary>Una matrícula: la banda azul con el reloj y el tiempo que queda. En los últimos diez segundos late en rojo.</summary>
        void RelojReparto(GestorPartida gp, Reparto re, float x, float y)
        {
            float queda = gp.Fase == GestorPartida.Estado.CuentaAtras ? Reparto.Empieza : Mathf.Max(0, gp.Restante); bool poco = queda < 10 && gp.Jugando; float late = poco ? 1 - Mathf.Repeat(queda, 1) : 0, k = 1 + (poco ? 0.07f * Mathf.Exp(-(1 - late) * 6) : 0) + 0.10f * Mathf.Exp(-re.TSuma * 7); var antes = GUI.matrix; var c = new Vector2(x + 150, y + 52); GUI.matrix = antes * Matrix4x4.TRS(c, Quaternion.identity, Vector3.one * k) * Matrix4x4.TRS(-c, Quaternion.identity, Vector3.one);
            var r = new Rect(x, y, 300, 104); Tema.Caja(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 12), Tema.Hex(0x05090B, 0.55f), 16); Tema.Caja(r, poco ? Color.Lerp(Tema.Crema, Tema.Hex(0xF08A74), late) : Tema.Crema, 12); Tema.Caja(new Rect(r.x + 5, r.y + 5, r.width - 10, r.height - 10), Tema.TintaOscura, 9); Tema.Caja(new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - 16), poco ? Color.Lerp(Tema.Crema, Tema.Hex(0xF4A390), late) : Tema.Crema, 7);
            Tema.Caja(new Rect(r.x + 8, r.y + 8, 56, r.height - 16), Azulon, 7); Tema.Icono(new Rect(r.x + 18, r.y + 34, 36, 36), "reloj", Tema.Hex(0xFFD75E)); int s = Mathf.CeilToInt(queda); matriculaSt.normal.textColor = poco ? Tema.Hex(0xB3271B) : Tema.TintaOscura;
            GUI.Label(new Rect(r.x + 64, r.y + 2, r.width - 74, r.height - 6), poco ? $"{Mathf.Floor(queda * 10) / 10:0.0}" : $"{s / 60}:{s % 60:00}", matriculaSt); GUI.matrix = antes;
            if (re.TSuma < 1.4f) { float a = Mathf.Clamp01((1.4f - re.TSuma) * 3), sube = 26 * Mathf.Sqrt(re.TSuma / 1.4f); RepartoIntro.Letra(new Rect(x + 306, y + 20 - sube, 150, 70), $"+{re.SumaReloj}", 58, Tema.ConAlfa(Verde, a), 0, TextAnchor.MiddleLeft, 4); }
        }
        /// <summary>El taxímetro: lo que se lleva ganado y cuánto falta para la letra siguiente del carné.</summary>
        void EurosReparto(Reparto re, float x, float y)
        {
            if (GestorPartida.Instancia.Fase == GestorPartida.Estado.CuentaAtras) eurosVistos = 0; eurosVistos = Mathf.MoveTowards(eurosVistos, re.Euros, Time.deltaTime * Mathf.Max(12, Mathf.Abs(re.Euros - eurosVistos) * 5)); int n = Reparto.Nota(re.Euros), filas = re.Cuentas.Count > 1 ? re.Cuentas.Count : 0; var r = new Rect(x, y, 310, 148 + filas * 30); Tema.Placa(r, Tema.Panel); Tema.Ranura(new Rect(r.x + 12, r.y + 10, r.width - 24, 76), Tema.Hex(0x120B06, 0.95f));
            Tema.Icono(new Rect(r.x + 24, r.y + 28, 40, 40), "moneda", Tema.Acento); bool sube = eurosVistos < re.Euros - 0.5f; eurosSt.normal.textColor = sube ? Tema.Hex(0xFFE9B0) : Tema.Acento; GUI.Label(new Rect(r.x + 60, r.y + 8, r.width - 86, 78), $"{Mathf.RoundToInt(eurosVistos)} €", eurosSt);
            // D C B A S: se van encendiendo
            float ax = r.x + 24, an = r.width - 48; float lleno = n >= 4 ? 1 : (n + Mathf.InverseLerp(Reparto.Notas[n], Reparto.Notas[Mathf.Min(4, n + 1)], re.Euros)) / 4f; Tema.Caja(new Rect(ax + 16, r.y + 111, an - 32, 8), Tema.Fondo, 4); Tema.Caja(new Rect(ax + 16, r.y + 111, (an - 32) * lleno, 8), Tema.Acento, 4);
            for (int i = 0; i < 5; i++) { float cx = ax + 16 + (an - 32) * i / 4f, l = i == n ? 38 : 30; bool ya = i <= n; Tema.Caja(new Rect(cx - l / 2 - 2, r.y + 115 - l / 2 - 2, l + 4, l + 4), Tema.Fondo, 9); Tema.Caja(new Rect(cx - l / 2, r.y + 115 - l / 2, l, l), i == n ? Tema.Acento : ya ? Tema.Hex(0x8A6A26) : Tema.PanelAlto, 7); notaReSt.normal.textColor = i == n ? Tema.TintaOscura : ya ? Tema.Crema : Tema.Apagado; notaReSt.fontSize = i == n ? 26 : 19; GUI.Label(new Rect(cx - l / 2, r.y + 114 - l / 2, l, l), Reparto.Letras[i], notaReSt); }
            for (int i = 0; i < filas; i++) { var c = re.Cuentas[i]; var j = Reparto.DeId(c.id); float fy = r.y + 142 + i * 30; Tema.Caja(new Rect(ax, fy + 6, 16, 16), j ? ColorJugador.De(j) : Tema.Apagado, 4); GUI.Label(new Rect(ax + 26, fy, 120, 28), j && j.red ? Nombre(j) : $"J{i + 1}", equipoSt ?? normal); derechaPeq.normal.textColor = Tema.Tinta; GUI.Label(new Rect(ax + 100, fy, an - 100, 28), $"{c.euros} €", derechaPeq); }
        }
        static string Nombre(Jugador j) => j.red ? j.red.nombre.Value.ToString() : Personajes.Nombres[Personajes.Valido(j.Personaje)];

        // ================================================================ lo de cada uno
        /// <summary>Con la pantalla partida, a la derecha va todo del revés: el plano está en medio y a cada uno le tapa un lado.</summary>
        void Conductor(GestorPartida gp, Reparto re, Jugador j, Furgo f, Rect zona, float k, bool espejo)
        {
            var racha = re.RachaDe(f); conCadena = racha != null && (racha.combo > 1 || racha.lista.Count > 0); Rayas(f, zona); Senales(re, j, f, zona, k); Camiones(re, j, f, zona, k); foreach (var g in re.Globos) Sube(j, g, zona, k);
            var antes = GUI.matrix; GUI.matrix = antes * Matrix4x4.TRS(new Vector3(zona.x, 0, 0), Quaternion.identity, new Vector3(k, k, 1)); float W = zona.width / k, H = zona.height / k;
            float cx = k < 1 ? espejo ? 453 : 747 : W / 2; Tarjeta(re, j, f, espejo ? W - 494 : 24, H - 176); Velocimetro(f, cx, H - 28); Puestos(f, cx + 178, H - 74, k < 1); if (racha != null) { BarraLoca(racha, cx, H - 244); Cadena(racha, 24, H * (k < 1 ? 0.40f : 0.34f) + (k < 1 ? 0 : 40)); Aguja(re, j, f, racha, W, H); } foreach (var a in re.Avisos) if (!a.f || a.f == f) { Avisar(a, W, H); break; }
            if (gp.Jugando && gp.Aguantado < 16 && Reparto.Rondas < 3 && re.AveriaDe(f) == null) Chuletas(j, cx, H - (k < 1 ? 412 : 322), Mathf.Clamp01(16 - gp.Aguantado)); GUI.matrix = antes;
        }

        /// <summary>Los iconos sobre los sitios. Lo que toca se queda pegado al borde cuando no se ve; lo demás, solo si está delante.</summary>
        void Senales(Reparto re, Jugador j, Furgo f, Rect zona, float k)
        {
            var mio = re.De(j); int meta = re.Destino(f, out _); var ci = Ciudad.Instancia;
            void Una(int sitio, string icono, Color color, bool fija, float paciencia)
            {
                var s = ci.sitios[sitio]; float d = Vector2.Distance(new Vector2(s.parada.x, s.parada.z), f.Plano); if (d < 7) return; var p = j.camara.WorldToViewportPoint(Ciudad.AlMundo(s.parada) + Vector3.up * 5.2f); bool dentro = p.z > 0 && p.x > 0.05f && p.x < 0.95f && p.y > 0.24f && p.y < 0.80f; if (!dentro && !fija) return;
                var q = new Vector2(p.x - 0.5f, p.y - 0.5f); if (p.z < 0) q = -q; if (!dentro) { if (q.sqrMagnitude < 1e-4f) q = Vector2.down; if (p.z < 0 && Mathf.Abs(q.x) < 0.2f) q.x = Mathf.Sign(q.x) * 0.2f; q.x = Mathf.Clamp(q.x * (p.z < 0 ? 9 : 1), -0.44f, 0.44f); q.y = Mathf.Clamp(q.y, -0.10f, conCadena && q.x < 0 ? -0.09f : 0.24f); }
                var c = new Vector2(zona.x + (0.5f + q.x) * zona.width, (0.5f - q.y) * zona.height); float l = (fija ? 62 : Mathf.Lerp(54, 34, Mathf.InverseLerp(15, 110, d))) * k; if (fija) l *= 1 + 0.05f * Mathf.Sin(Time.time * 6);
                if (!dentro) { var an = GUI.matrix; Tema.Girar(q.x > 0 ? 0 : 180, c); GUI.color = color; GUI.DrawTexture(new Rect(c.x + l * 0.52f, c.y - 13 * k, 26 * k, 26 * k), flecha); GUI.color = Color.white; GUI.matrix = an; }
                if (paciencia < 1 && fija) { Tema.Caja(new Rect(c.x - l / 2 - 6, c.y - l / 2 - 6, l + 12, l + 12), Tema.Fondo, l / 2 + 6); Rueda(c, l / 2 + 3, paciencia, paciencia > 0.52f ? Tema.Ok : paciencia > 0.24f ? Tema.Acento : Tema.Peligro, 28, 6 * k); } DiscoSitio(c, l, icono, color);
                if (fija) { metrosSt.fontSize = Mathf.RoundToInt(21 * k); RepartoIntro.Letra(new Rect(c.x - 80, c.y + l / 2 + 4, 160, 26), $"{Mathf.RoundToInt(d)} m", Mathf.RoundToInt(22 * k), Tema.Tinta, 0, TextAnchor.MiddleCenter, 2); }
            }
            foreach (var e in re.Todos)
            {
                if (e.de == Reparto.Id(j)) { if (e.tipo == Reparto.Tipo.Bomba && e.Paciencia < 0.4f) Tema.Marco(new Rect(zona.x + 8, 8, zona.width - 16, zona.height - 16), Color.clear, Tema.ConAlfa(Tema.Peligro, 0.35f + 0.35f * Mathf.Sin(Time.time * 18))); for (int i = 0; i < 3; i++) if (e.Parada(i) != Reparto.NoHay) Una(e.Parada(i), ci.sitios[e.Parada(i)].icono, Verde, true, e.tipo == Reparto.Tipo.Centro ? 1 : e.Paciencia); }
                else if (e.Libre && (mio == null || e.tipo == Reparto.Tipo.Averia || e.tipo == Reparto.Tipo.Centro)) Una(e.origen, Reparto.IconoDeTipo(e.tipo), Reparto.ColorDe(e.tipo), mio == null && (e.origen == meta || e.tipo == Reparto.Tipo.Centro), 1);
            }
        }
        /// <summary>Encima de la competencia y del furgón de oro: su dibujo, la vida y, si no se ven, hacia dónde están.</summary>
        void Camiones(Reparto re, Jugador j, Furgo f, Rect zona, float k)
        {
            foreach (var m in re.Moviles)
            {
                float d = Vector2.Distance(m.pos, f.Plano); if (d > 95 || m.pos == Vector2.zero) continue; bool oro = m.clase == Reparto.Oro; var p = j.camara.WorldToViewportPoint(Ciudad.AlMundo(new Vector3(m.pos.x, Ciudad.Instancia.Suelo(m.pos.x, m.pos.y) + 4.6f, m.pos.y))); bool dentro = p.z > 0 && p.x > 0.04f && p.x < 0.96f && p.y > 0.2f && p.y < 0.86f; var col = oro ? Fuego1 : Tema.Peligro;
                var q = new Vector2(p.x - 0.5f, p.y - 0.5f); if (!dentro) { if (p.z < 0) { q = -q; if (Mathf.Abs(q.x) < 0.2f) q.x = q.x < 0 ? -0.2f : 0.2f; } q.x = Mathf.Clamp(q.x * (p.z < 0 ? 9 : 1), -0.44f, 0.44f); q.y = conCadena && q.x < 0 ? -0.17f : Mathf.Clamp(q.y, 0.02f, 0.18f); }
                var c = new Vector2(zona.x + (0.5f + q.x) * zona.width, (0.5f - q.y) * zona.height); float l = (dentro ? Mathf.Lerp(66, 44, Mathf.InverseLerp(12, 80, d)) : 46) * k; if (oro) l *= 1 + 0.06f * Mathf.Sin(Time.time * 9);
                if (!dentro) { var an = GUI.matrix; Tema.Girar(q.x > 0 ? 0 : 180, c); GUI.color = col; GUI.DrawTexture(new Rect(c.x + l * 0.52f, c.y - 11 * k, 22 * k, 22 * k), flecha); GUI.color = Color.white; GUI.matrix = an; }
                DiscoSitio(c, l, oro ? "moneda" : "patata", col); if (!dentro) continue; int tope = oro ? Reparto.VidaOro : Reparto.VidaRival; float w = 18 * k; for (int i = 0; i < tope; i++) { var b = new Rect(c.x + (i - tope / 2f) * w + 2, c.y + l / 2 + 7, w - 4, 11 * k); Tema.Caja(new Rect(b.x - 2, b.y - 2, b.width + 4, b.height + 4), Tema.Fondo, 4); Tema.Caja(b, i < m.vida ? col : Tema.Hex(0x33505C), 3); }
            }
        }
        /// <summary>Un aro hecho de rayitas: lleno hasta 'f', empezando arriba.</summary>
        static void Rueda(Vector2 c, float radio, float f, Color color, int n, float grueso)
        {
            int hasta = Mathf.CeilToInt(n * Mathf.Clamp01(f)); float an = radio * Mathf.PI * 2 / n + 1.5f; for (int i = 0; i < hasta; i++) { var m = GUI.matrix; Tema.Girar((i + 0.5f) * 360f / n, c); Tema.Caja(new Rect(c.x - an / 2, c.y - radio - grueso / 2, an, grueso), color, 0); GUI.matrix = m; }
        }
        void Sube(Jugador j, Reparto.Globo g, Rect zona, float k)
        {
            var p = j.camara.WorldToViewportPoint(g.p + Vector3.up * (0.4f + g.t * 1.3f)); if (p.z < 0.5f || p.x < 0 || p.x > 1) return; float a = Mathf.Clamp01((1.5f - g.t) * 3), t = Mathf.Lerp(1.5f, 1, Mathf.Clamp01(g.t * 7)) * k; var c = new Vector2(zona.x + p.x * zona.width, (1 - p.y) * zona.height); int tam = Mathf.RoundToInt(34 * t); if (g.icono != null) DiscoSitio(new Vector2(c.x - 62 * t, c.y), 40 * t, g.icono, g.color, a); RepartoIntro.Letra(new Rect(c.x - 36 * t, c.y - 30, 300, 60), g.texto, tam, Tema.ConAlfa(g.color, a), 0, TextAnchor.MiddleLeft, 3);
        }

        /// <summary>La tarjeta de abajo: la foto de lo que se lleva, adónde y la paciencia de quien espera, con su cara. Sin encargo, el que toca recoger.</summary>
        void Tarjeta(Reparto re, Jugador j, Furgo f, float x, float y)
        {
            var e = re.De(j); var ci = Ciudad.Instancia; int meta = re.Destino(f, out bool lleva); if (meta < 0 || meta >= ci.sitios.Count) return; var s = ci.sitios[meta]; if (e == null) foreach (var o in re.Todos) if (o.Libre && o.origen == meta) { e = o; break; } if (e == null) return; var col = Reparto.ColorDe(e.tipo); var r = new Rect(x, y, 470, 152);
            Tema.Placa(r, Tema.Panel); Tema.Caja(new Rect(r.x + 10, r.y + 10, 8, r.height - 24), col, 4); var foto = new Rect(r.x + 28, r.y + 14, 112, 112); Tema.Ranura(foto, Tema.Hex(0x0E2630)); if (e.tipo == Reparto.Tipo.Averia || e.tipo == Reparto.Tipo.Centro) Tema.Icono(new Rect(foto.x + 20, foto.y + 20, 72, 72), e.tipo == Reparto.Tipo.Centro ? "servidor" : "llave", col); else Tema.Foto(new Rect(foto.x + 4, foto.y + 2, 104, 104), Reparto.Pieza(e), lleva ? 1 : 0.55f); Tema.Insignia(new Vector2(foto.x + 12, foto.y + 12), 38, Reparto.IconoDeTipo(e.tipo), col);
            float tx = foto.xMax + 14, ta = r.xMax - tx - 16;
            if (lleva && e.tipo == Reparto.Tipo.Triple) { for (int i = 0; i < 3; i++) { bool hecha = e.Parada(i) == Reparto.NoHay; var c = new Vector2(tx + 30 + i * 74, r.y + 46); if (hecha) DiscoSitio(c, 52, "hecho", Tema.Ok, 0.8f); else DiscoSitio(c, e.Parada(i) == meta ? 60 : 50, ci.sitios[e.Parada(i)].icono, e.Parada(i) == meta ? Verde : Tema.Crema); } }
            else { DiscoSitio(new Vector2(tx + 26, r.y + 44), 52, s.icono, lleva ? Verde : col); Ajustada(new Rect(tx + 62, r.y + 14, ta - 62, 34), Mayus(Idioma.T(s.nombre)), sitioSt); var m = Ciudad.Distancia(f.Plano, new Vector2(s.parada.x, s.parada.z)); propinaSt.normal.textColor = Tema.Apagado; propinaSt.fontSize = 20; GUI.Label(new Rect(tx + 62, r.y + 46, ta - 62, 26), $"{Mathf.RoundToInt(m)} m", propinaSt); propinaSt.fontSize = 26; }
            // la cara de quien espera y lo que le queda de paciencia
            float p = e.tipo == Reparto.Tipo.Centro ? 1 : e.tipo == Reparto.Tipo.Averia ? e.hecho : e.Paciencia; var pc = e.tipo == Reparto.Tipo.Averia ? Tema.Ok : p > 0.52f ? Tema.Ok : p > 0.24f ? Tema.Acento : Tema.Peligro; if (!lleva && e.tipo != Reparto.Tipo.Averia) pc = Tema.ConAlfa(col, 0.7f); bool nervios = lleva && p < 0.24f && e.tipo != Reparto.Tipo.Centro; float tiembla = nervios ? Mathf.Sin(Time.time * 45) * 2 : 0;
            var barra = new Rect(tx, r.y + 96, ta - 58, 20); Tema.Caja(barra, Tema.Fondo, 6); Tema.Caja(new Rect(barra.x + 3, barra.y + 3, (barra.width - 6) * p, barra.height - 6), pc, 4); if (e.tipo != Reparto.Tipo.Averia && e.tipo != Reparto.Tipo.Centro) foreach (float q in new[] { 0.24f, 0.52f }) Tema.Caja(new Rect(barra.x + 3 + (barra.width - 6) * q - 1, barra.y + 3, 2, barra.height - 6), Tema.ConAlfa(Tema.Fondo, 0.8f), 0);
            var cara = new Rect(barra.xMax + 6 + tiembla, r.y + 76, 52, 52); Tema.Caja(new Rect(cara.x - 2, cara.y - 2, 56, 56), pc, 14); Tema.Caja(cara, Tema.Hex(0x2A5868), 12); var re2 = Personajes.Retrato(Personajes.Valido(e.persona)); if (re2) GUI.DrawTexture(new Rect(cara.x + 3, cara.y + 3, 46, 46), re2, ScaleMode.ScaleAndCrop, true);
        }
        /// <summary>Un texto de una línea que, si no cabe, se encoge en vez de cortarse.</summary>
        static void Ajustada(Rect r, string s, GUIStyle st)
        {
            int tam = st.fontSize; float an = st.CalcSize(new GUIContent(s)).x; if (an > r.width) st.fontSize = Mathf.Max(10, Mathf.FloorToInt(tam * r.width / an)); GUI.Label(r, s, st); st.fontSize = tam;
        }
        static string Mayus(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        /// <summary>Velocidad y turbo: el arco se llena al derrapar y se gasta de golpe.</summary>
        void Velocimetro(Furgo f, float cx, float y)
        {
            const int N = 26; float radio = 104; var c = new Vector2(cx, y - 16); Tema.Caja(new Rect(cx - 124, y - 142, 248, 142), Tema.Hex(0x0B1A21, 0.62f), 40); bool va = f.turbo > 0, lleno = f.carga >= 0.99f || f.SinFin; float parte = f.SinFin ? 1 : f.carga / f.Deposito;
            for (int i = 0; i < N; i++) { float u = (i + 0.5f) / N; int tramo = Mathf.FloorToInt(u * f.Deposito); bool on = f.SinFin || u <= parte, listo = f.SinFin || f.carga >= tramo + 1; var m = GUI.matrix; Tema.Girar(-90 + 180 * u, c); var col = f.SinFin ? Color.Lerp(Fuego1, Fuego2, 0.5f + 0.5f * Mathf.Sin(Time.time * 20 - i)) : !on ? Tema.Hex(0x3C6272, 0.7f) : va ? Color.Lerp(Tema.Hex(0x7FE7FF), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 30 - i)) : listo ? Color.Lerp(Fuego1, Fuego2, 0.35f + 0.35f * Mathf.Sin(Time.time * 7 - i * 0.4f)) : Tema.Hex(0xC9A14A); if (i > 0 && tramo != Mathf.FloorToInt((i - 0.5f) / N * f.Deposito)) Tema.Caja(new Rect(c.x - 9, c.y - radio - 8, 3, 34), Tema.Tinta, 1); Tema.Caja(new Rect(c.x - 4, c.y - radio - (on ? 4 : 0), 8, on ? 26 : 18), col, 2); GUI.matrix = m; }
            velocidadSt.normal.textColor = va ? Tema.Hex(0x9FEFFF) : Tema.Tinta; GUI.Label(new Rect(cx - 80, y - 82, 160, 56), Mathf.RoundToInt(Mathf.Abs(f.Rapidez) * 3.6f).ToString(), velocidadSt); GUI.Label(new Rect(cx - 60, y - 36, 120, 22), "km/h", kmSt);
            if (lleno && !va) { int n = Mathf.FloorToInt(f.carga + 0.01f); for (int i = 0; i < n && !f.SinFin; i++) Tema.Insignia(new Vector2(cx + (i - (n - 1) / 2f) * 40, y - 92), 32, "turbo", Tema.Acento); }
        }

        /// <summary>Arreglar: hay que dar el golpe de llave con la aguja en lo verde. Tres buenos y arreglado.</summary>
        void Aguja(Reparto re, Jugador j, Furgo f, Reparto.Racha r, float W, float H)
        {
            var e = re.AveriaDe(f); if (e == null) return; var p = new Rect(W / 2 - 330, H * 0.60f, 660, 132); bool mal = r.fallo > 0; if (mal) p.x += Mathf.Sin(Time.time * 60) * 8 * r.fallo; Tema.Placa(p, mal ? Tema.PeligroOscuro : Tema.Panel, true); var m = GUI.matrix; var cl = new Vector2(p.x + 66, p.y + 64); Tema.Girar(Mathf.Sin(Time.time * 9) * 16, cl); Tema.Icono(new Rect(cl.x - 34, cl.y - 34, 68, 68), "llave", Tema.Acento); GUI.matrix = m;
            var b = new Rect(p.x + 118, p.y + 26, 400, 46); Tema.Ranura(b); float an = b.width - 12, zx = b.x + 6 + an * (r.zona - Reparto.MediaZona), za = an * Reparto.MediaZona * 2; Tema.Caja(new Rect(b.x + 6, b.y + 6, an, b.height - 14), Tema.Hex(0x35221C), 5); Tema.Caja(new Rect(zx, b.y + 6, za, b.height - 14), Tema.Ok, 5); float g = Reparto.Aguja(r), ax = b.x + 6 + an * g; Tema.Caja(new Rect(ax - 5, b.y - 6, 10, b.height + 10), Tema.Fondo, 4); Tema.Caja(new Rect(ax - 3, b.y - 4, 6, b.height + 6), mal ? Tema.Peligro : Color.white, 3);
            for (int i = 0; i < 3; i++) { var c = new Rect(b.x + 6 + i * (an / 3 + 1), p.y + 88, an / 3 - 6, 14); Tema.Caja(c, Tema.Fondo, 5); Tema.Caja(new Rect(c.x + 2, c.y + 2, (c.width - 4) * Mathf.Clamp01(e.hecho * 3 - i), c.height - 4), Tema.Ok, 3); } bool ya = Mathf.Abs(g - r.zona) <= Reparto.MediaZona; Pulsa(j, Teclas.Accion.Reparar, p.xMax - 74, p.y + 32 + (ya && !mal ? 4 : 0), 52, mal);
        }
        /// <summary>Una tecla suelta, centrada en x.</summary>
        void Pulsa(Jugador j, Teclas.Accion a, float x, float y, float alto, bool apagada = false)
        {
            string t = Teclas.Nombre(Teclas.Tecla(j.numeroLocal, a)); float an = Mathf.Max(alto, teclaSt.CalcSize(new GUIContent(t)).x + 22); Tema.Tecla(new Rect(x - an / 2, y, an, alto), apagada); GUI.Label(new Rect(x - an / 2, y - 2, an, alto - 2), t, teclaSt);
        }
        /// <summary>Al empezar: las cuatro teclas que hacen falta, con su dibujo.</summary>
        void Chuletas(Jugador j, float cx, float y, float alfa)
        {
            var antes = GUI.color; GUI.color = new Color(1, 1, 1, alfa); (Teclas.Accion a, string icono)[] l = { (j.AccionDerrape, "derrape"), (Teclas.Accion.Reparar, "turbo"), (Teclas.Accion.Coger, "bocina"), (j.AccionCamara, "camara") }; float total = 0; foreach (var (a, _) in l) total += AnchoTecla(Teclas.Nombre(Teclas.Tecla(j.numeroLocal, a))) + 78; float x = cx - total / 2 + 14; Tema.Placa(new Rect(x - 18, y - 8, total + 12, 62), Tema.ConAlfa(Tema.Panel, 0.88f));
            foreach (var (a, icono) in l) { string t = Teclas.Nombre(Teclas.Tecla(j.numeroLocal, a)); float an = AnchoTecla(t); Tema.Tecla(new Rect(x, y, an, 44), false); GUI.Label(new Rect(x, y - 2, an, 42), t, teclaSt); Tema.Icono(new Rect(x + an + 8, y + 3, 38, 38), icono, Tema.Acento); x += an + 78; } GUI.color = antes;
        }

        /// <summary>El aviso grande de en medio: qué ha pasado, cuánto da y cuántos segundos suma.</summary>
        void Avisar(Reparto.Aviso a, float W, float H)
        {
            float k = Mathf.Clamp01(a.t / 0.14f), fuera = Mathf.Clamp01((a.dura - a.t) * 6), t = Mathf.Lerp(1.7f, 1, 1 - Mathf.Pow(1 - k, 3)), al = k * fuera, y = H * 0.27f - (1 - fuera) * 40; string s = Idioma.T(a.titulo); var antes = GUI.matrix; var c = new Vector2(W / 2, y + 40); Tema.Girar(-3, c); GUI.matrix *= Matrix4x4.TRS(c, Quaternion.identity, Vector3.one * t) * Matrix4x4.TRS(-c, Quaternion.identity, Vector3.one);
            sumaSt.fontSize = 60; float an = Mathf.Min(W - 260, sumaSt.CalcSize(new GUIContent(s)).x); sumaSt.fontSize = 34; int tam = 60; while (tam > 26 && Medir(s, tam) > W - 240) tam -= 4; an = Medir(s, tam); DiscoSitio(new Vector2(W / 2 - an / 2 - 52, y + 40), 84, a.icono, a.color, al); RepartoIntro.Letra(new Rect(W / 2 - 700, y - 10, 1400, 100), s, tam, Tema.ConAlfa(Tema.Crema, al), 0, TextAnchor.MiddleCenter, 5);
            if (a.euros > 0 || a.segundos > 0) { string e = a.euros > 0 ? $"+{a.euros} €" : "", g = a.segundos > 0 ? $"+{a.segundos} s" : ""; if (e != "" && g != "") { RepartoIntro.Letra(new Rect(W / 2 - 520, y + 74, 500, 60), e, 46, Tema.ConAlfa(Tema.Acento, al), 0, TextAnchor.MiddleRight, 4); RepartoIntro.Letra(new Rect(W / 2 + 20, y + 74, 500, 60), g, 46, Tema.ConAlfa(Verde, al), 0, TextAnchor.MiddleLeft, 4); } else RepartoIntro.Letra(new Rect(W / 2 - 300, y + 74, 600, 60), e + g, 46, Tema.ConAlfa(e != "" ? Tema.Acento : Verde, al), 0, TextAnchor.MiddleCenter, 4); }
            GUI.matrix = antes;
        }
        float Medir(string s, int tam) { int antes = sumaSt.fontSize; sumaSt.fontSize = tam; float a = sumaSt.CalcSize(new GUIContent(s)).x; sumaSt.fontSize = antes; return a; }

        void Cuenta321(GestorPartida gp, float W, float H)
        {
            if (gp.Fase == GestorPartida.Estado.CuentaAtras)
            {
                float q = Mathf.Min(3, gp.CuentaAtrasRestante); int n = Mathf.Max(1, Mathf.CeilToInt(q)); float u = n - q, k = Mathf.Lerp(2.4f, 1, 1 - Mathf.Pow(1 - Mathf.Clamp01(u / 0.22f), 3)) * (1 - 0.12f * u), a = Mathf.Clamp01(u * 8) * Mathf.Clamp01((1 - u) * 6), l = 250 * (0.86f + 0.14f * Mathf.Clamp01(u * 9)); var c = new Vector2(W / 2, H * 0.36f); Tema.Caja(new Rect(c.x - l / 2 - 12, c.y - l / 2 - 12, l + 24, l + 24), Tema.ConAlfa(n == 1 ? Verde : Tema.Acento, a), l / 2 + 12); Tema.Caja(new Rect(c.x - l / 2, c.y - l / 2, l, l), Tema.ConAlfa(Tema.Fondo, a), l / 2); RepartoIntro.Letra(new Rect(W / 2 - 400, H * 0.36f - 200, 800, 400), n.ToString(), Mathf.RoundToInt(190 * k), Tema.ConAlfa(n == 1 ? Verde : Tema.Crema, a), -5, TextAnchor.MiddleCenter, 9);
                // el truco de la salida: gas con el uno
                foreach (var j in Jugador.Todos) { if (!j || !j.EsPropio || !j.camara) continue; var cr = j.camara.rect; float y = H * 0.36f + 150, cx = (cr.x + cr.width / 2) * W; Tema.Placa(new Rect(cx - 92, y - 10, 184, 68), Tema.ConAlfa(Tema.Panel, 0.9f)); Pulsa(j, Teclas.Accion.Arriba, cx - 42, y + (n == 1 ? 4 : 0), 46, n != 1); Tema.Icono(new Rect(cx + 14, y, 46, 46), "turbo", n == 1 ? Tema.Acento : Tema.Apagado); }
            }
            else if (gp.Jugando && gp.Aguantado < 0.9f) { float u = gp.Aguantado; RepartoIntro.Letra(new Rect(W / 2 - 600, H * 0.36f - 200, 1200, 400), "¡YA!", Mathf.RoundToInt(250 * (1 + u * 0.5f)), Tema.ConAlfa(Tema.Acento, Mathf.Clamp01((0.9f - u) * 3)), -5, TextAnchor.MiddleCenter, 9); }
        }

        // ================================================================ el plano de la ciudad
        static readonly Rect Mundo = new Rect(-97, -84, 194, 155.2f);
        static Vector2 EnPlano(Vector2 p, Rect r) => new Vector2(r.x + (p.x - Mundo.x) / Mundo.width * r.width, r.yMax - (p.y - Mundo.y) / Mundo.height * r.height);
        void HacerPlano()
        {
            const int A = 400, B = 320; var px = new Color32[A * B]; Color32 mar = Tema.Hex(0x1E5A78), arena = Tema.Hex(0xBFA878), acera = Tema.Hex(0x234552), calle = Tema.Hex(0x4B7384), casa = Tema.Hex(0x0F2A35), verde = Tema.Hex(0x2F6A4C), raya = Tema.Hex(0x6F96A5); var ci = Ciudad.Instancia;
            void Pinta(Rect q, Color32 c) { int x0 = Mathf.Clamp(Mathf.RoundToInt((q.xMin - Mundo.x) / Mundo.width * A), 0, A), x1 = Mathf.Clamp(Mathf.RoundToInt((q.xMax - Mundo.x) / Mundo.width * A), 0, A), y0 = Mathf.Clamp(Mathf.RoundToInt((q.yMin - Mundo.y) / Mundo.height * B), 0, B), y1 = Mathf.Clamp(Mathf.RoundToInt((q.yMax - Mundo.y) / Mundo.height * B), 0, B); for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) px[y * A + x] = c; }
            Pinta(Mundo, calle); Pinta(Rect.MinMaxRect(-97, -84, 97, Ciudad.Paseo), mar); Pinta(Rect.MinMaxRect(-97, Ciudad.Paseo, 97, -Ciudad.LimZ), arena); Pinta(Rect.MinMaxRect(-97, Ciudad.LimZ, 97, 71.2f), casa); Pinta(Rect.MinMaxRect(-97, -Ciudad.LimZ, -Ciudad.LimX, 71.2f), casa); Pinta(Rect.MinMaxRect(Ciudad.LimX, -Ciudad.LimZ, 97, 71.2f), casa);
            foreach (float x in Ciudad.CallesX) for (float z = -62; z < 63; z += 6) Pinta(new Rect(x - 0.35f, z, 0.7f, 2.6f), raya); foreach (float z in Ciudad.CallesZ) for (float x = -83; x < 84; x += 6) Pinta(new Rect(x, z - 0.35f, 2.6f, 0.7f), raya);
            for (int c = 0; c < 4; c++) for (int f = 0; f < 3; f++) { var m = Ciudad.Manzana(c, f); Pinta(new Rect(m.x - Ciudad.Medio, m.y - Ciudad.Medio, Ciudad.Medio * 2, Ciudad.Medio * 2), acera); } Pinta(new Rect(21 - 14, -13.5f, 28, 27), verde);
            // los edificios: lo macizo que sea grande
            foreach (var s in ci.solidos) { if (s.m.x * s.m.y < 5 || s.y1 < 2.2f || Mathf.Abs(s.c.x) > Ciudad.LimX || Mathf.Abs(s.c.y) > Ciudad.LimZ) continue; bool gira = Mathf.Abs(s.d.x) < 0.7f; float w = gira ? s.m.y : s.m.x, h = gira ? s.m.x : s.m.y; Pinta(new Rect(s.c.x - w, s.c.y - h, w * 2, h * 2), casa); }
            plano = new Texture2D(A, B, TextureFormat.RGBA32, true) { name = "Plano de la ciudad", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; plano.SetPixels32(px); plano.Apply(true, true);
        }
        void PlanoReparto(Reparto re, Rect r)
        {
            if (!plano) HacerPlano(); Tema.Placa(new Rect(r.x - 12, r.y - 12, r.width + 24, r.height + 24), Tema.Panel, true); GUI.DrawTexture(r, plano); var ci = Ciudad.Instancia; float k = r.width / 360;
            // el camino de cada uno de los de esta pantalla
            foreach (var f in Furgo.Todas) { if (!f || !f.Mia) continue; var ruta = re.RutaDe(f) ?? sinRuta; bool lleva = re.De(f.j) != null; for (int i = 0; i + 1 < ruta.Count; i++) Linea(EnPlano(i == 0 ? f.Plano : ruta[i], r), EnPlano(ruta[i + 1], r), 5 * k, lleva ? Verde : Tema.Acento); }
            var mios = new HashSet<int>(); foreach (var f in Furgo.Todas) if (f && f.Mia) { var e = re.De(f.j); if (e != null) for (int i = 0; i < 3; i++) if (e.Parada(i) != Reparto.NoHay) mios.Add(e.Parada(i)); }
            foreach (var e in re.Todos) { if (!e.Libre) continue; var s = ci.sitios[e.origen]; bool gordo = e.tipo == Reparto.Tipo.Centro; DiscoSitio(EnPlano(new Vector2(s.parada.x, s.parada.z), r), (gordo ? 32 + 4 * Mathf.Sin(Time.time * 7) : 24) * k, Reparto.IconoDeTipo(e.tipo), Reparto.ColorDe(e.tipo), mios.Count > 0 && !gordo ? 0.65f : 1); }
            foreach (int i in mios) { var s = ci.sitios[i]; DiscoSitio(EnPlano(new Vector2(s.parada.x, s.parada.z), r), (31 + 3 * Mathf.Sin(Time.time * 6)) * k, s.icono, Verde); }
            if (re.CentroCaido) { var c = EnPlano(new Vector2(ci.centro.parada.x, ci.centro.parada.z), r); float u = Mathf.Repeat(Time.time * 1.2f, 1); float l = (20 + 44 * u) * k; Tema.Caja(new Rect(c.x - l / 2, c.y - l / 2, l, l), Tema.ConAlfa(Tema.Peligro, 0.6f * (1 - u)), l / 2); if (!mios.Contains(ci.centro.indice)) DiscoSitio(c, 26 * k, "llama", Tema.Peligro); }
            foreach (var q in re.Capsulas) DiscoSitio(EnPlano(Reparto.Punto(q.punto), r), 20 * k, Reparto.IconosPoder[q.tipo], Reparto.ColorPoder(q.tipo)); foreach (var q in re.Moviles) if (q.pos != Vector2.zero) DiscoSitio(EnPlano(q.pos, r), (q.clase == Reparto.Oro ? 30 + 4 * Mathf.Sin(Time.time * 10) : 27) * k, q.clase == Reparto.Oro ? "moneda" : "patata", q.clase == Reparto.Oro ? Fuego1 : Tema.Peligro);
            foreach (var f in Furgo.Todas) { if (!f || !f.j) continue; var c = EnPlano(f.Plano, r); c.x = Mathf.Clamp(c.x, r.x, r.xMax); c.y = Mathf.Clamp(c.y, r.y, r.yMax); float l = (f.Mia ? 30 : 22) * k; var m = GUI.matrix; Tema.Girar(f.rumbo - 90, c); GUI.color = Tema.Fondo; GUI.DrawTexture(new Rect(c.x - l * 0.62f, c.y - l * 0.62f, l * 1.24f, l * 1.24f), flecha); GUI.color = f.Mia ? Color.Lerp(ColorJugador.De(f.j), Color.white, 0.25f) : ColorJugador.De(f.j); GUI.DrawTexture(new Rect(c.x - l / 2, c.y - l / 2, l, l), flecha); GUI.color = Color.white; GUI.matrix = m; }
        }
        static void Linea(Vector2 a, Vector2 b, float grueso, Color c) { var d = b - a; float l = d.magnitude; if (l < 0.5f) return; var m = GUI.matrix; Tema.Girar(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a); Tema.Caja(new Rect(a.x - grueso / 2, a.y - grueso / 2, l + grueso, grueso), c, grueso / 2); GUI.matrix = m; }

        // ================================================================ el centro de datos y el final
        static readonly (float t, float dura, int quien, string que)[] Dicen = { (0.25f, 1.9f, 0, "¿Se ha caído algo?"), (CentroPatasArriba.Corte + 0.1f, 1.25f, 3, "¡Ya está aquí el servidor!"), (CentroPatasArriba.Arranca + 2.1f, 1.25f, 4, "¿Qué? ¿Me he perdido algo?") };
        void EscenaCentro(Rect z, float H)
        {
            float s = CentroPatasArriba.Instancia.Escena, fr = H * 0.105f * Mathf.Clamp01(s * 5) * Mathf.Clamp01((CentroPatasArriba.Dura - s) * 5); Tema.Caja(new Rect(z.x, 0, z.width, fr), Color.black, 0); Tema.Caja(new Rect(z.x, H - fr, z.width, fr), Color.black, 0);
            if (s > 1 && s < CentroPatasArriba.Dura - 1 && CentroPatasArriba.EscenaDe(Furgo.De(Jugador.Local))) RepartoIntro.Letra(new Rect(z.xMax - 330, 14, 300, 30), "Espacio: saltar", 18, Tema.Apagado, 0, TextAnchor.MiddleRight);
            foreach (var (t, dura, quien, que) in Dicen) { float u = s - t; if (u < 0 || u > dura) continue; float a = Mathf.Clamp01(Mathf.Min(u * 8, (dura - u) * 8)); string nombre = Personajes.Nombres[quien], frase = Idioma.T(que); RepartoIntro.Letra(new Rect(z.x, H - fr + 6, z.width, 28), nombre, 20, Tema.ConAlfa(Tema.Acento, a)); RepartoIntro.Letra(new Rect(z.x, H - fr + 34, z.width, 46), frase, 32, Tema.ConAlfa(Tema.Tinta, a)); }
        }

        static readonly string[] Titulos = { "Carné de patinete", "Carné de bici", "Repartidor de barrio", "Rey del reparto", "Leyenda de la ciudad" }; float tFinRe; int finVisto = -1;
        void FinReparto(GestorPartida gp, Reparto re, float W, float H)
        {
            if (finVisto != re.Semilla) { finVisto = re.Semilla; tFinRe = Time.time; selloCae = false; } float t = Time.time - tFinRe; int n = Reparto.Nota(re.Euros), rotas = 0, mejor = 0; foreach (var f in Furgo.Todas) if (f && f.Mia) { var r = re.RachaDe(f); if (r != null) { rotas += r.rotas; mejor = Mathf.Max(mejor, r.mejor); } }
            if (t < 1.3f) { RepartoIntro.Letra(new Rect(0, H * 0.34f, W, 240), "¡TIEMPO!", Mathf.RoundToInt(190 * Mathf.Lerp(2, 1, Mathf.Clamp01(t * 6))), Tema.ConAlfa(Tema.Crema, Mathf.Clamp01(t * 8) * Mathf.Clamp01((1.3f - t) * 4)), -5, TextAnchor.MiddleCenter, 8); return; }
            float e = 1 - Mathf.Pow(1 - Mathf.Clamp01((t - 1.3f) / 0.35f), 3); int filas = re.Cuentas.Count > 1 ? re.Cuentas.Count : 0; float alto = 672 + filas * 40; var p = new Rect(60 - 760 * (1 - e), (H - alto) / 2, 640, alto); Tema.Placa(p, Tema.Panel, true);
            // el carné: cartulina rosa, la foto y los datos
            var c = new Rect(p.x + 34, p.y + 30, p.width - 68, 330); Tema.Caja(new Rect(c.x + 4, c.y + 6, c.width, c.height), Tema.Hex(0x05090B, 0.5f), 18); Tema.Caja(c, Tema.Hex(0xF0C9C0), 18); Tema.Caja(new Rect(c.x, c.y, c.width, 62), Tema.Hex(0xD98F86), 18); Tema.Caja(new Rect(c.x, c.y + 40, c.width, 22), Tema.Hex(0xD98F86), 0); Tema.Caja(new Rect(c.x + 18, c.y + 14, 50, 36), Azulon, 5); Tema.Icono(new Rect(c.x + 29, c.y + 18, 28, 28), "furgoneta", Tema.Hex(0xFFD75E)); RepartoIntro.Letra(new Rect(c.x + 84, c.y + 8, c.width - 100, 48), Titulos[n], 32, Tema.TintaOscura, 0, TextAnchor.MiddleLeft);
            var foto = new Rect(c.x + 22, c.y + 84, 150, 186); Tema.Caja(new Rect(foto.x - 4, foto.y - 4, foto.width + 8, foto.height + 8), Tema.Crema, 6); Tema.Caja(foto, Tema.Hex(0x7FB3C2), 4); var yo = Jugador.Local; var re2 = yo ? Personajes.Retrato(Personajes.Valido(yo.Personaje)) : null; if (re2) GUI.DrawTexture(new Rect(foto.x + 4, foto.y + 14, foto.width - 8, foto.height - 14), re2, ScaleMode.ScaleAndCrop, true);
            float cuenta = Mathf.Clamp01((t - 1.7f) / 0.9f); (string icono, string texto)[] datos = { ("moneda", $"{Mathf.RoundToInt(re.Euros * cuenta)} €"), ("caja", $"{Mathf.RoundToInt(re.Entregas * cuenta)}"), ("reloj", Contrarreloj.Reloj(gp.Aguantado * cuenta)), ("rayo", $"x{Mathf.Max(1, mejor)}"), ("cruz", $"{Mathf.RoundToInt(rotas * cuenta)}") };
            for (int i = 0; i < datos.Length; i++) { float dy = c.y + 78 + i * 46; Tema.Icono(new Rect(foto.xMax + 26, dy + 5, 32, 32), datos[i].icono, Tema.Hex(0x7A3B34)); RepartoIntro.Letra(new Rect(foto.xMax + 72, dy, 260, 42), datos[i].texto, i == 0 ? 38 : 30, Tema.TintaOscura, 0, TextAnchor.MiddleLeft); }
            // la letra: un sello de goma que cae
            if (t > 2.7f) { float k = Mathf.Clamp01((t - 2.7f) / 0.16f), s = Mathf.Lerp(2.6f, 1, k * k); if (!selloCae && k >= 1) { selloCae = true; GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Golpe); if (n >= 3) GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Logro); } var cs = new Vector2(c.xMax - 98, c.yMax - 106); var antes = GUI.matrix; Tema.Girar(14, cs); GUI.matrix *= Matrix4x4.TRS(cs, Quaternion.identity, Vector3.one * s) * Matrix4x4.TRS(-cs, Quaternion.identity, Vector3.one); var tinta = Tema.ConAlfa(n >= 3 ? Tema.Hex(0x1E7A46) : Tema.Hex(0xC22A1E), 0.9f * k); GUI.DrawTexture(new Rect(cs.x - 80, cs.y - 80, 160, 160), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, tinta, 9, 80); GUI.DrawTexture(new Rect(cs.x - 66, cs.y - 66, 132, 132), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, tinta, 3, 66); selloSt.fontSize = 104; selloSt.normal.textColor = tinta; GUI.Label(new Rect(cs.x - 80, cs.y - 84, 160, 160), Reparto.Letras[n], selloSt); GUI.matrix = antes; } else selloCae = false;
            float y = c.yMax + 18, x = p.x + 40, an = p.width - 80;
            { int cuantoYa = Mathf.RoundToInt(re.Euros * cuenta), v = cuenta >= 1 ? n : Reparto.Nota(cuantoYa), m = Mathf.Min(4, v + 1); float parte = v >= 4 ? 1 : Mathf.InverseLerp(Reparto.Notas[v], Reparto.Notas[m], cuantoYa); void Letrita(float lx, string s, bool ya) { Tema.Caja(new Rect(lx, y, 36, 36), ya ? Tema.Acento : Tema.PanelAlto, 8); notaReSt.fontSize = 24; notaReSt.normal.textColor = ya ? Tema.TintaOscura : Tema.Apagado; GUI.Label(new Rect(lx, y - 1, 36, 36), s, notaReSt); } Letrita(x, Reparto.Letras[v], true); if (v < 4) Letrita(x + an - 36, Reparto.Letras[m], false); var b = new Rect(x + 46, y + 5, v < 4 ? an - 92 : an - 46, 26); Tema.Caja(b, Tema.Fondo, 9); Tema.Caja(new Rect(b.x + 4, b.y + 4, (b.width - 8) * parte, b.height - 8), v < 4 && parte > 0.75f ? Color.Lerp(Tema.Acento, Color.white, 0.3f + 0.3f * Mathf.Sin(Time.time * 8)) : Tema.Acento, 6); if (cuenta >= 1) RepartoIntro.Letra(b, v < 4 ? Idioma.T("Te faltan {0} €", Reparto.Notas[m] - re.Euros) : Idioma.T("¡Nota máxima!"), 19, Tema.Tinta, 0, TextAnchor.MiddleCenter, 2); y += 50; } string cobra = $"+{re.Paga()} €"; Tema.Icono(new Rect(x, y + 2, 34, 34), "tienda", Tema.Acento); RepartoIntro.Letra(new Rect(x + 46, y, 240, 38), cobra, 32, Tema.Acento, 0, TextAnchor.MiddleLeft); if (re.EsMejor) RepartoIntro.Letra(new Rect(x + 200, y, an - 200, 38), "¡Tu mejor reparto!", 26, Verde, 0, TextAnchor.MiddleRight); else if (Reparto.Record > 0 && filas <= 2) { Tema.Icono(new Rect(p.xMax - 190, y + 4, 28, 28), "trofeo", Tema.Apagado); RepartoIntro.Letra(new Rect(p.xMax - 154, y, 114, 38), $"{Reparto.Record} €", 24, Tema.Apagado, 0, TextAnchor.MiddleLeft); } y += 48;
            for (int i = 0; i < filas; i++, y += 40) { var cu = re.Cuentas[i]; var j = Reparto.DeId(cu.id); Tema.Ranura(new Rect(x, y, an, 36)); Tema.Caja(new Rect(x + 10, y + 9, 18, 18), j ? ColorJugador.De(j) : Tema.Apagado, 4); GUI.Label(new Rect(x + 40, y + 4, 260, 28), j ? Nombre(j) : "—", normal); GUI.Label(new Rect(x, y + 6, an - 12, 26), $"{cu.entregas}  ·  {cu.euros} €", derechaPeq); }
            y = p.yMax - 156; if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.G) { garaje = true; Event.current.Use(); } if (t > 2.9f) DespuesDelReparto(re, Mathf.Max(p.xMax + 30, W - 660), W, H, t - 2.9f); if (Red.EsCliente) { Etiq(new Rect(x, y, an, 60), "Esperando a que el anfitrión elija qué hacer...", centroNormal); if (Boton(new Rect(x, y + 74, an, 56), "Garaje (G)", null, "garaje")) garaje = true; return; }
            if (Boton(new Rect(x, y, an, 64), "Otra ronda (R)", botonGrande, "repetir")) gp.Repetir(); if (Boton(new Rect(x, y + 74, an / 2 - 6, 56), "Garaje (G)", null, "garaje")) garaje = true; if (Boton(new Rect(x + an / 2 + 6, y + 74, an / 2 - 6, 56), Red.Activa ? "A la sala (M)" : "Menú (M)", null, "casa")) gp.Menu();
        }
        bool selloCae, nivelSono;
        /// <summary>Abajo a la derecha: el nivel subiendo, cómo van los retos y lo que se ha abierto. Es lo que se lleva uno para la siguiente.</summary>
        void DespuesDelReparto(Reparto re, float x, float W, float H, float t)
        {
            float an = Mathf.Min(620, W - x - 40), y = H - 330; int hechos = Mathf.Min(3, RepartoGaraje.Hechos.Count); y -= hechos * 66; float sube = Mathf.Clamp01((t - 0.3f) / 1.1f); int gana = 0; foreach (var r in RepartoGaraje.Hechos) gana += 60 + r.premio / 3; int de = re.XpAntes - gana, a = RepartoGaraje.Xp, xp = Mathf.RoundToInt(Mathf.Lerp(de, a, 1 - Mathf.Pow(1 - sube, 2))); int n0 = RepartoGaraje.NivelCon(de, out _), n1 = RepartoGaraje.NivelCon(xp, out _); bool sigue = n1 > n0; if (t < 0.1f) nivelSono = false; if (sigue && !nivelSono) { nivelSono = true; tSubeNivel = Time.time; GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Logro); }
            float late = sigue ? Mathf.Clamp01(1 - (Time.time - tSubeNivel) * 1.2f) : 0; if (sigue) { int k = 0; foreach (var q in RepartoGaraje.Adornos) if (q.nivel > n0 && q.nivel <= n1) { float ax = x + k % 2 * 310, ay = y - 56 - k / 2 * 76; string s = Idioma.T(q.nombre); DiscoSitio(new Vector2(ax + 34, ay), 62 * (1 + 0.4f * late), q.icono, q.color); RepartoIntro.Letra(new Rect(ax + 76, ay - 24, 220, 48), s, Mathf.Min(27, 340 / Mathf.Max(1, s.Length)), Tema.Crema, 0, TextAnchor.MiddleLeft, 3); k++; } }
            BarraNivel(new Rect(x, y, an, 74), xp, late); y += 86; for (int i = 0; i < hechos; i++, y += 66) FilaReto(RepartoGaraje.Hechos[RepartoGaraje.Hechos.Count - 1 - i], x, y, an, Mathf.Clamp01((t - 0.2f - i * 0.12f) * 5), true); for (int i = 0; i < 3; i++, y += 66) FilaReto(RepartoGaraje.Leer(i), x, y, an, Mathf.Clamp01((t - 0.4f - i * 0.12f) * 5));
        }
        float tSubeNivel;
    }
}
