using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// La taquilla: tu personaje delante de su taquilla abierta y, a la izquierda, un hueco por cada cosa que lleva.
    /// Se pulsa un hueco y salen las que tienes (al pasar por encima ya se ven puestas). A la derecha, los conjuntos guardados.
    /// </summary>
    public partial class HUD
    {
        bool taquillaEnSala, taquillaPersonaje, taquillaTienda, coloresAbiertos;
        Cosmeticos.Tipo? huecoAbierto;
        int casillaRuleta, senalado = -1;
        GUIStyle nombreHuecoSt, cabezaPanelSt, rarezaSt;
        Texture2D brilloTx;

        static readonly (string nombre, Cosmeticos.Tipo tipo)[] HuecosTaquilla =
        {
            ("Skin", Cosmeticos.Tipo.Skin), ("Cabeza", Cosmeticos.Tipo.Cabeza), ("Cara", Cosmeticos.Tipo.Cara),
            ("Espalda", Cosmeticos.Tipo.Espalda), ("Efecto", Cosmeticos.Tipo.Estela), ("Título", Cosmeticos.Tipo.Titulo),
        };

        void EstilosTaquilla()
        {
            if (nombreHuecoSt != null) return;
            nombreHuecoSt = Tema.Texto(14, Tema.Tinta, true, TextAnchor.MiddleCenter); nombreHuecoSt.clipping = TextClipping.Clip; nombreHuecoSt.wordWrap = false;
            cabezaPanelSt = Tema.Texto(24, Tema.Tinta, true, TextAnchor.MiddleLeft);
            rarezaSt = Tema.Texto(16, Color.white, true, TextAnchor.MiddleCenter);
        }

        // ------------------------------------------------------------------ dibujo compartido con la tienda
        /// <summary>Halo redondo que se apaga hacia los bordes.</summary>
        void Brillo(Rect r, Color c)
        {
            if (!brilloTx)
            {
                const int n = 64; var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float a = Mathf.Clamp01(1 - new Vector2((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1).magnitude);
                        px[y * n + x] = new Color(1, 1, 1, a * a * (3 - 2 * a));
                    }
                brilloTx = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                brilloTx.SetPixels32(px); brilloTx.Apply();
            }
            GUI.DrawTexture(r, brilloTx, ScaleMode.StretchToFill, true, 0, c, 0, 0);
        }

        /// <summary>La foto de algo sobre el color de su rareza (o una cruz, si es el hueco vacío).</summary>
        void Estampa(Rect r, Cosmeticos.Tipo tipo, int num, Cosmeticos.Articulo a)
        {
            bool nada = num == 0;
            var c = nada ? Tema.Hex(0x2F5262) : Cosmeticos.Color(a);
            Tema.Ranura(r);
            var d = new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8);
            Tema.Caja(d, Color.Lerp(Tema.Fondo, c, 0.34f), 4);
            Brillo(d, Tema.ConAlfa(c, nada ? 0.35f : 0.8f));
            if (tipo == Cosmeticos.Tipo.Titulo && a != null) Etiq(new Rect(d.x + 6, d.y, d.width - 12, d.height), a.nombre, fichaSt);
            else
            {
                string clave = a != null ? a.clave : tipo == Cosmeticos.Tipo.Baile && num > 0 ? "baile_" + num : null;
                var foto = clave == null ? null : FotoTienda(clave);
                float l = Mathf.Min(d.width, d.height) - 4;
                if (foto) GUI.DrawTexture(new Rect(d.center.x - l / 2, d.center.y - l / 2, l, l), foto, ScaleMode.ScaleToFit);
                else Tema.Icono(new Rect(d.center.x - 18, d.center.y - 18, 36, 36), nada ? "cruz" : "estrella", Tema.Apagado);
            }
            if (!nada) Tema.Caja(new Rect(d.x, d.yMax - 5, d.width, 5), c, 0);
        }

        void MarcoElegido(Rect r, Color c, float grueso = 3) => GUI.DrawTexture(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, grueso, 7);

        void RotuloRareza(Rect r, Cosmeticos.Articulo a)
        {
            rarezaSt.normal.textColor = Cosmeticos.Color(a);
            Etiq(r, Cosmeticos.NombresRareza[(int)Cosmeticos.RarezaDe(a)], rarezaSt);
        }

        // ------------------------------------------------------------------ la página
        void PaginaTaquilla(float W, float H, System.Action volver)
        {
            if (taquillaPersonaje) { PaginaPersonaje(W, H, () => taquillaPersonaje = false); return; }
            if (taquillaTienda) { PaginaTienda(W, H, () => taquillaTienda = false); return; }
            EstilosMenu(); EstilosTienda(); EstilosTaquilla();
            Cabecera(W, H, "TAQUILLA", "persona");
            float m = Mathf.Max(40, W / 2 - 860), y = 142, alto = H - 96 - y, total = W - 2 * m;
            var izq = new Rect(m, y, Mathf.Min(720, total * 0.46f), alto);
            var der = new Rect(W - m - 250, y, 250, alto);
            var centro = new Rect(izq.xMax + 22, y, der.x - izq.xMax - 44, alto);

            var puesto = Cosmeticos.Puesto; var muestra = puesto; int baila = 0;
            if (coloresAbiertos) PanelColores(izq);
            else if (huecoAbierto is Cosmeticos.Tipo t) PanelInventario(izq, t, ref muestra, ref baila);
            else PanelHuecos(izq, puesto);
            PanelConjuntos(der);

            // el personaje, delante de su taquilla abierta
            var skin = Cosmeticos.Buscar(Cosmeticos.Tipo.Skin, muestra.skin);
            FondoTaquillas(centro, skin != null ? Cosmeticos.Color(skin) : ColorJugador.Colores[Mathf.Clamp(Opciones.ColorJugador, 0, ColorJugador.Colores.Length - 1)]);
            var foto = Probador.Vista(muestra, baila, huecoAbierto ?? Cosmeticos.Tipo.Skin);
            if (foto) GUI.DrawTexture(new Rect(centro.x, centro.y + 6, centro.width, centro.height - 80), foto, ScaleMode.ScaleAndCrop);
            var e = Event.current;
            if (e.type == EventType.MouseDrag && centro.Contains(e.mousePosition)) { Probador.Girar(-e.delta.x * 0.6f); e.Use(); }
            var placa = new Rect(centro.center.x - 180, centro.yMax - 72, 360, 62);
            Tema.Placa(placa, Tema.Panel);
            bool conTitulo = muestra.titulo > 0;
            Etiq(new Rect(placa.x, placa.y + (conTitulo ? 4 : 14), placa.width, 32), Opciones.Nombre, centroNormal);
            if (conTitulo) Etiq(new Rect(placa.x, placa.y + 32, placa.width, 26), Cosmeticos.NombreTitulo(muestra.titulo), oroCentroPeq);

            if (Boton(new Rect(W / 2 - 330, H - 82, 320, 58), $"Tienda · {Progreso.Dinero} €", null, "tienda")) taquillaTienda = true;
            if (Boton(new Rect(W / 2 + 10, H - 82, 320, 58), "Volver")) { huecoAbierto = null; coloresAbiertos = false; senalado = -1; volver(); }
        }

        /// <summary>Tres taquillas de vestuario; la del medio, abierta y con luz dentro.</summary>
        void FondoTaquillas(Rect z, Color luz)
        {
            Tema.Caja(new Rect(z.x - 6, z.y - 6, z.width + 12, z.height + 12), Tema.Hex(0x0A1B23), 6);
            float medio = Mathf.Min(z.width * 0.56f, 400), lado = (z.width - medio) / 2;
            for (int i = 0; i < 2; i++)
            {
                var p = new Rect(i == 0 ? z.x + 2 : z.xMax - lado + 4, z.y + 2, lado - 6, z.height - 4);
                Tema.Caja(p, Tema.Hex(0x173A49), 5);
                Tema.Caja(new Rect(p.x + 7, p.y + 7, p.width - 14, p.height - 14), Tema.Hex(0x1F4C60), 4);
                for (int k = 0; k < 6; k++) { var v = new Rect(p.x + p.width * 0.24f, p.y + 44 + k * 15, p.width * 0.52f, 6); Tema.Caja(v, Tema.Hex(0x0B2029), 3); Tema.Caja(new Rect(v.x, v.yMax, v.width, 1), new Color(1, 1, 1, 0.12f), 0); }
                Tema.Etiqueta(new Rect(p.center.x - 26, p.y + 150, 52, 26), i == 0 ? "41" : "43", etiquetaPeqSt, Tema.Crema);
                Tema.Caja(new Rect(i == 0 ? p.xMax - 30 : p.x + 20, p.center.y - 20, 10, 76), Tema.Hex(0x0B2029), 5);
                for (int k = 0; k < 4; k++) Tema.Caja(new Rect(p.x + p.width * 0.24f, p.yMax - 110 + k * 15, p.width * 0.52f, 6), Tema.Hex(0x0B2029), 3);
            }
            var d = new Rect(z.x + lado + 2, z.y + 2, medio - 4, z.height - 4);
            Tema.Caja(d, Tema.Hex(0x0C222C), 4);
            Tema.Caja(new Rect(d.x + 8, d.y + 8, d.width - 16, d.height - 16), Color.Lerp(Tema.Hex(0x10303D), luz, 0.16f), 3);
            Tema.Caja(new Rect(d.x + 8, d.y + 96, d.width - 16, 8), Tema.Hex(0x0B2029), 0);                       // la balda
            Tema.Caja(new Rect(d.x + 8, d.y + 96, d.width - 16, 2), new Color(1, 1, 1, 0.16f), 0);
            Brillo(new Rect(z.x, z.y + z.height * 0.06f, z.width, z.height * 0.86f), Tema.ConAlfa(luz, 0.75f));
            Brillo(new Rect(z.center.x - medio * 0.62f, z.yMax - 170, medio * 1.24f, 110), Tema.ConAlfa(Color.Lerp(luz, Color.white, 0.45f), 0.55f));   // luz en el suelo
        }

        // ------------------------------------------------------------------ los huecos
        /// <summary>Nombre de lo que lleva, marco al pasar y clic. Devuelve true si se pulsa.</summary>
        bool Hueco(Rect r, string que, string lleva)
        {
            Tema.Caja(new Rect(r.x + 4, r.yMax - 31, r.width - 8, 26), new Color(0.03f, 0.09f, 0.12f, 0.8f), 2);
            Etiq(new Rect(r.x + 8, r.yMax - 31, r.width - 16, 26), lleva, nombreHuecoSt);
            if (que != null) Etiq(new Rect(r.x, r.yMax + 3, r.width, 24), que, pequenoCentro);
            if (r.Contains(Event.current.mousePosition)) MarcoElegido(r, Color.white);
            if (!GUI.Button(r, GUIContent.none, GUIStyle.none)) return false;
            GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger);
            senalado = -1;
            return true;
        }

        void PanelHuecos(Rect z, Aspecto puesto)
        {
            const float sep = 14; float l = (z.width - 3 * sep) / 4;
            Rect Sitio(int i) => new Rect(z.x + i % 4 * (l + sep), z.y + i / 4 * (l + 36), l, l);
            // quién eres
            var r = Sitio(0); var retrato = Personajes.Retrato(Opciones.Personaje);
            Tema.Ranura(r); Tema.Caja(new Rect(r.x + 4, r.y + 4, l - 8, l - 8), Tema.Hex(0x57431A), 4); Brillo(new Rect(r.x + 4, r.y + 4, l - 8, l - 8), Tema.ConAlfa(Tema.Acento, 0.7f));
            if (retrato) GUI.DrawTexture(new Rect(r.x + 5, r.y + 5, l - 10, l - 10), retrato, ScaleMode.ScaleToFit);
            if (Hueco(r, "Personaje", Personajes.Nombres[Opciones.Personaje])) taquillaPersonaje = true;
            // lo que llevas
            for (int i = 0; i < HuecosTaquilla.Length; i++)
            {
                var (nombre, tipo) = HuecosTaquilla[i]; int n = puesto.En(tipo); var a = Cosmeticos.Buscar(tipo, n);
                r = Sitio(i + 1); Estampa(r, tipo, n, a);
                if (Hueco(r, nombre, a != null ? a.nombre : "Nada")) huecoAbierto = tipo;
            }
            int c = Mathf.Clamp(Opciones.ColorJugador, 0, ColorJugador.Colores.Length - 1);
            r = Sitio(7); Tema.Ranura(r); Tema.Caja(new Rect(r.x + 4, r.y + 4, l - 8, l - 8), ColorJugador.Colores[c], 4); Brillo(new Rect(r.x + 4, r.y + 4, l - 8, l - 8), new Color(1, 1, 1, 0.35f));
            if (Hueco(r, "Color", ColorJugador.Nombres[c])) coloresAbiertos = true;

            // la ruleta de bailes
            float y = z.y + 2 * (l + 36) + 6;
            Etiq(new Rect(z.x, y, 300, 30), "BAILES", cabezaPanelSt);
            Etiq(new Rect(z.x, y, z.width, 30), "Los de tu ruleta (tecla B)", derechaPeq);
            y += 36;
            const int col = 6; const float s2 = 10; float b = Mathf.Min((z.width - (col - 1) * s2) / col, (z.yMax - 70 - y - s2) / 2);
            for (int i = 0; i < Bailes.Huecos; i++)
            {
                r = new Rect(z.x + i % col * (b + s2), y + i / col * (b + s2), b, b);
                int n = i < Bailes.Ruleta.Count ? Bailes.Ruleta[i] : 0;
                Estampa(r, Cosmeticos.Tipo.Baile, n, Cosmeticos.Buscar(Cosmeticos.Tipo.Baile, n));
                if (Hueco(r, null, n > 0 ? Bailes.Nombres[n - 1] : "Vacío")) { casillaRuleta = i; huecoAbierto = Cosmeticos.Tipo.Baile; }
            }
            // para no pensar
            float mitad = (z.width - sep) / 2;
            if (Boton(new Rect(z.x, z.yMax - 56, mitad, 56), "Aleatorio", botonComprar, "repetir"))
            {
                Personajes.Elegir(Random.Range(0, Personajes.Cantidad)); ElegirColor(Random.Range(0, ColorJugador.Colores.Length));
                Cosmeticos.Aleatorio(); Probador.Fiesta();
            }
            if (Boton(new Rect(z.x + mitad + sep, z.yMax - 56, mitad, 56), "Quitármelo todo", null, "cruz")) Cosmeticos.Equipar(new Aspecto());
        }

        // ------------------------------------------------------------------ un hueco abierto
        bool CabezaPanel(Rect z, string nombre, string derecha)
        {
            bool atras = Boton(new Rect(z.x, z.y, 64, 48), "", botonPeq);
            Tema.Girar(180, new Vector2(z.x + 32, z.y + 23)); Tema.Icono(new Rect(z.x + 18, z.y + 9, 28, 28), "flecha", Tema.Acento); Tema.Girar(-180, new Vector2(z.x + 32, z.y + 23));
            Etiq(new Rect(z.x + 80, z.y, z.width - 80, 48), nombre, cabezaPanelSt);
            Etiq(new Rect(z.x, z.y + 12, z.width, 30), derecha, derechaPeq);
            return atras;
        }

        void PanelInventario(Rect z, Cosmeticos.Tipo tipo, ref Aspecto muestra, ref int baila)
        {
            bool bailes = tipo == Cosmeticos.Tipo.Baile;
            int sec = System.Array.FindIndex(Secciones, s => s.tipo == tipo);
            var lista = Cosmeticos.De(tipo);
            if (CabezaPanel(z, Secciones[sec].nombre, $"Tienes {lista.Count(Cosmeticos.Tiene) + (bailes ? Bailes.Gratis : 0)} de {lista.Length + (bailes ? Bailes.Gratis : 0)}")) { huecoAbierto = null; senalado = -1; return; }
            // primero lo que es tuyo; lo demás, detrás y con candado
            var orden = new List<(int num, Cosmeticos.Articulo a)> { (0, null) };
            if (bailes) for (int i = 1; i <= Bailes.Gratis; i++) orden.Add((i, null));
            foreach (var a in lista) if (Cosmeticos.Tiene(a)) orden.Add((a.numero, a));
            foreach (var a in lista) if (!Cosmeticos.Tiene(a) && (!bailes || Bailes.Existe(a.numero))) orden.Add((a.numero, a));

            int actual = bailes ? (casillaRuleta < Bailes.Ruleta.Count ? Bailes.Ruleta[casillaRuleta] : 0) : muestra.En(tipo), mira = senalado >= 0 ? senalado : actual;
            const int col = 5; const float sep = 10, pie = 84; int filas = Mathf.CeilToInt(orden.Count / (float)col);
            float y0 = z.y + 62, abajo = z.yMax - pie; int pag = 0; const int caben = 4;
            if (filas > caben) { pag = PasarPagina(new Rect(z.x, abajo - 42, z.width, 40), z, tipo, orden.Count, caben * col); filas = caben; abajo -= 52; }
            float l = Mathf.Min((z.width - (col - 1) * sep) / col, (abajo - y0 - (filas - 1) * sep) / filas);
            for (int k = 0; k < filas * col && pag * filas * col + k < orden.Count; k++)
            {
                int i = pag * filas * col + k;
                var (num, a) = orden[i];
                var r = new Rect(z.x + k % col * (l + sep), y0 + k / col * (l + sep), l, l);
                bool tiene = a == null || Cosmeticos.Tiene(a);
                Estampa(r, tipo, num, a);
                if (!tiene) { Tema.Caja(new Rect(r.x + 4, r.y + 4, l - 8, l - 8), new Color(0.03f, 0.09f, 0.12f, 0.6f), 4); Tema.Icono(new Rect(r.center.x - 15, r.center.y - 24, 30, 30), "candado", Tema.Tinta); }
                if (num == actual) { MarcoElegido(r, Oro, 4); Tema.Icono(new Rect(r.xMax - 30, r.y + 8, 22, 22), "hecho", Tema.Acento); }
                if (r.Contains(Event.current.mousePosition)) mira = num;
                if (!Hueco(r, null, num == 0 ? "Nada" : bailes ? Bailes.Nombres[num - 1] : a.nombre)) continue;
                if (!tiene) senalado = num;
                else if (bailes) Bailes.PonerEn(casillaRuleta, num);
                else Cosmeticos.Equipar(tipo, num);
            }
            if (bailes) baila = mira; else muestra = muestra.Con(tipo, mira);

            // abajo, lo que se está mirando
            var pieR = new Rect(z.x, z.yMax - pie + 12, z.width, pie - 12);
            Tema.Placa(pieR, Tema.Panel);
            var am = Cosmeticos.Buscar(tipo, mira); bool mio = am == null || Cosmeticos.Tiene(am);
            float ancho = pieR.width - (mio ? 32 : 320);
            Etiq(new Rect(pieR.x + 18, pieR.y + 8, ancho, 30), mira == 0 ? "Nada" : bailes ? Bailes.Nombres[mira - 1] : am.nombre, titulo);
            Etiq(new Rect(pieR.x + 18, pieR.y + 40, ancho, 28), am != null ? am.descripcion : mira == 0 ? "Tu personaje, tal cual." : "Viene de serie.", pequeno);
            if (!mio && Boton(new Rect(pieR.xMax - 292, pieR.y + 9, 278, 54), $"Ver en la tienda · {Cosmeticos.Precio(am)} €", botonComprar)) { seccion = sec; mirando[tipo] = mira; taquillaTienda = true; }
        }

        void PanelColores(Rect z)
        {
            if (CabezaPanel(z, "Color", ColorJugador.Nombres[Mathf.Clamp(Opciones.ColorJugador, 0, ColorJugador.Nombres.Length - 1)])) { coloresAbiertos = false; return; }
            const int col = 4; const float sep = 14; float l = (z.width - (col - 1) * sep) / col;
            for (int c = 0; c < ColorJugador.Colores.Length; c++)
            {
                var r = new Rect(z.x + c % col * (l + sep), z.y + 66 + c / col * (l + sep), l, l);
                Tema.Ranura(r); Tema.Caja(new Rect(r.x + 4, r.y + 4, l - 8, l - 8), ColorJugador.Colores[c], 4); Brillo(new Rect(r.x + 4, r.y + 4, l - 8, l - 8), new Color(1, 1, 1, 0.35f));
                if (c == Opciones.ColorJugador) MarcoElegido(r, Oro, 4);
                if (Hueco(r, null, ColorJugador.Nombres[c])) ElegirColor(c);
            }
        }

        void ElegirColor(int c)
        {
            Opciones.ColorJugador = c; Opciones.Guardar();
            var yo = Jugador.Local;
            if (yo && yo.red && yo.red.IsSpawned) yo.red.CambiarColor(c);
            else if (yo) yo.GetComponent<ColorJugador>()?.Poner(c);
        }

        // ------------------------------------------------------------------ conjuntos guardados
        void PanelConjuntos(Rect z)
        {
            Etiq(new Rect(z.x, z.y, z.width, 34), "CONJUNTOS", cabezaPanelSt);
            const float sep = 12; int n = Cosmeticos.Conjuntos; float h = (z.height - 44 - (n - 1) * sep) / n;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(z.x, z.y + 44 + i * (h + sep), z.width, h);
                bool hay = Cosmeticos.Conjunto(i, out var quien, out var color, out var a);
                Tema.Placa(r, Tema.Panel);
                var f = new Rect(r.x + 10, r.y + 10, h - 20, h - 20);
                if (hay)
                {
                    var c = a.skin > 0 ? Cosmeticos.Color(Cosmeticos.Buscar(Cosmeticos.Tipo.Skin, a.skin)) : ColorJugador.Colores[color];
                    Tema.Ranura(f); Tema.Caja(new Rect(f.x + 3, f.y + 3, f.width - 6, f.height - 6), Color.Lerp(Tema.Fondo, c, 0.4f), 4); Brillo(new Rect(f.x + 3, f.y + 3, f.width - 6, f.height - 6), Tema.ConAlfa(c, 0.8f));
                    Texture foto = a.skin > 0 ? FotoTienda(Cosmeticos.Pieza(Cosmeticos.Tipo.Skin, a.skin)) : Personajes.Retrato(quien);
                    if (foto) GUI.DrawTexture(new Rect(f.x + 4, f.y + 4, f.width - 8, f.height - 8), foto, ScaleMode.ScaleToFit);
                }
                else { Tema.Ranura(f); Tema.Icono(new Rect(f.center.x - 14, f.center.y - 14, 28, 28), "caja", Tema.Linea); }
                float x = f.xMax + 10, an = r.xMax - x - 10;
                Etiq(new Rect(x, r.y + 8, an, 24), hay ? $"Conjunto {i + 1}" : "Vacío", pequeno);
                float bh = Mathf.Min(40, (h - 48) / 2);
                GUI.enabled = hay;
                if (Boton(new Rect(x, r.y + 34, an, bh), "Ponérmelo", hay ? botonPeqSel : botonPeq)) { Cosmeticos.PonerConjunto(i, ElegirColor); Probador.Fiesta(); }
                GUI.enabled = true;
                if (Boton(new Rect(x, r.y + 38 + bh, an, bh), "Guardar", botonPeq)) Cosmeticos.GuardarConjunto(i);
            }
        }
    }
}
