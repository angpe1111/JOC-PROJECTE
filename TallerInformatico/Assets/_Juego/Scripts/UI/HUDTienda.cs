using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>La tienda: pasivas para el equipo y cosméticos (skins, accesorios, efectos, bailes y títulos), con tu personaje de maniquí.</summary>
    public partial class HUD
    {
        static readonly (string nombre, string icono, Cosmeticos.Tipo? tipo)[] Secciones =
        {
            ("Pasivas", "llave", null), ("Skins", "persona", Cosmeticos.Tipo.Skin), ("Cabeza", "corona", Cosmeticos.Tipo.Cabeza), ("Cara", "escudo", Cosmeticos.Tipo.Cara),
            ("Espalda", "caja", Cosmeticos.Tipo.Espalda), ("Efectos", "llama", Cosmeticos.Tipo.Estela), ("Bailes", "zapatilla", Cosmeticos.Tipo.Baile), ("Títulos", "papel", Cosmeticos.Tipo.Titulo),
        };
        int seccion;
        bool tiendaEnSala;
        /// <summary>Lo que se está mirando en cada sección (0 = nada puesto).</summary>
        readonly Dictionary<Cosmeticos.Tipo, int> mirando = new Dictionary<Cosmeticos.Tipo, int>();
        readonly Dictionary<string, Texture2D> fotosTienda = new Dictionary<string, Texture2D>();
        GUIStyle fichaSt, precioSt, precioCaroSt, etiquetaPeqSt, rotuloSt, descripcionSt, pasivaSt, pasivaPersonajeSt, graciasSt, botonPasiva;

        void EstilosTienda()
        {
            if (fichaSt != null) return;
            fichaSt = Tema.Texto(15, Tema.Tinta, true, TextAnchor.MiddleCenter, true);
            precioSt = Tema.Texto(17, Tema.Acento, true, TextAnchor.MiddleLeft);
            precioCaroSt = Tema.Texto(17, Tema.Apagado, true, TextAnchor.MiddleLeft);
            etiquetaPeqSt = Tema.Texto(13, Tema.TintaOscura, true, TextAnchor.MiddleCenter);
            rotuloSt = Tema.Texto(26, Tema.Tinta, true, TextAnchor.MiddleCenter);
            descripcionSt = Tema.Texto(17, Tema.Apagado, false, TextAnchor.UpperCenter, true);
            pasivaSt = Tema.Texto(18, Tema.Tinta, true, TextAnchor.MiddleLeft, true);
            pasivaPersonajeSt = Tema.Texto(16, Tema.Tinta, true, TextAnchor.MiddleLeft); pasivaPersonajeSt.clipping = TextClipping.Clip;
            graciasSt = Tema.Texto(14, Tema.Info, true, TextAnchor.MiddleLeft);
            botonPasiva = Tema.Boton(18, true);
        }

        Texture2D FotoTienda(string clave)
        {
            if (!fotosTienda.TryGetValue(clave, out var f)) fotosTienda[clave] = f = Resources.Load<Texture2D>("Cosmeticos/Fotos/" + clave);
            return f;
        }

        void PaginaTienda(float W, float H, System.Action volver)
        {
            EstilosMenu(); EstilosTienda(); EstilosTaquilla();
            Cabecera(W, H, "TIENDA", "tienda");
            float m = Mathf.Max(40, W / 2 - 710), total = W - 2 * m, bw = (total - 8 * (Secciones.Length - 1)) / Secciones.Length;
            for (int i = 0; i < Secciones.Length; i++)
                if (Boton(new Rect(m + i * (bw + 8), 136, bw, 50), Secciones[i].nombre, i == seccion ? botonPeqSel : botonPeq, Secciones[i].icono)) seccion = i;

            var zona = new Rect(m, 204, total, H - 104 - 204);
            if (Secciones[seccion].tipo is Cosmeticos.Tipo tipo)
            {
                if (!mirando.ContainsKey(tipo)) mirando[tipo] = tipo == Cosmeticos.Tipo.Baile ? (Bailes.Existe(Bailes.Gratis + 1) ? Bailes.Gratis + 1 : 1) : Cosmeticos.Puesto.En(tipo);
                const float panel = 470;
                Fichas(tipo, new Rect(zona.x, zona.y, zona.width - panel - 24, zona.height));
                Probarse(tipo, new Rect(zona.xMax - panel, zona.y, panel, zona.height));
            }
            else Pasivas(zona);
            if (Boton(new Rect(W / 2 - 160, H - 88, 320, 60), "Volver")) volver();
        }

        // ------------------------------------------------------------------ pasivas del taller
        void Pasivas(Rect z)
        {
            Etiq(new Rect(z.x, z.y - 4, z.width, 30), $"Dinero: {Progreso.Dinero} €   (los puntos de cada turno se suman aquí)", centroNormal);
            Etiq(new Rect(z.x, z.y + 26, z.width, 26), "Cada nivel suma lo que pone. En multijugador valen para todo el equipo: cuenta la más alta que tenga cualquiera de vosotros.", pequenoCentro);
            const int col = 5; const float sep = 12;
            int filas = Mathf.CeilToInt(Progreso.CantidadMejoras / (float)col);
            float y = z.y + 62, cw = (z.width - (col - 1) * sep) / col, ch = Mathf.Min(228, (z.yMax - y - (filas - 1) * sep) / filas);
            for (int i = 0; i < Progreso.CantidadMejoras; i++) Pasiva(new Rect(z.x + i % col * (cw + sep), y + i / col * (ch + sep), cw, ch), (Progreso.Mejora)i);
        }

        void Pasiva(Rect r, Progreso.Mejora m)
        {
            int nv = Progreso.NivelPropio(m), grupo = Mathf.Max(nv, Progreso.Nivel(m));
            Tema.Placa(r, grupo > 0 ? Tema.PanelAlto : Tema.Panel);
            Tema.Ranura(new Rect(r.x + 14, r.y + 14, 62, 62)); Tema.Icono(new Rect(r.x + 24, r.y + 24, 42, 42), Progreso.Icono(m), grupo > 0 ? Tema.Acento : Tema.Apagado);
            Etiq(new Rect(r.x + 86, r.y + 10, r.width - 94, 42), Progreso.Nombre(m), pasivaSt);
            Pilotos(new Vector2(r.x + 87, r.y + 56), 20, nv, grupo);
            Etiq(new Rect(r.x + 16, r.y + 86, r.width - 32, 64), Progreso.Descripcion(m), pequeno);
            if (grupo > nv) Etiq(new Rect(r.x + 16, r.yMax - 78, r.width - 32, 22), $"Nivel {grupo} gracias al equipo", graciasSt);
            bool max = nv >= Progreso.NivelMaximo;
            GUI.enabled = !max && Progreso.Dinero >= Progreso.Precio(m);
            if (Boton(new Rect(r.x + 14, r.yMax - 54, r.width - 28, 42), max ? "Máximo" : $"Comprar {Progreso.Precio(m)} €", max ? boton : botonPasiva)) Progreso.Comprar(m);
            GUI.enabled = true;
        }

        /// <summary>Un piloto por nivel: en verde los que has comprado tú y en azul los que pone un compañero.</summary>
        static void Pilotos(Vector2 p, float lado, int mios, int grupo)
        {
            for (int k = 0; k < Progreso.NivelMaximo; k++)
            {
                var luz = new Rect(p.x + k * (lado + 5), p.y, lado, lado);
                Tema.Ranura(luz);
                Tema.Caja(new Rect(luz.x + 4, luz.y + 4, lado - 8, lado - 8), k < mios ? Tema.Ok : k < grupo ? Tema.Info : Tema.Hex(0x1C3D4A), 2);
            }
        }

        /// <summary>
        /// Las pasivas que valen ahora mismo (sala y pausa): las de la tienda, con el nivel más alto del equipo, y las de los personajes que juegan.
        /// Al pasar el ratón por encima se explica cada una.
        /// </summary>
        void PanelPasivas(float x, float y, float W)
        {
            float an = Mathf.Min(452, W - x - 24);
            if (an < 380) return;   // en una pantalla estrecha no cabe
            EstilosTienda();
            const float alto = 622; const int col = 5;
            var raton = Event.current.mousePosition; string dice = null;
            Tema.Placa(new Rect(x, y, an, alto), Tema.Panel, true);
            Etiq(new Rect(x + 24, y + 14, an - 48, 38), Jugador.Todos.Count > 1 ? "Pasivas del equipo" : "Tus pasivas", titulo);
            float paso = (an - 48 + 8) / col, yy = y + 62;
            for (int i = 0; i < Progreso.CantidadMejoras; i++)
            {
                var m = (Progreso.Mejora)i;
                int mio = Progreso.NivelPropio(m), nv = Progreso.Nivel(m);
                var r = new Rect(x + 24 + i % col * paso, yy + i / col * 80, paso - 8, 72);
                Tema.Ranura(r);
                Tema.Icono(new Rect(r.center.x - 18, r.y + 8, 36, 36), Progreso.Icono(m), nv > 0 ? Tema.Acento : Tema.ConAlfa(Tema.Apagado, 0.45f));
                Pilotos(new Vector2(r.center.x - 23, r.yMax - 20), 12, Mathf.Min(mio, nv), nv);
                if (r.Contains(raton)) dice = Progreso.Nombre(m) + "\n" + Progreso.Descripcion(m);
            }
            yy += 3 * 80 + 6;
            for (int p = 0; p < Personajes.Cantidad; p++)
            {
                if (!Personajes.EnEquipo(p)) continue;
                var r = new Rect(x + 24, yy, an - 48, 38);
                var foto = Personajes.Retrato(p);
                if (foto) GUI.DrawTexture(new Rect(r.x, r.y, 38, 38), foto, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(r.x + 48, r.y + 8, r.width - 48, 24), Idioma.Titular(Personajes.Pasivas[p][0]) + " · " + Idioma.Titular(Personajes.Pasivas[p][1]), pasivaPersonajeSt);
                if (r.Contains(raton)) dice = Personajes.Pasivas[p][0] + "\n" + Personajes.Pasivas[p][1];
                yy += 42;
            }
            Etiq(new Rect(x + 24, y + alto - 96, an - 48, 86), dice ?? "Pasa el ratón por encima para ver qué hace cada una.", pequeno);
        }

        // ------------------------------------------------------------------ cosméticos: las fichas
        static bool LlevaPuesto(Cosmeticos.Tipo t, int n) => t == Cosmeticos.Tipo.Baile ? Bailes.EnRuleta(n) : Cosmeticos.Puesto.En(t) == n;

        void Fichas(Cosmeticos.Tipo tipo, Rect z)
        {
            const int col = 5; const float sep = 12;
            bool bailes = tipo == Cosmeticos.Tipo.Baile;
            var lista = Cosmeticos.De(tipo);
            int serie = bailes ? Bailes.Gratis : 1, n = serie + lista.Length, filas = Mathf.CeilToInt(n / (float)col);   // delante, los bailes de serie o la ficha de «Nada»
            // si no caben con un tamaño que se vea bien, van por páginas
            int caben = Mathf.Max(1, Mathf.FloorToInt((z.height - 52 + sep) / (200 + sep))), pag = 0;
            if (filas > caben) { pag = PasarPagina(new Rect(z.x, z.yMax - 40, z.width, 40), z, tipo, n, caben * col); filas = caben; z.height -= 52; }
            float cw = (z.width - (col - 1) * sep) / col, ch = Mathf.Min(248, (z.height - (filas - 1) * sep) / filas);
            for (int k = 0; k < filas * col && pag * filas * col + k < n; k++)
            {
                int i = pag * filas * col + k;
                var a = i < serie ? null : lista[i - serie];
                int num = bailes ? i + 1 : i;
                if (bailes && !Bailes.Existe(num)) continue;
                Ficha(new Rect(z.x + k % col * (cw + sep), z.y + k / col * (ch + sep), cw, ch), tipo, num, a);
            }
        }

        readonly Dictionary<Cosmeticos.Tipo, int> paginasFichas = new Dictionary<Cosmeticos.Tipo, int>();
        /// <summary>Flechas y puntos para pasar de página (también con la rueda del ratón encima de «zona»). Devuelve la página que toca.</summary>
        int PasarPagina(Rect barra, Rect zona, Cosmeticos.Tipo tipo, int total, int porPagina)
        {
            int hay = Mathf.CeilToInt(total / (float)porPagina);
            paginasFichas.TryGetValue(tipo, out int p); p = Mathf.Clamp(p, 0, hay - 1);
            float cx = barra.center.x, an = hay * 22; int nueva = p;
            for (int s = -1; s <= 1; s += 2)
            {
                var b = new Rect(cx + s * (an / 2 + 48) - 32, barra.y, 64, 40);
                GUI.enabled = p + s >= 0 && p + s < hay;
                if (Boton(b, "", botonPeq)) nueva = p + s;
                if (s < 0) Tema.Girar(180, b.center);
                Tema.Icono(new Rect(b.center.x - 12, b.center.y - 12, 24, 24), "flecha", GUI.enabled ? Tema.Acento : Tema.Apagado);
                if (s < 0) Tema.Girar(-180, b.center);
                GUI.enabled = true;
            }
            for (int k = 0; k < hay; k++) Tema.Caja(new Rect(cx - an / 2 + k * 22 + 5, barra.center.y - 6, 12, 12), k == p ? Tema.Acento : Tema.Hex(0x1C3D4A), 6);
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && zona.Contains(e.mousePosition)) { nueva = Mathf.Clamp(p + (e.delta.y > 0 ? 1 : -1), 0, hay - 1); e.Use(); }
            return paginasFichas[tipo] = nueva;
        }

        void Ficha(Rect r, Cosmeticos.Tipo tipo, int num, Cosmeticos.Articulo a)
        {
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger); mirando[tipo] = num; }
            bool baile = tipo == Cosmeticos.Tipo.Baile, visto = mirando[tipo] == num, encima = r.Contains(Event.current.mousePosition), tiene = a == null || Cosmeticos.Tiene(a), puesto = LlevaPuesto(tipo, num);
            Tema.Placa(r, encima || visto ? Tema.PanelAlto : Tema.Panel);
            const float pie = 70;
            var hueco = new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - pie - 10);
            Estampa(hueco, tipo, num, a);
            if (visto) MarcoElegido(r, Oro);
            Etiq(new Rect(r.x + 4, r.yMax - pie, r.width - 8, 38), baile ? Bailes.Nombres[num - 1] : a != null ? a.nombre : "Nada", fichaSt);
            var pieR = new Rect(r.x + 8, r.yMax - 31, r.width - 16, 24);
            if (puesto) Tema.Etiqueta(new Rect(r.center.x - 58, pieR.y, 116, 24), Idioma.T(baile ? "EN LA RULETA" : "PUESTO"), etiquetaPeqSt, Tema.Acento);
            else if (tiene) { if (a != null || baile) Etiq(pieR, "Tuyo", pequenoCentro); }
            else
            {
                int p = Cosmeticos.Precio(a); bool llega = Progreso.Dinero >= p;
                Tema.Icono(new Rect(r.center.x - 46, pieR.y + 2, 20, 20), "moneda", llega ? Tema.Acento : Tema.Apagado);
                GUI.Label(new Rect(r.center.x - 20, pieR.y, 90, 24), p + " €", llega ? precioSt : precioCaroSt);
                if (Cosmeticos.EnOferta(a)) Tema.Etiqueta(new Rect(hueco.xMax - 62, hueco.y + 4, 58, 24), $"-{Cosmeticos.Rebaja} %", etiquetaPeqSt, Tema.Peligro);
            }
        }

        // ------------------------------------------------------------------ cosméticos: el probador
        void Probarse(Cosmeticos.Tipo tipo, Rect r)
        {
            bool baile = tipo == Cosmeticos.Tipo.Baile;
            int num = mirando[tipo];
            var a = Cosmeticos.Buscar(tipo, num);
            Tema.Placa(r, Tema.Panel, true);
            var vista = new Rect(r.x + 26, r.y + 26, r.width - 52, r.height - 296);
            Tema.Ranura(new Rect(vista.x - 4, vista.y - 4, vista.width + 8, vista.height + 8));
            var aspecto = Cosmeticos.Puesto;
            if (!baile) aspecto = aspecto.Con(tipo, num);
            Tema.Caja(vista, Tema.Hex(0x1A3B4D), 4);
            Brillo(vista, Tema.ConAlfa(num == 0 ? Tema.Linea : Cosmeticos.Color(a), 0.7f));
            var foto = Probador.Vista(aspecto, baile ? num : 0, tipo);
            if (foto) GUI.DrawTexture(vista, foto, ScaleMode.ScaleAndCrop);
            var e = Event.current;
            if (e.type == EventType.MouseDrag && vista.Contains(e.mousePosition)) { Probador.Girar(-e.delta.x * 0.6f); e.Use(); }
            if (tipo == Cosmeticos.Tipo.Titulo && num > 0)
            {   // como lo verán los demás, encima de la cabeza
                Etiq(new Rect(vista.x, vista.y + 10, vista.width, 32), Opciones.Nombre, centroNormal);
                Etiq(new Rect(vista.x, vista.y + 38, vista.width, 28), Cosmeticos.NombreTitulo(num), oroCentroPeq);
            }
            else Etiq(new Rect(vista.x, vista.yMax - 28, vista.width, 24), "Arrastra para girarlo", pequenoCentro);

            float x = r.x + 26, an = r.width - 52, y = vista.yMax + 14;
            Etiq(new Rect(x, y, an, 38), baile ? Bailes.Nombres[num - 1] : a != null ? a.nombre : "Nada", rotuloSt);
            if (num > 0) RotuloRareza(new Rect(x, y + 34, an, 24), a);
            Etiq(new Rect(x, y + 60, an, 48), a != null ? a.descripcion : baile ? "Viene de serie." : "Tu personaje, tal cual.", descripcionSt);
            bool tiene = a == null || Cosmeticos.Tiene(a), puesto = LlevaPuesto(tipo, num);
            var bot = new Rect(x, r.yMax - 116, an, 62); var nota = new Rect(x, r.yMax - 48, an, 26);
            if (!tiene)
            {
                int p = Cosmeticos.Precio(a), falta = p - Progreso.Dinero;
                if (Cosmeticos.EnOferta(a)) Etiq(new Rect(x, bot.y - 30, an, 26), $"Oferta de hoy: antes {a.precio} €", oroCentroPeq);
                GUI.enabled = falta <= 0;
                if (Boton(bot, $"Comprar {p} €", botonComprar) && Cosmeticos.Comprar(a)) Probador.Fiesta();
                GUI.enabled = true;
                Etiq(nota, falta > 0 ? $"Te faltan {falta} €" : baile ? "Se pone solo en tu ruleta" : "Se te pone al momento", pequenoCentro);
            }
            else if (baile)
            {
                if (Boton(bot, puesto ? "Quitar de la ruleta" : "Poner en la ruleta", puesto ? boton : botonComprar)) Bailes.PonerEnRuleta(num, !puesto);
                Etiq(nota, $"En tu ruleta: {Bailes.Ruleta.Count} de {Bailes.Huecos}", pequenoCentro);
            }
            else if (num == 0)
            {
                if (puesto) Etiq(bot, "Ahora no llevas nada aquí", centroNormal);
                else if (Boton(bot, "Quitar lo que llevo")) Cosmeticos.Equipar(tipo, 0);
            }
            else if (Boton(bot, puesto ? "Quitar" : "Ponérmelo", puesto ? boton : botonComprar)) Cosmeticos.Equipar(tipo, puesto ? 0 : num);
        }
    }
}
