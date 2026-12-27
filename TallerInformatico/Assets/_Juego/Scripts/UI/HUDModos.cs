using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Página «Más modos»: reto del día, turno infinito, turno tranquilo, misiones de la semana y lo que se lleva hecho.</summary>
    public partial class HUD
    {
        bool modosEnSala;

        void PaginaModos(GestorPartida gp, float W, float H, System.Action volver)
        {
            if (garaje) { PaginaGaraje(gp, W, H, () => garaje = false); return; }
            EstilosMenu();
            Cabecera(W, H, "MÁS MODOS", "estrella");
            float x = W / 2 - 710, y = 146, an = 700;
            var reto = GestorPartida.NivelReto(GestorPartida.Hoy);
            // ---- reto del día, con sus dos reglas ----
            var r = new Rect(x, y, an, 236);
            if (TarjetaModo(r, reto, "estrella", GestorPartida.RecordReto > 0 ? $"Récord {GestorPartida.RecordReto}" : null)) gp.ElegirNivel(GestorPartida.IndiceReto);
            Estrellas(new Rect(r.x + 330, r.y + 8, 120, 40), GestorPartida.EstrellasReto, titulo, 34);
            var reglas = GestorPartida.ReglasDelDia(GestorPartida.Hoy); float ry = r.y + 100;
            foreach (var m in Modificadores.Todos)
            {
                if ((reglas & m.m) == 0) continue;
                Tema.Disco(new Vector2(r.x + 118, ry + 26), 46, m.icono, Tema.Acento, 3);
                Etiq(new Rect(r.x + 156, ry + 4, an - 176, 52), m.efecto, pequeno); ry += 62;
            }
            y += 250;
            int inf = GestorPartida.RecordInfinito;
            if (TarjetaModo(new Rect(x, y, an, 104), GestorPartida.NivelInfinito, "repetir", inf > 0 ? $"Récord {Contrarreloj.Reloj(inf)}" : null)) gp.ElegirNivel(GestorPartida.IndiceInfinito);
            y += 118;
            if (TarjetaModo(new Rect(x, y, an, 104), GestorPartida.NivelRelajado, "cafe", null)) gp.ElegirNivel(GestorPartida.IndiceRelajado);
            y += 118;
            Tema.Placa(new Rect(x, y, an, 158), Tema.Panel);
            if (TarjetaModo(new Rect(x, y, an, 104), GestorPartida.NivelReparto, "furgoneta", Reparto.Record > 0 ? $"Récord {Reparto.Record} €" : null)) gp.ElegirNivel(GestorPartida.IndiceReparto);
            if (TarjetaGaraje(new Rect(x + 8, y + 104, an - 28, 50))) garaje = true;
            y += 172;
            var s = new Rect(x, y, an, 96);
            Tema.Placa(s, Tema.Panel);
            bool sor = Casilla(new Rect(s.x + 20, s.y + 10, an - 40, 44), Modificadores.Sorpresa, "Una regla sorpresa en los turnos normales");
            if (sor != Modificadores.Sorpresa) Modificadores.Sorpresa = sor;
            Etiq(new Rect(s.x + 60, s.y + 56, an - 80, 30), "Cada vez sale una distinta: a oscuras, con goteras, sin mapa...", pequeno);

            // ---- a la derecha: la semana y lo de siempre ----
            x = W / 2 + 10; y = 146;
            Tema.Placa(new Rect(x, y, an, 372), Tema.Panel);
            Etiq(new Rect(x + 24, y + 12, 420, 36), "Misiones de la semana", titulo);
            Etiq(new Rect(x + an - 244, y + 18, 220, 28), Retos.DiasQueQuedan == 1 ? "Último día" : $"Quedan {Retos.DiasQueQuedan} días", derechaPeq);
            float my = y + 62;
            foreach (var m in Retos.DeLaSemana)
            {
                bool hecha = Retos.Hecha(m); int lleva = Retos.Llevas(m);
                Tema.Ranura(new Rect(x + 20, my, an - 40, 92));
                Tema.Icono(new Rect(x + 36, my + 26, 40, 40), hecha ? "hecho" : "tareas", hecha ? Tema.Ok : Tema.Apagado);
                Etiq(new Rect(x + 92, my + 8, an - 260, 34), m.texto, normal);
                Etiq(new Rect(x + an - 190, my + 8, 150, 30), hecha ? "Cobrada" : $"+{m.premio} €", derechaPeq);
                Barra(new Rect(x + 92, my + 54, an - 260, 14), lleva / (float)m.meta, hecha ? Tema.Ok : Tema.Acento);
                Etiq(new Rect(x + an - 190, my + 46, 150, 30), $"{lleva} / {m.meta}", derechaPeq);
                my += 100;
            }
            y += 388;
            Tema.Placa(new Rect(x, y, an, 306), Tema.Panel);
            Etiq(new Rect(x + 24, y + 12, 500, 36), $"Nivel {Retos.Nivel} · {Retos.Rango}", titulo);
            Barra(new Rect(x + 24, y + 58, an - 48, 14), Retos.HastaElSiguiente, Oro);
            void Dato(int i, string icono, string que, string cuanto)
            {
                var d = new Rect(x + 20 + i % 2 * 334, y + 88 + i / 2 * 68, 326, 60);
                Tema.Ranura(d); Tema.Icono(new Rect(d.x + 12, d.y + 14, 32, 32), icono, Tema.Acento);
                Etiq(new Rect(d.x + 56, d.y + 15, 170, 30), que, pequeno); Etiq(new Rect(d.xMax - 116, d.y + 15, 100, 30), cuanto, derechaPeq);
            }
            Dato(0, "llave", "Reparaciones", Retos.Total(Retos.Tipo.Reparar).ToString()); Dato(1, "reloj", "Turnos", Retos.Total(Retos.Tipo.Turnos).ToString());
            Dato(2, "llama", "Fuegos apagados", Retos.Total(Retos.Tipo.Fuegos).ToString()); Dato(3, "flecha", "Piezazos", Retos.Total(Retos.Tipo.Piezazos).ToString());
            Dato(4, "zapatilla", "Kilómetros", (Retos.Total(Retos.Tipo.Metros) / 1000f).ToString("0.0")); Dato(5, "estrella", "Mejor racha", Retos.Total(Retos.Tipo.Racha).ToString());
            if (Boton(new Rect(W / 2 - 160, 920, 320, 60), "Volver")) volver();
        }

        bool TarjetaModo(Rect r, NivelDef n, string icono, string record)
        {
            bool pulsa = GUI.Button(r, GUIContent.none, GUIStyle.none), encima = r.Contains(Event.current.mousePosition);
            if (pulsa) GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger);
            Tema.Placa(r, encima ? Tema.PanelAlto : Tema.Panel); if (encima) Tema.Marco(r, Color.clear, Tema.Acento);
            Tema.Ranura(new Rect(r.x + 14, r.y + 14, 72, 72)); Tema.Icono(new Rect(r.x + 29, r.y + 29, 42, 42), icono, Tema.Acento);
            Etiq(new Rect(r.x + 104, r.y + 8, 320, 48), n.nombre, titulo);
            Etiq(new Rect(r.x + 104, r.y + 50, 400, 48), n.descripcion, pequeno);
            if (record != null) Etiq(new Rect(r.xMax - 180, r.y + 72, 160, 28), record, pequenoCentro);
            GUI.Box(new Rect(r.xMax - 180, r.y + 14, 160, 54), Idioma.T("Jugar"), encima ? botonGrande : boton);
            return pulsa;
        }

        /// <summary>En el turno, las reglas raras que hay puestas: un dibujo por cada una.</summary>
        void ChapasModificadores(float W)
        {
            float x = W - 384;
            foreach (var m in Modificadores.Todos)
                if (Modificadores.Hay(m.m)) { Tema.Disco(new Vector2(x, 164), 46, m.icono, Tema.Acento, 3); x -= 54; }
        }

        // ------------------------------------------------------------------ pulsar dos veces, y consejos mientras se espera
        string dudando; float dudaHasta;
        bool Seguro(string que) => dudando == que && Time.unscaledTime < dudaHasta;
        /// <summary>Verdadero a la segunda pulsación (la primera solo pregunta).</summary>
        bool Confirmar(string que)
        {
            if (Seguro(que)) { dudando = null; return true; }
            dudando = que; dudaHasta = Time.unscaledTime + 3f; return false;
        }

        static readonly string[] Consejos =
        {
            "Con las manos llenas se anda más despacio: el carrito lleva varias piezas.", "Un equipo caído sigue quitando uptime hasta que lo arregles.",
            "Lanzar una pieza a la cabeza de un compañero lo tira al suelo. Tú verás.", "Encadena reparaciones sin que se caiga nada: la racha da más puntos.",
            "Si se va la luz, lo primero es el cuadro eléctrico.", "El café te hace correr más. El segundo, también.",
            "Señala una avería para que tus compañeros la vean en su pantalla.", "Las cajas del proveedor llegan por el muelle: hay que ir a buscarlas.",
            "Los fuegos crecen: el extintor, siempre cerca.", "El reto del día es el mismo para todos y cambia a medianoche (hora universal).",
        };
        int consejo = -1; float consejoHasta;
        void Consejo(float W, float H)
        {
            if (consejo < 0 || Time.unscaledTime > consejoHasta) consejo = Random.Range(0, Consejos.Length);
            consejoHasta = Time.unscaledTime + 1f;
            Tema.Placa(new Rect(W / 2 - 560, H * 0.72f - 12, 1120, 64), Tema.ConAlfa(Tema.Panel, 0.92f));
            Tema.Icono(new Rect(W / 2 - 540, H * 0.72f + 4, 32, 32), "ayuda", Tema.Acento);
            Etiq(new Rect(W / 2 - 490, H * 0.72f, 1020, 40), Consejos[consejo], centroNormal);
        }

        /// <summary>El último sonido importante, escrito, con una flecha hacia el lado del que viene.</summary>
        void SubtituloSonido(float derecha)
        {
            if (!Opciones.Subtitulos || GestorSonido.Subtitulado == null || Time.unscaledTime > GestorSonido.SubtituloHasta) return;
            string lado = ""; var j = Jugador.Local;
            if (j && j.camara && GestorSonido.SubtituloDonde.HasValue)
            {
                float x = j.camara.transform.InverseTransformPoint(GestorSonido.SubtituloDonde.Value).x;
                lado = x < -1.5f ? "‹  " : x > 1.5f ? "›" : "";
            }
            string t = Idioma.T(GestorSonido.Subtitulado); if (lado == "›") t += "  ›"; else t = lado + t;
            float an = 420, W = Screen.width / GUI.matrix.m00, H = Screen.height / GUI.matrix.m11;
            var r = new Rect((W - an) / 2, H - 232, an, 40);
            Tema.Caja(r, Tema.ConAlfa(Tema.Fondo, 0.82f), 6);
            GUI.Label(r, t, pequenoCentro);
        }

        // ------------------------------------------------------------------ red: volver a entrar y el retardo
        /// <summary>«Volver a entrar», si se ha perdido la conexión con una partida.</summary>
        void VolverAEntrar(float W, float y)
        {
            if (string.IsNullOrEmpty(Red.UltimoError) || !Red.PuedeVolver) return;
            if (Boton(new Rect(W / 2 - 160, y, 320, 56), "Volver a entrar", null, "repetir")) Red.VolverAEntrar();
        }
        /// <summary>En la pausa: quién está en la partida, con su color y su retardo.</summary>
        void ListaJugadores(float x, float y)
        {
            int n = 0; foreach (var j in Jugador.Todos) if (j && j.red) n++;
            Tema.Placa(new Rect(x, y, 400, 66 + n * 42), Tema.Panel);
            Etiq(new Rect(x + 20, y + 12, 360, 34), $"Jugadores ({n}/{Red.MaxJugadores})", titulo);
            float yy = y + 56;
            foreach (var j in Jugador.Todos)
            {
                if (!j || !j.red) continue;
                CajaLisa(new Rect(x + 20, yy + 6, 20, 20), ColorJugador.De(j));
                GUI.Label(new Rect(x + 50, yy, 220, 32), j.red.NombreMostrado, normal);
                Retardo(j, new Rect(x + 282, yy, 110, 32)); yy += 42;
            }
        }
        void Retardo(Jugador j, Rect r)
        {
            int ms = Red.Retardo(j); if (ms < 0) return;
            var c = ms < 80 ? Tema.Ok : ms < 160 ? Tema.Acento : Tema.Peligro;
            for (int i = 0; i < 3; i++) Tema.Caja(new Rect(r.x + i * 9, r.y + 24 - (i + 1) * 7, 6, (i + 1) * 7), i < (ms < 80 ? 3 : ms < 160 ? 2 : 1) ? c : Tema.Linea, 1);
            GUI.Label(new Rect(r.x + 34, r.y + 1, 80, 28), $"{ms} ms", pequeno);
        }
    }
}
