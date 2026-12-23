using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Interfaz provisional con IMGUI (no necesita prefabs ni paquetes):
    /// averías activas arriba, misiones a la derecha, uptime/temperatura/puntos/tiempo, avisos y pantalla final.
    /// Para el juego final conviene rehacerla con UI Toolkit o uGUI.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        GUIStyle titulo, normal, pequeno, grande, centrado, normalAjustado;
        // estilos derivados: se crean una sola vez (antes se creaban decenas en cada dibujado)
        GUIStyle ayudaSt, centroNormal, resbalaSt, derechaPeq, subtituloPeq, errorSt, portadaSt, subPortadaSt, oroNormal, oroCentro, oroCentroPeq, oroTitulo, campoSt, oroCentroTitulo, pequenoCentro, avisoSt;
        Texture2D blanco;
        static readonly Color Oro = Tema.Acento, EstrellaApagada = Tema.Linea;

        void Start()
        {
            useGUILayout = false;   // no se usa GUILayout: así Unity se ahorra una pasada entera por fotograma
            // al volver de una partida en red (o si no se ha podido entrar), abrir directamente Multijugador
            if (Red.AbrirMultijugador) { Red.AbrirMultijugador = false; pagina = Pagina.Multijugador; }
        }

        void Estilos()
        {
            if (titulo != null) return;
            blanco = Texture2D.whiteTexture;
            // una escala de texto y una paleta (ver Tema)
            normal = Tema.Texto(Tema.TNormal, Tema.Tinta, true);
            normalAjustado = Tema.Texto(Tema.TNormal, Tema.Tinta, true, TextAnchor.UpperLeft, true);   // con salto de línea (tutorial, novedades)
            titulo = Tema.Texto(Tema.TTitulo, Tema.Tinta, true);
            pequeno = Tema.Texto(Tema.TPequeno, Tema.Apagado, false, TextAnchor.UpperLeft, true);
            grande = Tema.Texto(Tema.TGrande, Tema.Tinta, true, TextAnchor.MiddleCenter);
            centrado = Tema.Texto(Tema.TTitulo, Tema.Tinta, true, TextAnchor.MiddleCenter);
            ayudaSt = Tema.Texto(22, Tema.Tinta, true, TextAnchor.UpperCenter);
            centroNormal = Tema.Texto(Tema.TNormal, Tema.Tinta, true, TextAnchor.MiddleCenter);
            resbalaSt = Tema.Texto(Tema.TNormal, Tema.Info, true, TextAnchor.MiddleCenter);
            derechaPeq = Tema.Texto(Tema.TPequeno, Tema.Apagado, false, TextAnchor.MiddleRight);
            subtituloPeq = Tema.Texto(Tema.TNormal, Tema.Apagado, false, TextAnchor.MiddleCenter);
            errorSt = Tema.Texto(Tema.TNormal, Tema.Peligro, true, TextAnchor.MiddleCenter);
            portadaSt = Tema.Texto(Tema.TPortada, Tema.Tinta, true, TextAnchor.MiddleLeft);
            subPortadaSt = Tema.Texto(Tema.TTitulo, Tema.Acento, false, TextAnchor.MiddleLeft);
            oroNormal = Tema.Texto(Tema.TNormal, Oro, true);
            oroTitulo = Tema.Texto(Tema.TTitulo, Oro, true);
            oroCentro = Tema.Texto(Tema.TNormal, Oro, true, TextAnchor.MiddleCenter);
            oroCentroTitulo = Tema.Texto(Tema.TTitulo, Oro, true, TextAnchor.MiddleCenter);
            oroCentroPeq = Tema.Texto(Tema.TPequeno, Oro, false, TextAnchor.UpperCenter, true);
            pequenoCentro = Tema.Texto(Tema.TPequeno + 2, Tema.Tinta, false, TextAnchor.MiddleCenter, true);
            avisoSt = Tema.Texto(14, Tema.Tinta, false, TextAnchor.MiddleLeft, true);
            campoSt = new GUIStyle(GUI.skin.textField) { fontSize = 24, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(14, 14, 4, 4) };
            if (Tema.Fuente) campoSt.font = Tema.Fuente;
            campoSt.normal.textColor = campoSt.focused.textColor = campoSt.hover.textColor = Tema.Tinta;
        }

        /// <summary>Estrellas dibujadas una a una: las ganadas doradas y las que faltan en gris.</summary>
        void Estrellas(Rect r, int ganadas, GUIStyle s, float paso)
        {
            var old = GUI.contentColor;
            float x = r.x + (r.width - paso * 3) / 2;
            for (int i = 0; i < 3; i++)
            {
                GUI.contentColor = i < ganadas ? Oro : EstrellaApagada;
                Etiq(new Rect(x + i * paso, r.y, paso, r.height), "★", s);
            }
            GUI.contentColor = old;
        }

        /// <summary>Panel del tema: redondeado, salvo los que cubren toda la pantalla.</summary>
        // todo el texto de la interfaz pasa por el traductor (Idioma)
        static void Etiq(Rect r, string t, GUIStyle st) => GUI.Label(r, Idioma.T(t), Idioma.DerechaAIzquierda ? Espejo(st) : st);

        // en árabe, lo que va alineado a la izquierda pasa a la derecha (se lee de derecha a izquierda)
        static readonly System.Collections.Generic.Dictionary<GUIStyle, GUIStyle> espejos = new System.Collections.Generic.Dictionary<GUIStyle, GUIStyle>();
        static GUIStyle Espejo(GUIStyle st)
        {
            if (st == null) return st;
            TextAnchor a = st.alignment, b;
            switch (a)
            {
                case TextAnchor.UpperLeft: b = TextAnchor.UpperRight; break;
                case TextAnchor.MiddleLeft: b = TextAnchor.MiddleRight; break;
                case TextAnchor.LowerLeft: b = TextAnchor.LowerRight; break;
                default: return st;
            }
            if (!espejos.TryGetValue(st, out var e) || e.alignment != b) { e = new GUIStyle(st) { alignment = b }; espejos[st] = e; }
            return e;
        }
        static void Etiq(Rect r, string t) => GUI.Label(r, Idioma.T(t));

        void Caja(Rect r, Color c) => Tema.Caja(r, c, r.height >= 600 || r.width <= 30 || r.height <= 30 ? Mathf.Min(r.height, r.width) / 2f * (r.height >= 600 ? 0 : 1) : Tema.Radio);

        void Barra(Rect r, float f, Color c)
        {
            Tema.Barra(r, f, c);
        }

        // ---- contador de FPS (media suave, se actualiza 4 veces por segundo) ----
        float fpsAcum, fpsTiempo, fpsMostrado, msMostrado; int fpsCuadros;
        void Update()
        {
            fpsAcum += Time.unscaledDeltaTime; fpsCuadros++;
            if ((fpsTiempo += Time.unscaledDeltaTime) < 0.25f) return;
            fpsMostrado = fpsCuadros / Mathf.Max(fpsAcum, 1e-4f); msMostrado = fpsAcum / fpsCuadros * 1000f;
            fpsAcum = 0; fpsCuadros = 0; fpsTiempo = 0;
        }

        void ContadorFps(float W, float H)
        {
            if (!Opciones.MostrarFps || fpsMostrado <= 0) return;
            var c = fpsMostrado >= 55 ? Tema.Ok : fpsMostrado >= 30 ? Tema.Acento : Tema.Peligro;
            var r = new Rect(W - 170, H - 34, 156, 26);
            Caja(r, Tema.ConAlfa(Tema.Fondo, 0.7f));
            var antes = derechaPeq.normal.textColor;
            derechaPeq.normal.textColor = c;
            Etiq(new Rect(r.x, r.y + 4, r.width - 10, 20), $"{fpsMostrado:0} FPS · {msMostrado:0.0} ms", derechaPeq);
            derechaPeq.normal.textColor = antes;
        }

        readonly System.Collections.Generic.List<Servidor> rotosCache = new System.Collections.Generic.List<Servidor>(16);

        static int CompararRotos(Servidor a, Servidor b)
        {
            int c = b.EnLlamas.CompareTo(a.EnLlamas);
            if (c != 0) return c;
            c = (b.Estado == Servidor.EstadoServidor.Caido).CompareTo(a.Estado == Servidor.EstadoServidor.Caido);
            if (c != 0) return c;
            return a.Restante.CompareTo(b.Restante);
        }

        void OnGUI()
        {
            Estilos();
            var gp = GestorPartida.Instancia;
            var ga = GestorAverias.Instancia;
            var gm = GestorMisiones.Instancia;
            // Escalado adaptable a cualquier resolución (720p, 1080p, 2K 2560x1440, 4K, ultrawide o ventana estrecha)
            float esc = Mathf.Max(0.35f, Mathf.Min(Screen.height / 1080f, Screen.width / 1600f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(esc, esc, 1));
            float W = Screen.width / esc, H = Screen.height / esc;
            ContadorFps(W, H);

            if (gp && gp.Fase == GestorPartida.Estado.Menu) { if (Red.Activa) Sala(gp, W, H); else Menu(gp, W, H); return; }
            if (gp && gp.EnPausa) { MenuPausa(gp, W, H); return; }
            if (RecursosRumanos.EnCurso) { RecursosRumanos.Instancia.Dibujar(W, H); return; }
            // la pausa se puede cerrar con Esc desde cualquier página: la próxima vez se abre por el principio
            if (opcionesEnPausa) { opcionesEnPausa = false; Opciones.Guardar(); }
            pagina = Pagina.Inicio; cambiandoJugador = -1;

            // ---- averías activas (arriba, de más urgente a menos) ----
            if (ga)
            {
                float x = 20;
                rotosCache.Clear();
                var eqs = ga.Equipos;
                for (int i = 0; i < eqs.Count; i++)
                    if (eqs[i] && eqs[i].Roto) rotosCache.Add(eqs[i]);
                rotosCache.Sort(CompararRotos);
                int maxVer = Mathf.Min(rotosCache.Count, Mathf.Max(1, Mathf.FloorToInt((W - 380) / 200)));
                for (int i = 0; i < maxVer; i++)
                {
                    var s = rotosCache[i];
                    bool caido = s.Estado == Servidor.EstadoServidor.Caido;
                    var r = new Rect(x, 20, 188, 104);
                    Caja(r, s.EnLlamas ? Tema.Hex(0x4A2608, 0.94f) : caido ? Tema.PeligroOscuro : Tema.Panel);
                    if (GestorSucesos.Instancia && GestorSucesos.Instancia.Vip == s) Tema.Marco(r, Color.clear, Oro);
                    // franja de estado a la izquierda: naranja fuego, rojo caído, ámbar averiado
                    Tema.Caja(new Rect(r.x, r.y + 8, 4, r.height - 16), s.EnLlamas ? Tema.Hex(0xFF8A2A) : caido ? Tema.Peligro : Tema.Acento, 2);
                    Etiq(new Rect(r.x + 8, r.y + 4, 175, 26), s.nombreServidor, normal);
                    Etiq(new Rect(r.x + 8, r.y + 28, 175, 22), s.Averia.nombre, pequeno);
                    if (s.Doble)
                    {
                        // avería para dos
                        Tema.Caja(new Rect(r.xMax - 40, r.y + 8, 32, 22), Tema.Info, 6);
                        EstilosTeclas();
                        GUI.Label(new Rect(r.xMax - 40, r.y + 7, 32, 22), "x2", teclaSt);
                    }
                    if (s.Averia.pieza)
                    {
                        Caja(new Rect(r.x + 8, r.y + 54, 22, 22), s.PiezaPuesta && !s.Averia.herramienta ? Tema.Ok : s.Averia.pieza.color);
                        Etiq(new Rect(r.x + 36, r.y + 55, 150, 22), s.PiezaPuesta && !s.Averia.herramienta ? "pieza puesta" : s.Averia.pieza.nombre, pequeno);
                    }
                    else Etiq(new Rect(r.x + 8, r.y + 55, 175, 22), "solo reparar", pequeno);
                    if (caido) Etiq(new Rect(r.x + 8, r.y + 78, 175, 24), s.EnLlamas ? "¡FUEGO!" : "¡CAÍDO!", normal);
                    else Barra(new Rect(r.x + 8, r.y + 86, 172, 9), s.FraccionRestante, Color.Lerp(Color.red, Color.green, s.FraccionRestante));
                    x += 198;
                }
            }

            // ---- estado de la sala (arriba a la derecha) ----
            if (gp)
            {
                float rx = W - 340;
                Caja(new Rect(rx - 10, 14, 340, 236), Tema.Panel);
                int seg = Mathf.CeilToInt(gp.Restante);
                // último minuto: el reloj late en rojo
                var tintaReloj = titulo.normal.textColor;
                if (gp.Jugando && gp.Restante < 60f) titulo.normal.textColor = Color.Lerp(Tema.Peligro, tintaReloj, Mathf.PingPong(Time.unscaledTime * 2f, 1f) * 0.6f);
                Etiq(new Rect(rx, 20, 320, 36), $"Turno  {seg / 60}:{seg % 60:00}", titulo);
                titulo.normal.textColor = tintaReloj;
                Etiq(new Rect(rx, 56, 320, 36), $"Puntos  {gp.Puntos}", titulo);
                if (gp.Racha > 1) Etiq(new Rect(rx + 210, 60, 110, 30), $"racha x{gp.Racha}", oroNormal);
                Etiq(new Rect(rx, 98, 320, 26), $"Uptime  {gp.Uptime:0}%", normal);
                Barra(new Rect(rx, 126, 300, 14), gp.Uptime / 100f, Color.Lerp(Tema.Peligro, Tema.Ok, gp.Uptime / 100f));
                if (ga)
                {
                    float t = ga.Temperatura;
                    Etiq(new Rect(rx, 148, 320, 26), $"Temperatura  {t:0} °C" + (ga.ClimatizacionRota > 0 ? "  ¡clima averiado!" : ""), normal);
                    Barra(new Rect(rx, 176, 300, 10), Mathf.InverseLerp(18f, 45f, t), Color.Lerp(Tema.Info, Tema.Peligro, Mathf.InverseLerp(21f, 40f, t)));
                }

                // ---- lo que falta para la siguiente estrella ----
                if (gp.NivelActual)
                {
                    var nv = gp.NivelActual;
                    int llevas = gp.Puntos >= nv.estrella3 ? 3 : gp.Puntos >= nv.estrella2 ? 2 : gp.Puntos >= nv.estrella1 ? 1 : 0;
                    int desde = llevas == 0 ? 0 : llevas == 1 ? nv.estrella1 : nv.estrella2, meta = llevas == 0 ? nv.estrella1 : llevas == 1 ? nv.estrella2 : nv.estrella3;
                    Estrellas(new Rect(rx - 6, 194, 78, 26), llevas, normal, 26);
                    Etiq(new Rect(rx + 90, 196, 230, 24), llevas == 3 ? "¡Tres estrellas!" : $"Faltan {meta - gp.Puntos} puntos", pequeno);
                    Barra(new Rect(rx, 226, 300, 8), llevas == 3 ? 1f : Mathf.InverseLerp(desde, meta, gp.Puntos), Oro);
                }

                // ---- misiones (si el turno usa la pizarra, solo se ven cerca de ella) ----
                var gpz = GestorPizarra.Instancia;
                bool verTareas = !gpz || gpz.PuedeVerTareas;
                if (gm && gm.activas.Count > 0 && !verTareas)
                {
                    Caja(new Rect(rx - 10, 260, 340, 64), Tema.Panel);
                    Etiq(new Rect(rx, 264, 320, 28), gpz.Colgada ? "PIZARRA SIN CONEXIÓN" : $"TAREAS: {gm.activas.Count}", normal);
                    Etiq(new Rect(rx, 292, 320, 28), gpz.Colgada ? "Busca el pendrive en la caja de material" : "Ve a la pizarra del aula para leerlas", pequeno);
                }
                if (gm && gm.activas.Count > 0 && verTareas)
                {
                    float y = 260;
                    Etiq(new Rect(rx, y, 320, 28), "MISIONES", normal);
                    y += 30;
                    foreach (var m in gm.activas)
                    {
                        Caja(new Rect(rx - 10, y, 340, 92), Tema.Panel);
                        Etiq(new Rect(rx, y + 4, 240, 26), m.def.titulo, normal);
                        Etiq(new Rect(rx + 240, y + 4, 80, 26), m.Texto, normal);
                        Etiq(new Rect(rx, y + 30, 320, 40), m.def.descripcion, pequeno);
                        Barra(new Rect(rx, y + 74, 300, 8), m.Fraccion, Color.Lerp(Tema.Peligro, Tema.Info, m.Fraccion));
                        y += 100;
                    }
                }

                if (gp.TiempoAviso > 0 && !string.IsNullOrEmpty(gp.MensajeAviso))
                {
                    Caja(new Rect(W / 2 - 330, 140, 660, 44), Tema.Panel);
                    Etiq(new Rect(0, 142, W, 40), gp.MensajeAviso, centrado);
                }

                if (gp.Jugando) Sucesos(gp, W);

                if (gp.Fase == GestorPartida.Estado.CuentaAtras)
                    Etiq(new Rect(0, 0, W, H), Mathf.CeilToInt(gp.CuentaAtrasRestante).ToString(), grande);
                else if (gp.Fase == GestorPartida.Estado.Fin)
                {
                    Caja(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, gp.SalaCaida ? 0.75f : 0.5f));   // más claro para ver al personaje celebrarlo
                    Etiq(new Rect(0, H / 2 - 140, W, 80), gp.SalaCaida ? "¡La sala se ha caído!" : "¡Fin del turno!", grande);
                    int rep = ga ? ga.Reparados : 0, mis = gm ? gm.Completadas : 0;
                    Etiq(new Rect(0, H / 2 - 20, W, 50), $"{gp.Puntos} puntos", centrado);
                    // qué ha faltado para la siguiente estrella
                    if (gp.NivelActual)
                    {
                        var nf = gp.NivelActual; int est = gp.EstrellasFinales;
                        int metaF = est == 0 ? nf.estrella1 : est == 1 ? nf.estrella2 : nf.estrella3, faltan = metaF - gp.Puntos;
                        string pista = est >= 3 ? "¡Turno perfecto!" : gp.SalaCaida ? "La sala llegó a 0 % de uptime: apaga antes los fuegos y los equipos caídos"
                            : est == 0 ? $"Te faltaron {faltan} puntos para la primera estrella" : est == 1 ? $"Te faltaron {faltan} puntos para la segunda estrella" : $"Te faltaron {faltan} puntos para la tercera estrella";
                        Etiq(new Rect(0, H / 2 - 58, W, 36), pista, oroCentro);
                    }
                    Etiq(new Rect(0, H / 2 + 30, W, 50), $"{rep} averías reparadas  ·  {mis} misiones  ·  uptime {gp.Uptime:0}%", centrado);
                    Arreglado(ga, gp, W, H);
                    Resumen(W, H);
                    if (gp.NivelActual)
                    {
                        Estrellas(new Rect(0, H / 2 - 230, W, 90), gp.EstrellasFinales, grande, 90);
                        Etiq(new Rect(0, H / 2 + 80, W, 40), (gp.EsRecord ? "¡NUEVO RÉCORD!  " : $"Récord: {Progreso.Record(gp.NivelActual.nombre)}  ") + $"· Dinero para la tienda: {Progreso.Dinero}", centrado);
                    }
                    EstilosMenu();
                    if (Red.EsCliente)
                        Etiq(new Rect(0, H / 2 + 150, W, 40), "Esperando a que el anfitrión elija qué hacer...", centrado);
                    else
                    {
                        if (Boton(new Rect(W / 2 - 330, H / 2 + 140, 300, 60), "Repetir turno (R)")) gp.Repetir();
                        if (Boton(new Rect(W / 2 + 30, H / 2 + 140, 300, 60), Red.Activa ? "Volver a la sala (M)" : "Menú principal (M)")) gp.Menu();
                    }
                }
            }

            // ---- punto de mira y lo que se puede hacer ----
            var j = Jugador.Local;
            if (j && !j.vistaCenital && j.primeraPersona && gp && gp.Jugando)
            {
                Caja(new Rect(W / 2 - 2, H / 2 - 12, 4, 24), new Color(1, 1, 1, 0.8f));
                Caja(new Rect(W / 2 - 12, H / 2 - 2, 24, 4), new Color(1, 1, 1, 0.8f));
            }
            if (j && gp && gp.Jugando)
            {
                var j2 = JugadoresLocales.Segundo;
                if (j2) { InfoJugador(j, 0, W / 2, H); InfoJugador(j2, W / 2, W / 2, H); }
                else InfoJugador(j, 0, W, H);
                var ge = GestorEnergia.Instancia;
                if (ge && ge.Apagon)
                {
                    Caja(new Rect(W / 2 - 220, 200, 440, 70), Tema.PeligroOscuro);
                    Etiq(new Rect(W / 2 - 210, 204, 420, 30), "APAGÓN: rearma el cuadro eléctrico", normal);
                    Etiq(new Rect(W / 2 - 210, 234, 200, 30), $"SAI {ge.CargaSAI:0}%", normal);
                    Barra(new Rect(W / 2 - 100, 242, 300, 14), ge.CargaSAI / 100f, Color.Lerp(Color.red, Color.yellow, ge.CargaSAI / 100f));
                }
            }

            // ---- flechas hacia las averías que no se ven ----
            if (gp && gp.Jugando && j && j.vistaCenital)
            {
                Flechas(j, W, H);
                if (JugadoresLocales.Segundo && !JugadoresLocales.Compartida) Flechas(JugadoresLocales.Segundo, W, H);
            }
            CamaraMuelle(H);
            if (gp && gp.Jugando) CartelesPower(W, H);
            if (gp && gp.Jugando)
            {
                DibujarMarcas(j, W, H);
                if (JugadoresLocales.Segundo && !JugadoresLocales.Compartida) DibujarMarcas(JugadoresLocales.Segundo, W, H);
            }
            // ---- minimapa (abajo a la derecha) ----
            var mm = Minimapa.Instancia;
            if (mm && gp && gp.Jugando && !mm.Grande) mm.Dibujar(new Rect(W - 400, H - 360, 375, 250));
            // ---- eventos del aula (examen, alarma) ----
            var gau = GestorAula.Instancia;
            if (gau && gp && gp.Jugando && gau.Banner != null)
            {
                Caja(new Rect(W / 2 - 420, 196, 840, 50), gau.HayAlarma && Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f ? Tema.PeligroOscuro : Tema.InfoOscuro);
                Etiq(new Rect(0, 200, W, 44), gau.Banner, centrado);
            }
            // ---- lo nuevo de este turno ----
            bool mostrarAyuda = (!j || !j.VistaDeCelebracion) && (!gau || gau.Banner == null);
            if (mostrarAyuda && (!Tutorial.Instancia || Tutorial.Instancia.Texto == null) && gp && gp.Jugando && gp.TiempoNovedades > 0 && gp.NivelActual && !string.IsNullOrEmpty(gp.NivelActual.novedades))
            {
                var rn = new Rect(W / 2 - 460, 196, 920, 150);
                Caja(rn, Tema.AcentoOscuro);
                Etiq(new Rect(rn.x + 20, rn.y + 10, 880, 34), $"NUEVO EN ESTE TURNO  ·  {gp.NivelActual.nombre}  ·  {Dificultad.Nombres[(int)gp.DificultadPartida]}", oroNormal);
                Etiq(new Rect(rn.x + 20, rn.y + 46, 880, 100), gp.NivelActual.novedades, normalAjustado);
            }
            // ---- tutorial ----
            var tut = Tutorial.Instancia;
            if (mostrarAyuda && tut && gp && gp.Jugando && tut.Texto != null)
            {
                Caja(new Rect(W / 2 - 460, 196, 920, 96), Tema.Panel);
                Etiq(new Rect(W / 2 - 440, 202, 880, 26), $"TUTORIAL  {tut.Paso + 1}/{tut.Pasos}   (T para saltarlo)", oroNormal);
                Etiq(new Rect(W / 2 - 440, 230, 880, 60), tut.Texto, normalAjustado);   // antes se cortaba por la derecha
            }
            // ---- póster ----
            if (!poster) poster = FindAnyObjectByType<Poster>();
            if (poster && gp && gp.Jugando && poster.Fraccion > 0.08f)
            {
                Etiq(new Rect(0, H / 2 - 120, W, 30), "Leyendo la letra pequeña del póster…", centroNormal);
                Barra(new Rect(W / 2 - 150, H / 2 - 86, 300, 10), poster.Fraccion, Tema.Acento);
            }
            // ---- logro conseguido ----
            if (Logros.TiempoUltimo > 0)
            {
                if (Event.current.type == EventType.Repaint) Logros.TiempoUltimo -= Time.unscaledDeltaTime;
                int li = (int)Logros.Ultimo;
                Caja(new Rect(W / 2 - 300, H - 300, 600, 84), Tema.AcentoOscuro);
                Etiq(new Rect(W / 2 - 290, H - 296, 580, 34), "¡LOGRO!  " + Logros.Nombres[li], oroCentro);
                Etiq(new Rect(W / 2 - 290, H - 260, 580, 34), Logros.Descripciones[li], pequenoCentro);
            }
            if (mm && gp && gp.Jugando && mm.Grande) mm.Dibujar(Rect.zero, W, H);   // mapa grande, encima de todo
            if (j && j.RuletaAbierta) Ruleta(j, W, H);
            if (Red.Activa)
                Etiq(new Rect(W - 420, H - 64, 400, 30), $"En red · {Jugador.Todos.Count} jugadores", derechaPeq);
        }

        /// <summary>Ayuda, lo que lleva y avisos de un jugador, en su parte de la pantalla (toda o media).</summary>
        void InfoJugador(Jugador j, float x0, float W, float H)
        {
                TeclasAhora(j, x0, W, H);
                if (j.ConCarrito)
                {
                    string c = "Carrito: ";
                    for (int i = 0; i < j.CapacidadCarrito; i++)
                        c += i < j.Carga.Count ? (i == j.Seleccion ? $"[{j.Carga[i].Def.nombre}] " : j.Carga[i].Def.nombre + " ") : "· ";
                    Ficha(x0 + W / 2, H - 118, c, Tema.Info);
                }
                else if (j.Lleva)
                {
                    string extra = j.Lleva.Usos >= 0 ? $"  (batería {j.Lleva.Usos})" : "";
                    Ficha(x0 + W / 2, H - 118, "Llevas: " + j.Lleva.Def.nombre + extra, j.Lleva.Def.color);
                }
                if (j.Resbalando) Etiq(new Rect(x0, H / 2 + 100, W, 30), "¡Resbala!", resbalaSt);
            if (j.ConImpulso && j.ImpulsoActual != Jugador.Impulso.Turbo)   // el turbo ya sale con los power-ups
                Etiq(new Rect(x0, H - 226, W, 30), j.ImpulsoActual == Jugador.Impulso.Bebida ? "Bebida energética: corres mucho más" :
                    j.ImpulsoActual == Jugador.Impulso.Subidon ? "Subidón: vas más rápido" : "Café: vas más rápido", centroNormal);
        }

        /// <summary>Suceso en marcha (hora punta, cliente VIP...) y, debajo, los últimos avisos. A la izquierda, bajo las averías.</summary>
        void Sucesos(GestorPartida gp, float W)
        {
            var gs = GestorSucesos.Instancia;
            if (gs && gs.Titulo != null)
            {
                var r = new Rect(20, 134, 440, 58);
                Caja(r, gs.Actual == GestorSucesos.Tipo.Ciberataque ? Tema.PeligroOscuro : Tema.AcentoOscuro);
                Tema.Caja(new Rect(r.x, r.y + 8, 4, r.height - 16), gs.Actual == GestorSucesos.Tipo.Ciberataque ? Tema.Peligro : Oro, 2);
                Etiq(new Rect(r.x + 14, r.y + 5, 420, 26), gs.Titulo, oroNormal);
                Etiq(new Rect(r.x + 14, r.y + 31, 420, 24), gs.Detalle, pequeno);
            }
            float ancho = Mathf.Min(440, W / 2 - 480), y = 200;
            var antes = GUI.color;
            foreach (var (texto, queda) in gp.Avisos)
            {
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(queda));
                Caja(new Rect(20, y, ancho, 40), Tema.ConAlfa(Tema.Panel, 0.6f * Mathf.Clamp01(queda)));
                Etiq(new Rect(30, y, ancho - 16, 40), texto, avisoSt);
                y += 44;
            }
            GUI.color = antes;
        }

        // ------------------------------------------------------------------ teclas grandes: solo lo que se puede hacer ahora
        struct TeclaAyuda { public string tecla, texto; public bool apagada; }
        readonly System.Collections.Generic.List<TeclaAyuda> teclasAhora = new System.Collections.Generic.List<TeclaAyuda>(6);
        GUIStyle teclaSt, teclaTextoSt, fichaSt;

        void EstilosTeclas()
        {
            if (teclaSt != null) return;
            teclaSt = Tema.Texto(22, Tema.Hex(0x14110A), true, TextAnchor.MiddleCenter);
            teclaTextoSt = Tema.Texto(20, Tema.Tinta, true, TextAnchor.MiddleLeft);
            fichaSt = Tema.Texto(20, Tema.Tinta, true, TextAnchor.MiddleLeft);
        }

        /// <summary>Renglón centrado con un cuadrito de color delante (lo que llevas, el equipo que miras).</summary>
        void Ficha(float cx, float y, string texto, Color c)
        {
            EstilosTeclas();
            float an = fichaSt.CalcSize(new GUIContent(Idioma.T(texto))).x;
            var r = new Rect(cx - (an + 54) / 2, y, an + 54, 36);
            Tema.Caja(r, Tema.Panel);
            Tema.Caja(new Rect(r.x + 12, r.y + 9, 18, 18), c, 4);
            GUI.Label(new Rect(r.x + 40, r.y, an + 8, r.height), Idioma.T(texto), fichaSt);
        }

        /// <summary>
        /// Lo que se puede hacer en este momento. Las ayudas se escriben "[E] coger RAM · [Clic] trabajar": lo que va
        /// entre corchetes sale como una tecla grande (la que el jugador tenga elegida) y lo demás, como título.
        /// </summary>
        void TeclasAhora(Jugador j, float x0, float W, float H)
        {
            EstilosTeclas();
            teclasAhora.Clear();
            string T(Teclas.Accion a) => Teclas.Nombre(Teclas.Tecla(j.numeroLocal, a));
            string titulo = null;
            var ayuda = Ayuda(j);
            if (!string.IsNullOrEmpty(ayuda))
                foreach (var linea in ayuda.Split('\n'))
                    foreach (var trozo in Idioma.T(linea).Split(new[] { " · " }, System.StringSplitOptions.None))
                    {
                        int a = trozo.IndexOf('['), b = a >= 0 ? trozo.IndexOf(']', a) : -1;
                        string antes = b > a ? trozo.Substring(0, a) : trozo;
                        antes = antes.Trim().TrimEnd(':');
                        if (antes.Length > 0) titulo = titulo == null ? antes : titulo + " · " + antes;
                        if (b <= a) continue;
                        bool coger = trozo.Substring(a + 1, b - a - 1).Trim() == "E";
                        teclasAhora.Add(new TeclaAyuda { tecla = T(coger ? Teclas.Accion.Coger : Teclas.Accion.Reparar), texto = trozo.Substring(b + 1).Trim() });
                    }
            void Mas(Teclas.Accion a, string texto, bool apagada = false) { if (teclasAhora.Count < 4) teclasAhora.Add(new TeclaAyuda { tecla = T(a), texto = Idioma.T(texto), apagada = apagada }); }

            if (j.ConCarrito)
            {
                if (j.Carga.Count > 1) Mas(Teclas.Accion.Pieza, "otra pieza");
                Mas(Teclas.Accion.Carrito, "aparcar");
            }
            else if (j.Lleva)
            {
                if (j.Lleva.Def.segundosBebida > 0) Mas(Teclas.Accion.Reparar, "beber");
                Mas(Teclas.Accion.Soltar, "soltar");
            }
            if (j.PuedeHackear)
            {
                bool listo = j.HackeoRestante <= 0;
                if (!listo) Mas(Teclas.Accion.Habilidad, $"{Mathf.CeilToInt(j.HackeoRestante)} s", true);
                else if (GestorAverias.Instancia && rotosCache.Count > 0) Mas(Teclas.Accion.Habilidad, "hackear a distancia");
            }
            if (Jugador.Todos.Count > 1 && teclasAhora.Count < 3) Mas(Teclas.Accion.Marcar, "señalar");
            if (teclasAhora.Count == 0)
            {
                // con las manos vacías y nada delante: lo básico
                teclasAhora.Add(new TeclaAyuda { tecla = $"{T(Teclas.Accion.Arriba)} {T(Teclas.Accion.Izquierda)} {T(Teclas.Accion.Abajo)} {T(Teclas.Accion.Derecha)}", texto = Idioma.T("andar") });
                Mas(Teclas.Accion.Correr, "correr");
                if (j.numeroLocal == 0) Mas(Teclas.Accion.Mapa, "mapa");
            }

            bool lleva = j.ConCarrito || j.Lleva;
            if (titulo != null)
            {
                var s = j.Mirando as Servidor;
                Color c = s && s.Roto ? (s.Averia.pieza ? s.Averia.pieza.color : Tema.Acento) : j.Mirando is Dispensador d && d.objeto ? d.objeto.color : Tema.Apagado;
                Ficha(x0 + W / 2, H - (lleva ? 160 : 118), titulo, c);
            }

            // fila de teclas, centrada; si no cabe, se encoge el hueco entre ellas
            const float alto = 44, hueco = 26;
            float total = -hueco;
            foreach (var t in teclasAhora) total += AnchoTecla(t.tecla) + 10 + teclaTextoSt.CalcSize(new GUIContent(t.texto)).x + hueco;
            float x = x0 + (W - total) / 2, y = H - 66;
            Tema.Caja(new Rect(x - 16, y - 8, total + 32, alto + 16), Tema.ConAlfa(Tema.Fondo, 0.72f));
            foreach (var t in teclasAhora)
            {
                float at = AnchoTecla(t.tecla), ax = teclaTextoSt.CalcSize(new GUIContent(t.texto)).x;
                var r = new Rect(x, y, at, alto);
                Tema.Caja(new Rect(r.x, r.y + 3, r.width, r.height), t.apagada ? Tema.Linea : Tema.Hex(0x8A6312));   // canto de la tecla
                Tema.Caja(new Rect(r.x, r.y, r.width, r.height - 2), t.apagada ? Tema.Apagado : Tema.Acento);
                GUI.Label(new Rect(r.x, r.y - 1, r.width, r.height - 2), t.tecla, teclaSt);
                GUI.Label(new Rect(x + at + 10, y, ax + 4, alto), t.texto, teclaTextoSt);
                x += at + 10 + ax + hueco;
            }
        }
        float AnchoTecla(string t) => Mathf.Max(44, teclaSt.CalcSize(new GUIContent(t)).x + 22);

        GUIStyle[] powerSt;
        /// <summary>Power-ups: cartel grande al activar uno y, abajo, los que están activos con lo que les queda.</summary>
        void CartelesPower(float W, float H)
        {
            var pu = PowerUps.Instancia;
            if (!pu) return;
            if (powerSt == null)
            {
                powerSt = new GUIStyle[PowerUps.Cantidad];
                for (int i = 0; i < powerSt.Length; i++) powerSt[i] = Tema.Texto(60, PowerUps.Colores[i], true, TextAnchor.MiddleCenter);
            }
            var antesM = GUI.matrix; var antesC = GUI.color;
            if (PowerUps.Congelado) Tema.Caja(new Rect(-10, -10, W + 20, H + 20), new Color(0.45f, 0.8f, 1f, 0.07f), 0);

            float t = Time.unscaledTime - pu.UltimoCuando;
            if (t < 3.2f)
            {
                int k = (int)pu.UltimoTipo;
                if (pu.UltimoTipo == PowerUps.Tipo.Reinicio && t < 0.7f) Tema.Caja(new Rect(-10, -10, W + 20, H + 20), new Color(1f, 0.75f, 0.3f, 0.32f * (1f - t / 0.7f)), 0);
                float cy = H * 0.36f, alfa = Mathf.Clamp01((3.2f - t) * 2.5f);
                float esc = t < 0.12f ? Mathf.Lerp(0.3f, 1.2f, t / 0.12f) : Mathf.Lerp(1.2f, 1f, Mathf.Clamp01((t - 0.12f) / 0.15f));
                string nombre = Idioma.T(PowerUps.Nombres[k]);
                float an = Mathf.Max(560, Mathf.Max(powerSt[k].CalcSize(new GUIContent(nombre)).x, centroNormal.CalcSize(new GUIContent(Idioma.T(PowerUps.Detalles[k]))).x) + 200);
                GUIUtility.ScaleAroundPivot(new Vector2(esc, esc), GUIUtility.GUIToScreenPoint(new Vector2(W / 2, cy)));
                GUI.color = new Color(1, 1, 1, alfa);
                Tema.Caja(new Rect(W / 2 - an / 2, cy - 62, an, 124), Tema.ConAlfa(Tema.Panel, 0.86f * alfa), 16);
                GUI.DrawTexture(new Rect(W / 2 - an / 2 + 14, cy - 56, 112, 112), PowerUps.Icono(pu.UltimoTipo));
                var zona = new Rect(W / 2 - an / 2 + 126, cy - 60, an - 146, 70);
                GUI.Label(zona, nombre, powerSt[k]);
                Etiq(new Rect(zona.x, cy + 6, zona.width, 28), PowerUps.Detalles[k], centroNormal);
                Etiq(new Rect(zona.x, cy + 32, zona.width, 24), $"Lo ha activado {pu.UltimoQuien}", pequenoCentro);
                GUI.matrix = antesM; GUI.color = antesC;
            }

            int n = 0;
            for (int i = 0; i < PowerUps.Cantidad; i++) if (pu.Restante((PowerUps.Tipo)i) > 0) n++;
            if (n == 0) return;
            const float lado = 86, hueco = 14;
            float x = W / 2 - (n * (lado + hueco) - hueco) / 2, y = H - (Logros.TiempoUltimo > 0 ? 412 : 322);
            for (int i = 0; i < PowerUps.Cantidad; i++)
            {
                float queda = pu.Restante((PowerUps.Tipo)i);
                if (queda <= 0) continue;
                bool apagado = queda < 5f && Mathf.Repeat(queda * 2f, 1f) < 0.4f;   // se está acabando
                GUI.color = new Color(1, 1, 1, apagado ? 0.35f : 1f);
                var r = new Rect(x, y, lado, lado);
                Tema.Marco(r, Tema.Panel, PowerUps.Colores[i], 14);
                GUI.DrawTexture(new Rect(r.x + 9, r.y + 3, lado - 18, lado - 18), PowerUps.Icono((PowerUps.Tipo)i));
                Tema.Barra(new Rect(r.x + 10, r.yMax - 14, lado - 20, 6), queda / PowerUps.Duracion[i], PowerUps.Colores[i]);
                x += lado + hueco;
            }
            GUI.color = antesC;
        }

        float asoma;
        /// <summary>Ventanita con la cámara de seguridad del muelle mientras llega la furgoneta (entra y sale por la izquierda).</summary>
        void CamaraMuelle(float H)
        {
            var f = Furgoneta.Instancia;
            var img = f ? f.Imagen : null;
            if (Event.current.type == EventType.Repaint) asoma = img ? Mathf.MoveTowards(asoma, 1f, Time.unscaledDeltaTime * 3.5f) : 0f;
            if (!img) return;
            float k = asoma * asoma * (3f - 2f * asoma);
            const float an = 448, al = 252;
            var r = new Rect(Mathf.Lerp(-an - 40, 24, k), H - al - 72, an, al);
            Tema.Caja(new Rect(r.x - 6, r.y - 38, r.width + 12, r.height + 44), Tema.Panel);
            GUI.DrawTexture(r, img, ScaleMode.ScaleAndCrop, false);
            if (Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f) Tema.Caja(new Rect(r.x + 6, r.y - 25, 12, 12), Tema.Peligro, 6);
            Etiq(new Rect(r.x + 28, r.y - 33, an - 36, 28), f.Estado == Furgoneta.Fase.Aparcada ? $"Cajas por descargar: {f.Cajas}" : "CÁMARA DEL MUELLE", pequeno);
        }

        /// <summary>Marcas de los compañeros: aro del color de quien la pone sobre el sitio (o en el borde, si no se ve).</summary>
        void DibujarMarcas(Jugador j, float W, float H)
        {
            if (!j || !j.camara) return;
            Flecha();
            var cr = j.camara.rect;
            foreach (var m in Marcas.Activas)
            {
                var vp = j.camara.WorldToViewportPoint(m.pos + Vector3.up * 1.2f);
                bool dentro = vp.z > 0 && vp.x > 0.04f && vp.x < 0.96f && vp.y > 0.12f && vp.y < 0.92f;
                var d = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
                if (vp.z < 0) d = -d;
                if (!dentro)
                {
                    if (d.sqrMagnitude < 0.0001f) d = Vector2.down;
                    d *= 0.38f / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y));
                }
                float px = (cr.x + (0.5f + d.x) * cr.width) * W, py = (1 - (cr.y + (0.5f + d.y) * cr.height)) * H;
                if (!dentro) { var fuera = FueraDePaneles(px, py, W, H, cr); px = fuera.x; py = fuera.y + (fuera.y < H / 2 ? 90 : -90); }   // sin pisar las flechas de averías
                float salto = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 10f, alfa = Mathf.Clamp01(m.hasta - Time.time);
                var antes = GUI.matrix; var antesC = GUI.color;
                float ang = dentro ? 90f : Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;   // dentro, la flecha apunta hacia abajo, al sitio
                var c = new Vector2(px, py - (dentro ? 26 + salto : 0));
                Tema.Girar(ang, c);
                GUI.color = new Color(0, 0, 0, 0.6f * alfa); GUI.DrawTexture(new Rect(c.x - 26, c.y - 26, 52, 52), flecha);
                GUI.color = Tema.ConAlfa(m.color, alfa); GUI.DrawTexture(new Rect(c.x - 21, c.y - 21, 42, 42), flecha);
                GUI.matrix = antes;
                GUI.color = new Color(1, 1, 1, alfa);
                string texto = Idioma.T(m.texto);
                float an = Mathf.Max(avisoSt.CalcSize(new GUIContent(texto)).x, avisoSt.CalcSize(new GUIContent(m.quien)).x) + 28;
                var r = new Rect(Mathf.Clamp(px - an / 2, 10, W - an - 10), c.y - 74, an, 44);
                Tema.Caja(r, Tema.ConAlfa(Tema.Fondo, 0.85f * alfa));
                Tema.Caja(new Rect(r.x, r.y + 6, 4, r.height - 12), Tema.ConAlfa(m.color, alfa), 2);
                GUI.Label(new Rect(r.x + 14, r.y + 2, an, 20), m.quien, avisoSt);
                GUI.Label(new Rect(r.x + 14, r.y + 21, an, 20), texto, avisoSt);
                GUI.color = antesC;
            }
        }


        readonly System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AveriaDef, int>> arreglado = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AveriaDef, int>>();
        /// <summary>Al acabar: qué se ha arreglado (por tipo, de más a menos) y la mejor racha.</summary>
        void Arreglado(GestorAverias ga, GestorPartida gp, float W, float H)
        {
            if (!ga) return;
            arreglado.Clear(); arreglado.AddRange(ga.PorTipo);
            arreglado.Sort((a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key.nombre, b.Key.nombre));
            int n = Mathf.Min(arreglado.Count, 7);
            const float an = 262, al = 40;
            int n1 = gp.MejorSeguidas > 1 ? 1 : 0, fichas = Mathf.Min(n + n1, 7);
            n = fichas - n1;
            if (fichas == 0) return;
            EstilosTeclas();
            float x = W / 2 - (fichas * an - 8) / 2, y = H / 2 + 396;
            if (gp.MejorSeguidas > 1)
            {
                Caja(new Rect(x, y, an - 8, al), Tema.AcentoOscuro);
                Etiq(new Rect(x + 12, y + 9, an - 20, 24), $"Mejor racha: {gp.MejorSeguidas}", oroNormal);
                x += an;
            }
            for (int i = 0; i < n; i++)
            {
                var a = arreglado[i];
                Caja(new Rect(x, y, an - 8, al), Tema.Panel);
                Tema.Caja(new Rect(x + 10, y + 12, 16, 16), a.Key.pieza ? a.Key.pieza.color : Tema.Acento, 4);
                GUI.Label(new Rect(x + 34, y + 9, an - 76, 24), Idioma.T(a.Key.nombre), pequeno);
                Etiq(new Rect(x + an - 50, y + 8, 36, 24), a.Value.ToString(), normal);
                x += an;
            }
        }

        /// <summary>Resumen por jugador al acabar: quién arregló más, quién tropezó más...</summary>
        void Resumen(float W, float H)
        {
            var lista = new System.Collections.Generic.List<Jugador>();
            foreach (var x in Jugador.Todos) if (x) lista.Add(x);
            if (lista.Count == 0) return;
            float ancho = Mathf.Min(300, (W - 100) / lista.Count), x0 = W / 2 - ancho * lista.Count / 2, y = H / 2 + 230;
            Jugador masRep = null, masTrop = null, masPasos = null;
            foreach (var x in lista)
            {
                if (!masRep || x.ReparacionesTotal > masRep.ReparacionesTotal) masRep = x;
                if (!masTrop || x.TropiezosTotal > masTrop.TropiezosTotal) masTrop = x;
                if (!masPasos || x.MetrosTotal > masPasos.MetrosTotal) masPasos = x;
            }
            for (int i = 0; i < lista.Count; i++)
            {
                var x = lista[i];
                var r = new Rect(x0 + i * ancho + 6, y, ancho - 12, 150);
                Caja(r, Tema.Panel);
                string nombre = x.red ? x.red.NombreMostrado : x.numeroLocal == 1 ? "Jugador 2" : lista.Count > 1 ? "Jugador 1" : "Tú";
                Etiq(new Rect(r.x + 10, r.y + 6, r.width - 20, 28), nombre, oroNormal);
                Etiq(new Rect(r.x + 10, r.y + 36, r.width - 20, 24), $"Reparaciones: {x.ReparacionesTotal}", pequeno);
                Etiq(new Rect(r.x + 10, r.y + 60, r.width - 20, 24), $"Piezas cogidas: {x.PiezasTotal}", pequeno);
                Etiq(new Rect(r.x + 10, r.y + 84, r.width - 20, 24), $"Tropiezos: {x.TropiezosTotal}   ·   {x.MetrosTotal:0} m", pequeno);
                string titulo = lista.Count < 2 ? "" : x == masRep && x.ReparacionesTotal > 0 ? "Manitas del turno" : x == masTrop && x.TropiezosTotal > 0 ? "Rey del tropiezo" : x == masPasos ? "Maratoniano" : "";
                if (titulo != "") Etiq(new Rect(r.x + 10, r.y + 114, r.width - 20, 26), titulo, oroNormal);
            }
        }

        Texture2D flecha;
        /// <summary>Flechas en el borde de la pantalla hacia las averías que no se ven.</summary>
        void Flecha()
        {
            if (flecha) return;
            flecha = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float dy = Mathf.Abs(y - 15.5f);
                    flecha.SetPixel(x, y, x >= 4 && dy <= (28 - x) * 0.6f ? Color.white : Color.clear);
                }
            flecha.Apply();
        }

        /// <summary>Aparta un aviso del borde de los paneles de arriba (averías, turno) y del minimapa, para que no se tapen.</summary>
        static Vector2 FueraDePaneles(float px, float py, float W, float H, Rect cr)
        {
            if (cr.width < 0.99f) return new Vector2(px, py);   // pantalla partida: cada mitad es estrecha
            if (px > W - 440 && (py < 350 || py > H - 400)) px = W - 440;
            if (px < 520 && py < 400) px = 520;
            return new Vector2(px, Mathf.Clamp(py, 250, H - 250));
        }

        readonly System.Collections.Generic.List<Vector2> puestas = new System.Collections.Generic.List<Vector2>();

        void Flechas(Jugador j, float W, float H)
        {
            var ga = GestorAverias.Instancia;
            if (!ga || !j || !j.camara) return;
            Flecha();
            puestas.Clear();
            var cr = j.camara.rect;
            foreach (var s in ga.Rotos)
            {
                if (!s || s.discreto) continue;
                var vp = j.camara.WorldToViewportPoint(s.transform.position + Vector3.up);
                if (vp.z > 0 && vp.x > 0.02f && vp.x < 0.98f && vp.y > 0.02f && vp.y < 0.98f) continue;   // se ve
                var d = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
                if (vp.z < 0) d = -d;
                if (d.sqrMagnitude < 0.0001f) d = Vector2.down;
                float k = 0.45f / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y));
                var borde = new Vector2(0.5f, 0.5f) + d * k;
                float px = (cr.x + borde.x * cr.width) * W, py = (1 - (cr.y + borde.y * cr.height)) * H;
                var fuera = FueraDePaneles(px, py, W, H, cr); px = fuera.x; py = fuera.y;
                // varios equipos de la misma fila caen en el mismo sitio: con una flecha basta (los detalles, en las tarjetas)
                bool repetida = false;
                foreach (var q in puestas) if ((q - fuera).sqrMagnitude < 90 * 90) { repetida = true; break; }
                if (repetida) continue;
                puestas.Add(fuera);
                float ang = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
                var col = s.EnLlamas ? Tema.Hex(0xFF8A2A) : s.Estado == Servidor.EstadoServidor.Caido ? Tema.Peligro : Tema.Acento;
                if (!s.EnLlamas && s.Estado != Servidor.EstadoServidor.Caido && Mathf.Repeat(Time.unscaledTime, 0.8f) > 0.55f) col.a = 0.5f;
                var antes = GUI.matrix; var antesC = GUI.color;
                Tema.Girar(ang, new Vector2(px, py));
                GUI.color = col;
                GUI.DrawTexture(new Rect(px - 22, py - 22, 44, 44), flecha);
                GUI.matrix = antes; GUI.color = antesC;
                Etiq(new Rect(px - 80, py + (d.y > 0 ? 22 : -48), 160, 26), s.nombreServidor, pequenoCentro);
            }
        }

        enum Pagina { Inicio, Turnos, Tienda, Opciones, Controles, Multijugador, Personaje, Logros, Guia }
        Pagina pagina = Pagina.Inicio;
        bool opcionesEnPausa;
        GUIStyle boton, botonGrande, deslizTexto, botonPeq, botonPeqSel, casilla;

        void EstilosMenu()
        {
            if (boton != null) return;
            boton = Tema.Boton(22);
            botonGrande = Tema.Boton(30, true);
            deslizTexto = Tema.Texto(Tema.TNormal, Tema.Tinta, true, TextAnchor.MiddleLeft);
            botonPeq = Tema.Boton(16);
            botonPeqSel = Tema.Boton(16, true);
            // botones pequeños: sin saltos de línea y con poco margen (si no, "Very Low" salía como "y")
            foreach (var b in new[] { botonPeq, botonPeqSel }) { b.wordWrap = false; b.clipping = TextClipping.Clip; b.padding = new RectOffset(6, 6, 4, 4); }
            casilla = Tema.Boton(20); casilla.alignment = TextAnchor.MiddleLeft; casilla.padding = new RectOffset(18, 12, 4, 4);
        }

        /// <summary>Casilla de opciones que se ve marcada o no (con el estilo de etiqueta no se veía).</summary>
        bool Casilla(Rect r, bool valor, string texto)
        {
            bool cambia = Boton(r, "        " + texto, casilla);
            // interruptor a la izquierda: ámbar encendido, gris apagado
            var sw = new Rect(r.x + 16, r.y + r.height / 2 - 11, 40, 22);
            Tema.Caja(sw, valor ? Tema.Acento : Tema.Linea, 11);
            Tema.Caja(new Rect(valor ? sw.xMax - 19 : sw.x + 3, sw.y + 3, 16, 16), valor ? Tema.Hex(0x14110A) : Tema.Apagado, 8);
            return cambia ? !valor : valor;
        }

        bool Boton(Rect r, string texto, GUIStyle s = null)
        {
            // micro-respuesta: sube 2 px al pasar por encima y se hunde al pulsar
            var e = Event.current;
            if (r.Contains(e.mousePosition)) r.y += Input.GetMouseButton(0) ? 1f : -2f;
            bool pulsado = GUI.Button(r, Idioma.T(texto), s ?? boton);
            if (pulsado) GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger);
            return pulsado;
        }

        void Menu(GestorPartida gp, float W, float H)
        {
            EstilosMenu();
            if (pagina == Pagina.Inicio)
            {
                // portada: la sala se ve a la derecha; el menú en una columna oscura a la izquierda
                Caja(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, 0.3f));
                Caja(new Rect(0, 0, 720, H), Tema.ConAlfa(Tema.Fondo, 0.9f));
                Caja(new Rect(720, 0, 2, H), Tema.ConAlfa(Tema.Acento, 0.6f));
            }
            else Caja(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, 0.9f));
            switch (pagina)
            {
                case Pagina.Inicio: PaginaInicio(gp, W, H); break;
                case Pagina.Turnos: PaginaTurnos(gp, W, H); break;
                case Pagina.Tienda: PaginaTienda(W, H); break;
                case Pagina.Opciones:
                    PaginaOpciones(W, H, () =>
                    {
                        pagina = Pagina.Inicio;
                        // el segundo jugador se monta al cargar la sala: si se ha cambiado, se carga otra vez
                        if (!Red.Activa && JugadoresLocales.ModoAplicado != Opciones.ModoLocal) gp.Menu();
                    });
                    break;
                case Pagina.Guia: PaginaGuia(W, H, () => pagina = Pagina.Inicio); break;
                case Pagina.Controles: PaginaControles(W, H, () => pagina = Pagina.Inicio); break;
                case Pagina.Multijugador: PaginaMultijugador(W, H); break;
                case Pagina.Personaje: PaginaPersonaje(W, H, () => pagina = volverDePersonaje); break;
                case Pagina.Logros: PaginaLogros(W, H); break;
            }
        }

        // ------------------------------------------------------------------ multijugador
        string campoNombre, campoIP, codigoEntrada = "";
        bool online = true;
        float copiadoHasta;

        void PaginaMultijugador(float W, float H)
        {
            campoNombre ??= Opciones.Nombre;
            campoIP ??= Opciones.UltimaIP;
            float x = W/2 - 300;
            Etiq(new Rect(0, 60, W, 80), "MULTIJUGADOR", grande);
            if (Red.EstadoRelay != null)
            {
                Etiq(new Rect(0, 340, W, 55), Red.EstadoRelay, centrado);
                if (Boton(new Rect(W/2-160,430,320,58),"Cancelar")) Red.CancelarRelay();
                return;
            }
            if (Boton(new Rect(x,155,292,52),"Online",online ? botonPeqSel : botonPeq))
            { online=true; Red.UltimoError=null; GUI.FocusControl(null); }
            if (Boton(new Rect(x+308,155,292,52),"Red local",online ? botonPeq : botonPeqSel))
            { online=false; Red.UltimoError=null; GUI.FocusControl(null); }
            Etiq(new Rect(0,216,W,38),online ? "Por internet · Hasta 6 jugadores · Unity Relay" :
                "Hasta 6 jugadores en la misma red wifi o por cable",subtituloPeq);
            Etiq(new Rect(x,265,185,44),"Tu nombre",deslizTexto);
            campoNombre=GUI.TextField(new Rect(x+190,265,410,44),campoNombre,24,campoSt);
            Caja(new Rect(x-20,336,640,145),Tema.Panel);
            Etiq(new Rect(x,345,600,34),online ? "Invita a tus amigos con un código" : "Comparte tu IP con los demás",titulo);
            if (Boton(new Rect(x,399,600,58),online ? "Crear sala online" : "Crear partida local"))
            {
                Opciones.Nombre=campoNombre; Opciones.Guardar();
                if (online) _ = Red.ConectarRelay(true); else Red.CrearPartida();
            }
            Caja(new Rect(x-20,501,640,189),Tema.Panel);
            Etiq(new Rect(x,510,600,34),"Unirse a una partida",titulo);
            Etiq(new Rect(x,551,195,40),online ? "Código de sala" : "IP del anfitrión",deslizTexto);
            if (online)
            {
                codigoEntrada=GUI.TextField(new Rect(x+200,551,250,42),codigoEntrada,12,campoSt).ToUpperInvariant();
                if (Boton(new Rect(x+462,551,138,42),"Pegar",botonPeq))
                {
                    string portapapeles=GUIUtility.systemCopyBuffer.Trim().ToUpperInvariant();
                    if (portapapeles.Length==6 && portapapeles.All(char.IsLetterOrDigit))
                    { codigoEntrada=portapapeles; Red.UltimoError=null; GUI.FocusControl(null); }
                    else Red.UltimoError="Copia primero un código de 6 caracteres.";
                }
            }
            else campoIP=GUI.TextField(new Rect(x+200,551,400,42),campoIP,15,campoSt);
            if (Boton(new Rect(x,610,600,56),"Unirse"))
            {
                Opciones.Nombre=campoNombre;
                if (!online) Opciones.UltimaIP=campoIP;
                Opciones.Guardar();
                if (online) _ = Red.ConectarRelay(false,codigoEntrada); else Red.Unirse(campoIP);
            }
            if (!string.IsNullOrEmpty(Red.UltimoError)) Etiq(new Rect(0,706,W,38),Red.UltimoError,errorSt);
            if (Boton(new Rect(W/2-160,760,320,60),"Volver")) { Red.UltimoError=null; pagina=Pagina.Inicio; }
        }

        /// <summary>Sala de espera de la partida en red: el anfitrión elige turno; los demás esperan.</summary>
        System.Collections.Generic.List<string> ips;
        float tIPs;

        void Sala(GestorPartida gp, float W, float H)
        {
            EstilosMenu();
            Caja(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, 0.9f));
            if (personajeEnSala) { PaginaPersonaje(W, H, () => personajeEnSala = false); return; }
            if (Red.EsCliente && !Red.Conectado)
            {
                Etiq(new Rect(0, 300, W, 80), "Conectando...", grande);
                Etiq(new Rect(0, 400, W, 40), Red.Online ? "Sala " + Red.CodigoSala : $"con {Opciones.UltimaIP}", centrado);
                if (Boton(new Rect(W / 2 - 160, 480, 320, 60), "Cancelar")) Red.Salir();
                return;
            }
            Etiq(new Rect(0, 70, W, 80), Red.EsServidor ? "TU PARTIDA" : "EN LA PARTIDA", grande);
            if (Red.Online)
            {
                Etiq(new Rect(W/2-360,155,460,55),"Código de sala   " + Red.CodigoSala,centrado);
                if (Boton(new Rect(W/2+110,155,230,50),Time.unscaledTime<copiadoHasta ? "Copiado" : "Copiar código",botonPeq))
                { GUIUtility.systemCopyBuffer=Red.CodigoSala; copiadoHasta=Time.unscaledTime+2; }
            }
            else            if (Red.EsServidor)
            {
                if (ips == null || Time.unscaledTime > tIPs) { ips = Red.MisIPs(); tIPs = Time.unscaledTime + 3f; }
                if (ips.Count == 0) Etiq(new Rect(0, 160, W, 40), "No encuentro tu IP: ¿estás conectado a una red?", centrado);
                else
                {
                    Etiq(new Rect(0, 150, W, 40), "Los demás se unen con esta IP:  " + ips[0], centrado);
                    if (ips.Count > 1) Etiq(new Rect(0, 190, W, 28), "si no funciona, prueba con:  " + string.Join("   ·   ", ips.Skip(1).Take(3)), subtituloPeq);
                }
            }
            // jugadores
            float x = W / 2 - 400, y = 230;
            Caja(new Rect(x, y, 800, 50 + 40 * Red.MaxJugadores), Tema.Panel);
            Etiq(new Rect(x + 20, y + 8, 760, 34), $"Jugadores ({Jugador.Todos.Count}/{Red.MaxJugadores})", titulo);
            float yy = y + 50;
            foreach (var jj in Jugador.Todos.Where(x2 => x2 && x2.red).OrderBy(x2 => x2.red.OwnerClientId))
            {
                string n = jj.red.NombreMostrado;
                if (jj.red.OwnerClientId == 0) n += "  (anfitrión)";
                if (jj == Jugador.Local) n += "  · tú";
                n += $"   ({Personajes.Nombres[Personajes.Valido(jj.red.personaje.Value)]})";
                Caja(new Rect(x + 12, yy + 7, 20, 20), ColorJugador.De(jj));   // su color
                Etiq(new Rect(x + 40, yy, 720, 34), n, normal);
                yy += 40;
            }
            y += 70 + 40 * Red.MaxJugadores;
            if (Red.EsServidor)
            {
                Etiq(new Rect(0, y, W, 34), "Elige el turno cuando estéis todos:", centrado);
                y += 46;
                float bx = W / 2 - (gp.niveles.Count * 270 - 10) / 2f;
                for (int i = 0; i < gp.niveles.Count; i++)
                    if (Boton(new Rect(bx + i * 270, y, 260, 64), gp.niveles[i].nombre)) gp.ElegirNivel(i);
                y += 76;
                // dificultad (la del anfitrión vale para todos)
                for (int d = 0; d < 3; d++)
                    if (Boton(new Rect(W / 2 - 310 + d * 210, y, 200, 46), "Dificultad: " + Dificultad.Nombres[d], (int)Dificultad.Elegida == d ? botonPeqSel : botonPeq))
                        { Dificultad.Elegida = (Dificultad.Nivel)d; Opciones.Guardar(); }
                y += 56;
                AjustesTurno(W / 2 - 400, y, 800);
                y += 56;
                if (Boton(new Rect(W / 2 - 330, y, 320, 60), "Cambiar personaje")) personajeEnSala = true;
                if (Boton(new Rect(W / 2 + 10, y, 320, 60), "Cerrar la partida")) Red.Salir();
            }
            else
            {
                Etiq(new Rect(0, y, W, 40), "Esperando a que el anfitrión elija el turno...", centrado);
                if (Boton(new Rect(W / 2 - 330, y + 60, 320, 60), "Cambiar personaje")) personajeEnSala = true;
                if (Boton(new Rect(W / 2 + 10, y + 60, 320, 60), "Salir de la partida")) Red.Salir();
            }
        }

        void PaginaInicio(GestorPartida gp, float W, float H)
        {
            const float x = 120;
            Etiq(new Rect(x - 4, 120, 900, 110), "TALLER", portadaSt);
            Etiq(new Rect(x - 4, 205, 900, 110), "INFORMÁTICO", portadaSt);
            Caja(new Rect(x, 318, 72, 5), Tema.Acento);
            Etiq(new Rect(x, 334, 560, 40), "Mantén viva la sala de servidores", subPortadaSt);
            Etiq(new Rect(x, 372, 560, 30), "Cooperativo · de 1 a 6 técnicos · turnos de 5 minutos", pequeno);
            float y = 430, ancho = 460;
            if (!string.IsNullOrEmpty(Red.UltimoError)) Etiq(new Rect(x, y - 30, ancho, 30), Red.UltimoError, errorSt);
            if (Boton(new Rect(x, y, ancho, 74), "Jugar", botonGrande)) pagina = Pagina.Turnos; y += 90;
            if (Boton(new Rect(x, y, ancho, 58), "Multijugador")) { Red.UltimoError = null; pagina = Pagina.Multijugador; } y += 68;
            if (Boton(new Rect(x, y, ancho, 58), $"Personaje: {Personajes.Nombres[Opciones.Personaje]}")) { volverDePersonaje = Pagina.Inicio; pagina = Pagina.Personaje; } y += 68;
            if (Boton(new Rect(x, y, ancho / 2 - 5, 58), $"Tienda · {Progreso.Dinero} €")) pagina = Pagina.Tienda;
            if (Boton(new Rect(x + ancho / 2 + 5, y, ancho / 2 - 5, 58), $"Logros {Logros.Conseguidos}/{Logros.Cantidad}")) pagina = Pagina.Logros; y += 68;
            if (Boton(new Rect(x, y, ancho / 2 - 5, 58), "Opciones")) pagina = Pagina.Opciones;
            if (Boton(new Rect(x + ancho / 2 + 5, y, ancho / 2 - 5, 58), "Controles")) pagina = Pagina.Controles; y += 68;
            if (Boton(new Rect(x, y, ancho, 58), "Guía de objetos")) pagina = Pagina.Guia; y += 68;
            if (Boton(new Rect(x, y, ancho, 58), "Salir")) gp.SalirDelJuego();
            int total = 0; foreach (var n in gp.niveles) total += Progreso.Estrellas(n.nombre);
            Etiq(new Rect(x, H - 90, ancho, 30), $"★ {total} / {gp.niveles.Count * 3} estrellas", oroNormal);
        }

        Pagina volverDePersonaje = Pagina.Inicio;
        bool personajeEnSala;
        Poster poster;
        string campoFps;

        /// <summary>Elegir personaje: una tarjeta con foto por cada uno; se pulsa la tarjeta entera.</summary>
        void PaginaPersonaje(float W, float H, System.Action volver)
        {
            EstilosMenu();
            Etiq(new Rect(0, 80, W, 80), "PERSONAJE", grande);
            int n = Personajes.Cantidad, elegido = Opciones.Personaje;
            float ancho = 380, sep = 40, x0 = W / 2 - (n * ancho + (n - 1) * sep) / 2, y = 190;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + i * (ancho + sep), y, ancho, 600);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger); Personajes.Elegir(i); }
                bool encima = r.Contains(Event.current.mousePosition), sel = i == elegido;
                if (sel) Caja(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Oro);
                Caja(r, encima ? Tema.PanelAlto : Tema.Panel); if (encima) Tema.Marco(r, Color.clear, Tema.Acento);
                // el personaje en 3D andando y girando (si no se puede, su foto)
                Texture foto = Escaparate.Vista(i);
                if (!foto) foto = Personajes.Retrato(i);
                if (foto) GUI.DrawTexture(new Rect(r.x + 20, r.y + 20, ancho - 40, ancho - 40), foto, ScaleMode.ScaleToFit);   // sin recortar
                Etiq(new Rect(r.x, r.y + ancho - 10, ancho, 44), Personajes.Nombres[i], sel ? oroCentroTitulo : centrado);
                Etiq(new Rect(r.x + 24, r.y + ancho + 40, ancho - 48, 80), Personajes.Descripciones[i], pequenoCentro);
                Etiq(new Rect(r.x + 24, r.y + ancho + 106, ancho - 48, 70), Personajes.Habilidades[i], oroCentroPeq);
                Etiq(new Rect(r.x, r.y + r.height - 44, ancho, 34), sel ? "ELEGIDO" : "Pulsa para elegir", sel ? oroCentro : pequenoCentro);
            }
            // color del jugador: cambia su ropa (shader), el aro del suelo, el nombre y el punto del minimapa
            int nc = ColorJugador.Colores.Length; float lado = 56, sepC = 14, cx = W / 2 - (nc * lado + (nc - 1) * sepC) / 2;
            Etiq(new Rect(0, y + 612, W, 30), $"Color: {ColorJugador.Nombres[Mathf.Clamp(Opciones.ColorJugador, 0, nc - 1)]}", centroNormal);
            for (int c = 0; c < nc; c++)
            {
                var rc = new Rect(cx + c * (lado + sepC), y + 646, lado, lado);
                if (c == Opciones.ColorJugador) Caja(new Rect(rc.x - 5, rc.y - 5, rc.width + 10, rc.height + 10), Oro);
                Caja(rc, ColorJugador.Colores[c]);
                if (GUI.Button(rc, GUIContent.none, GUIStyle.none))
                {
                    Opciones.ColorJugador = c; Opciones.Guardar();
                    var yo = Jugador.Local;
                    if (yo && yo.red && yo.red.IsSpawned) yo.red.CambiarColor(c);
                    else if (yo) yo.GetComponent<ColorJugador>()?.Poner(c);
                }
            }
            if (Boton(new Rect(W / 2 - 160, y + 718, 320, 60), "Volver")) volver();
        }

        void PaginaTurnos(GestorPartida gp, float W, float H)
        {
            Etiq(new Rect(0, 60, W, 80), "ELIGE TURNO", grande);
            // dificultad: cambia el ritmo de averías, el margen para arreglarlas y lo que aguanta la sala
            float dx = W / 2 - 400;
            Etiq(new Rect(dx, 150, 200, 44), "Dificultad", deslizTexto);
            for (int d = 0; d < 3; d++)
            {
                bool sel = (int)Dificultad.Elegida == d;
                if (Boton(new Rect(dx + 180 + d * 210, 146, 200, 50), Dificultad.Nombres[d], sel ? botonPeqSel : botonPeq))
                    { Dificultad.Elegida = (Dificultad.Nivel)d; Opciones.Guardar(); }
            }
            Etiq(new Rect(dx, 198, 800, 26), Dificultad.Descripciones[(int)Dificultad.Elegida] + "  ·  los puntos se ajustan a cuántos jugáis", pequeno);
            AjustesTurno(dx, 232, 800);
            float y = 290;
            for (int i = 0; i < gp.niveles.Count; i++)
            {
                var n = gp.niveles[i];
                var r = new Rect(W / 2 - 400, y, 800, 120);
                bool abierto = gp.Desbloqueado(i);
                // toda la tarjeta es un botón (con pantallas escaladas el ratón puede llegar algo desplazado)
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && abierto) { GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger); gp.ElegirNivel(i); }
                bool encima = abierto && r.Contains(Event.current.mousePosition);
                Caja(r, !abierto ? Tema.ConAlfa(Tema.Panel, 0.5f) : encima ? Tema.PanelAlto : Tema.Panel); if (encima) Tema.Marco(r, Color.clear, Tema.Acento);
                Etiq(new Rect(r.x + 20, r.y + 8, 400, 34), n.nombre, titulo);
                Etiq(new Rect(r.x + 20, r.y + 44, 400, 72), abierto ? n.descripcion : $"Consigue al menos 1 estrella en «{gp.niveles[i - 1].nombre}» para desbloquearlo", pequeno);
                Estrellas(new Rect(r.x + 430, r.y + 4, 150, 40), Progreso.Estrellas(n.nombre), titulo, 40);
                Etiq(new Rect(r.x + 440, r.y + 48, 150, 30), $"Récord {Progreso.Record(n.nombre)}", pequeno);
                Etiq(new Rect(r.x + 440, r.y + 78, 150, 30), $"{n.duracion / 60:0} min", pequeno);
                GUI.Box(new Rect(r.x + 600, r.y + 18, 180, 84), Idioma.T(abierto ? "Jugar" : "Bloqueado"), encima ? botonGrande : boton);
                y += 132;
            }
            if (Boton(new Rect(W / 2 - 160, y + 6, 320, 60), "Volver")) pagina = Pagina.Inicio;
        }

        /// <summary>Ajustes sueltos del turno: lo que cuesta reparar y cuántos errores salen (en red, los del anfitrión).</summary>
        void AjustesTurno(float x, float y, float ancho)
        {
            float mitad = ancho / 2, bw = 82;
            Etiq(new Rect(x, y, 140, 40), "Reparar", pequeno);
            Etiq(new Rect(x + mitad + 10, y, 140, 40), "Errores", pequeno);
            for (int i = 0; i < 3; i++)
            {
                if (Boton(new Rect(x + 130 + i * (bw + 4), y, bw, 40), Dificultad.NombresReparar[i], Dificultad.Reparar == i ? botonPeqSel : botonPeq)) { Dificultad.Reparar = i; Opciones.Guardar(); }
                if (Boton(new Rect(x + mitad + 140 + i * (bw + 4), y, bw, 40), Dificultad.NombresErrores[i], Dificultad.Errores == i ? botonPeqSel : botonPeq)) { Dificultad.Errores = i; Opciones.Guardar(); }
            }
        }

        void PaginaTienda(float W, float H)
        {
            Etiq(new Rect(0, 80, W, 80), "TIENDA", grande);
            Etiq(new Rect(0, 170, W, 40), $"Dinero: {Progreso.Dinero} €   (los puntos de cada turno se suman aquí)", centrado);
            float y = 230;
            foreach (Progreso.Mejora m in System.Enum.GetValues(typeof(Progreso.Mejora)))
            {
                var r = new Rect(W / 2 - 400, y, 800, 84);
                Caja(r, Tema.Panel);
                int nv = Progreso.Nivel(m);
                Etiq(new Rect(r.x + 20, r.y + 8, 420, 34), $"{Idioma.T(Progreso.Nombre(m))}  {new string('■', nv)}{new string('□', Progreso.NivelMaximo - nv)}", titulo);
                Etiq(new Rect(r.x + 20, r.y + 48, 460, 30), Progreso.Descripcion(m), pequeno);
                bool max = nv >= Progreso.NivelMaximo;
                GUI.enabled = !max && Progreso.Dinero >= Progreso.Precio(m);
                if (Boton(new Rect(r.x + 580, r.y + 16, 200, 52), max ? "Máximo" : $"Comprar {Progreso.Precio(m)} €")) Progreso.Comprar(m);
                GUI.enabled = true;
                y += 96;
            }
            if (Boton(new Rect(W / 2 - 160, y + 10, 320, 60), "Volver")) pagina = Pagina.Inicio;
        }

        float Deslizador(float y, float W, string nombre, float valor, float min, float max, string formato)
        {
            Etiq(new Rect(W / 2 - 380, y, 300, 40), nombre, deslizTexto);
            float v = GUI.HorizontalSlider(new Rect(W / 2 - 60, y + 14, 340, 30), valor, min, max);
            Etiq(new Rect(W / 2 + 300, y, 120, 40), string.Format(formato, v), deslizTexto);
            return v;
        }

        void PaginaOpciones(float W, float H, System.Action volver)
        {
            EstilosMenu();
            Etiq(new Rect(0, 60, W, 80), "OPCIONES", grande);
            Etiq(new Rect(W / 2 - 380, 150, 300, 40), "Idioma", deslizTexto);
            for (int i = 0; i < Idioma.Codigos.Length; i++)
                if (Boton(new Rect(W / 2 - 60 + i * 96, 150, 92, 40), Idioma.NombresPropios[i], Idioma.Actual == i ? botonPeqSel : botonPeq)) { Idioma.Actual = i; }
            float y = 200;
            Opciones.VolumenGeneral = Deslizador(y, W, "Volumen general", Opciones.VolumenGeneral, 0, 1, "{0:P0}"); y += 56;
            Opciones.VolumenMusica = Deslizador(y, W, "Música", Opciones.VolumenMusica, 0, 1, "{0:P0}"); y += 56;
            Opciones.VolumenEfectos = Deslizador(y, W, "Efectos", Opciones.VolumenEfectos, 0, 1, "{0:P0}"); y += 56;
            Opciones.Sensibilidad = Deslizador(y, W, "Sensibilidad del ratón", Opciones.Sensibilidad, 0.2f, 3f, "{0:0.0}x"); y += 56;
            Opciones.CampoVision = Deslizador(y, W, "Campo de visión", Opciones.CampoVision, 55, 100, "{0:0}°"); y += 64;
            bool inv = Casilla(new Rect(W / 2 - 380, y, 500, 44), Opciones.InvertirY, "Invertir ratón vertical");
            if (inv != Opciones.InvertirY) Opciones.InvertirY = inv; y += 54;
            Etiq(new Rect(W / 2 - 380, y, 310, 40), "Segundo jugador aquí", deslizTexto);
            for (int i = 0; i < Opciones.NombresLocal.Length; i++)
                if (Boton(new Rect(W / 2 - 60 + i * 164, y, 158, 40), Opciones.NombresLocal[i], Opciones.ModoLocal == i ? botonPeqSel : botonPeq)) Opciones.ModoLocal = i;
            y += 54;
            bool verFps = Casilla(new Rect(W / 2 - 380, y, 760, 44), Opciones.MostrarFps, "Contador de FPS");
            if (verFps != Opciones.MostrarFps) Opciones.MostrarFps = verFps; y += 54;
            // ---- pantalla ----
            Etiq(new Rect(W / 2 - 380, y, 300, 40), "Pantalla", deslizTexto);
            for (int i = 0; i < 3; i++)
                if (Boton(new Rect(W / 2 - 60 + i * 150, y, 140, 40), Opciones.NombresModo[i], Opciones.ModoPantalla == i ? botonPeqSel : botonPeq)) Opciones.ModoPantalla = i;
            y += 52;
            var res = Opciones.Resoluciones(); var actual = Opciones.ResolucionActual;
            int ir = System.Array.IndexOf(res, actual); if (ir < 0) ir = res.Length - 1;
            Etiq(new Rect(W / 2 - 380, y, 300, 40), "Resolución", deslizTexto);
            if (Boton(new Rect(W / 2 - 60, y, 60, 40), "<", botonPeq) && ir > 0) Opciones.PonerResolucion(res[ir - 1]);
            Etiq(new Rect(W / 2 + 4, y, 312, 40), $"{actual.x} × {actual.y}", centroNormal);
            if (Boton(new Rect(W / 2 + 320, y, 60, 40), ">", botonPeq) && ir < res.Length - 1) Opciones.PonerResolucion(res[ir + 1]);
            y += 52;
            Etiq(new Rect(W / 2 - 380, y, 300, 40), "Suavizado de bordes", deslizTexto);
            if (!Opciones.PermiteMSAA) Etiq(new Rect(W/2-60,y,480,40),"Desactivado por rendimiento",pequeno);
            else
            {
            int[] msaa = { 0, 2, 4, 8 };
            for (int i = 0; i < msaa.Length; i++)
                if (Boton(new Rect(W / 2 - 60 + i * 112, y, 104, 40), msaa[i] == 0 ? "No" : msaa[i] + "x", Opciones.Suavizado == msaa[i] ? botonPeqSel : botonPeq)) Opciones.Suavizado = msaa[i];
            }
            y += 52;
            Etiq(new Rect(W / 2 - 380, y, 300, 40), "FPS máximo", deslizTexto);
            {
                // barra de 20 a 240 (al final del todo: sin límite) y casilla para escribir el número
                bool vs = Opciones.VSync;
                int fpsAhora = Opciones.FpsMaximo;
                GUI.enabled = !vs;
                float inicial = fpsAhora <= 0 ? 250f : Mathf.Clamp(fpsAhora,20,250);
                float v = GUI.HorizontalSlider(new Rect(W / 2 - 60, y + 14, 250, 30), inicial, 20f, 250f);
                int nuevoFps = v >= 245f ? 0 : Mathf.RoundToInt(v / 5f) * 5;
                if (!vs && v != inicial && nuevoFps != fpsAhora) { Opciones.FpsMaximo = nuevoFps; campoFps = null; }
                if (campoFps == null) campoFps = Opciones.FpsMaximo <= 0 ? "" : Opciones.FpsMaximo.ToString();
                GUI.SetNextControlName("campoFps");
                var escrito = GUI.TextField(new Rect(W / 2 + 200, y + 2, 90, 36), campoFps, 4, campoSt);
                if (escrito != campoFps)
                {
                    campoFps = new string(System.Array.FindAll(escrito.ToCharArray(), char.IsDigit));
                    if (campoFps == "") Opciones.FpsMaximo = 0;
                    else if (int.TryParse(campoFps, out int n) && n >= 10) Opciones.FpsMaximo = Mathf.Min(n, 999);
                }
                GUI.enabled = true;
                if (Boton(new Rect(W / 2 + 300, y, 80, 40), "VSync", vs ? botonPeqSel : botonPeq)) Opciones.VSync = !vs;
                Etiq(new Rect(W / 2 - 60, y + 34, 330, 22), vs ? "Con VSync manda la pantalla" : Opciones.FpsMaximo <= 0 ? "Sin límite (casilla vacía)" : $"{Opciones.FpsMaximo} FPS", pequeno);
            }
            y += 66;
            Etiq(new Rect(W / 2 - 380, y, 300, 40), "Calidad gráfica", deslizTexto);
            var nombres = QualitySettings.names;
            float anchoCal = Mathf.Min(100f, (480f - 4f * (nombres.Length - 1)) / Mathf.Max(1, nombres.Length));
            for (int i = 0; i < nombres.Length; i++)
            {
                bool sel = Opciones.Calidad == i;
                var s = sel ? botonPeqSel : botonPeq;
                if (Boton(new Rect(W / 2 - 60 + i * (anchoCal + 4), y, anchoCal, 40), NombreCalidad(nombres[i]), s)) Opciones.Calidad = i;
            }
            y += 70;
            if (Boton(new Rect(W / 2 - 160, y, 320, 60), "Volver")) { Opciones.Guardar(); volver(); }
        }

        /// <summary>Guía de objetos: una ficha por cosa, con su color de la partida, de dónde sale y para qué sirve.</summary>
        void PaginaGuia(float W, float H, System.Action volver)
        {
            EstilosMenu();
            Etiq(new Rect(0, 50, W, 80), "GUÍA DE OBJETOS", grande);
            var fichas = GuiaObjetos.Fichas;
            const float ancho = 720, alto = 82, sep = 8;
            int filas = (fichas.Length + 1) / 2;
            for (int i = 0; i < fichas.Length; i++)
            {
                var r = new Rect(W / 2 - ancho - 10 + (i / filas) * (ancho + 20), 144 + (i % filas) * (alto + sep), ancho, alto);
                Caja(r, Tema.Panel);
                Tema.Caja(new Rect(r.x + 14, r.y + 17, 48, 48), GuiaObjetos.ColorDe(fichas[i]), 8);
                Etiq(new Rect(r.x + 80, r.y + 6, ancho - 96, 30), fichas[i].nombre, normal);
                Etiq(new Rect(r.x + 80, r.y + 36, ancho - 96, 44), fichas[i].texto, pequeno);
            }
            if (Boton(new Rect(W / 2 - 160, 144 + filas * (alto + sep) + 12, 320, 60), "Volver")) volver();
        }

        void PaginaLogros(float W, float H)
        {
            EstilosMenu();
            Etiq(new Rect(0, 50, W, 80), "LOGROS", grande);
            float y = 150; int mitad = (Logros.Cantidad + 1) / 2;
            for (int i = 0; i < Logros.Cantidad; i++)
            {
                bool si = Logros.Tiene((Logros.Id)i);
                var r = new Rect(i < mitad ? W / 2 - 710 : W / 2 + 10, y + (i % mitad) * 88, 700, 80);   // dos columnas: con 16 ya no cabían en una
                Caja(r, si ? Tema.AcentoOscuro : Tema.ConAlfa(Tema.Panel, 0.75f));
                Etiq(new Rect(r.x + 20, r.y + 10, 660, 30), (si ? "[x] " : "[ ] ") + Logros.Nombres[i], si ? oroNormal : normal);
                Etiq(new Rect(r.x + 20, r.y + 42, 660, 30), si || i < 3 || i >= 12 ? Logros.Descripciones[i] : "???  (sigue jugando)", pequeno);
            }
            y += mitad * 88;
            if (Boton(new Rect(W / 2 - 160, y + 10, 320, 60), "Volver")) pagina = Pagina.Inicio;
        }

        // tecla que se está cambiando: (jugador, acción) o jugador = -1
        int cambiandoJugador = -1; Teclas.Accion cambiandoAccion;
        static int fotogramaCambio = -10;
        /// <summary>¿Se está eligiendo una tecla en Controles? (ese Esc la cancela, no cierra la pausa)</summary>
        public static bool CambiandoTecla => Time.frameCount - fotogramaCambio <= 2;

        /// <summary>Nombre corto en español de cada nivel de calidad de Unity.</summary>
        static string NombreCalidad(string n)
        {
            switch (n)
            {
                case "Very Low": return "Mínima";
                case "Low": return "Baja";
                case "Medium": return "Media";
                case "High": return "Alta";
                case "Very High": return "Muy alta";
                case "Ultra": return "Ultra";
                default: return n.Length > 8 ? n.Substring(0, 8) : n;
            }
        }

        void PaginaControles(float W, float H, System.Action volver)
        {
            EstilosMenu();
            Etiq(new Rect(0, 40, W, 70), "CONTROLES", grande);
            // capturar la tecla nueva
            if (cambiandoJugador >= 0) fotogramaCambio = Time.frameCount;
            var e = Event.current;
            if (cambiandoJugador >= 0 && e.type == EventType.KeyDown && e.keyCode != KeyCode.None)
            {
                if (e.keyCode != KeyCode.Escape && e.keyCode != KeyCode.P) Teclas.Poner(cambiandoJugador, cambiandoAccion, e.keyCode);
                cambiandoJugador = -1;
                e.Use();
            }
            if (cambiandoJugador >= 0 && e.type == EventType.MouseDown && e.button == 1) { Teclas.Poner(cambiandoJugador, cambiandoAccion, KeyCode.None); cambiandoJugador = -1; e.Use(); }

            float x0 = W / 2 - 470, colA = x0 + 380, colB = x0 + 650, ancho = 250, y = 120;
            Etiq(new Rect(x0 + 20, y, 340, 34), "Acción", oroNormal);
            Etiq(new Rect(colA, y, ancho, 34), "Jugador 1", oroCentro);
            Etiq(new Rect(colB, y, ancho, 34), "Jugador 2", oroCentro);
            y += 40;
            for (int i = 0; i < Teclas.Cantidad; i++)
            {
                var a = (Teclas.Accion)i;
                Caja(new Rect(x0, y, 940, 44), i % 2 == 0 ? Tema.Panel : Tema.ConAlfa(Tema.Panel, 0.7f));
                Etiq(new Rect(x0 + 20, y + 6, 340, 34), Teclas.Nombres[i], normal);
                for (int jg = 0; jg < 2; jg++)
                {
                    bool esta = cambiandoJugador == jg && cambiandoAccion == a;
                    var r = new Rect(jg == 0 ? colA : colB, y + 4, ancho, 36);
                    string txt = esta ? "Pulsa una tecla…" : Teclas.Nombre(Teclas.Tecla(jg, a));
                    if (Boton(r, txt, esta ? botonPeqSel : botonPeq)) { cambiandoJugador = jg; cambiandoAccion = a; }
                }
                y += 48;
            }
            Etiq(new Rect(x0, y + 4, 940, 30), "Pulsa una casilla y luego la tecla nueva · clic derecho la deja vacía · Esc cancela · si la tecla ya se usaba, se intercambian", pequeno);
            Etiq(new Rect(x0, y + 30, 1300, 30), "Fijos: rueda del ratón acerca/aleja · clic izquierdo también repara · Esc o P pausa · mando: palanca, A coger, X reparar, B soltar, LB correr", pequeno);
            if (Boton(new Rect(W / 2 - 330, y + 70, 300, 60), "Restablecer")) { Teclas.Restablecer(); cambiandoJugador = -1; }
            if (Boton(new Rect(W / 2 + 30, y + 70, 300, 60), "Volver")) { cambiandoJugador = -1; volver(); }
        }

        void MenuPausa(GestorPartida gp, float W, float H)
        {
            EstilosMenu();
            Caja(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, 0.75f));
            if (opcionesEnPausa) { PaginaOpciones(W, H, () => opcionesEnPausa = false); return; }
            if (pagina == Pagina.Controles) { PaginaControles(W, H, () => pagina = Pagina.Inicio); return; }
            if (pagina == Pagina.Guia) { PaginaGuia(W, H, () => pagina = Pagina.Inicio); return; }
            Etiq(new Rect(0, 200, W, 90), "PAUSA", grande);
            if (Red.Activa) Etiq(new Rect(0, 280, W, 34), "En red el turno sigue corriendo para los demás", subtituloPeq);
            float x = W / 2 - 200, y = 330;
            if (Boton(new Rect(x, y, 400, 70), "Continuar", botonGrande)) gp.Reanudar(); y += 86;
            if (!Red.EsCliente) { if (Boton(new Rect(x, y, 400, 60), "Reiniciar turno")) gp.Repetir(); y += 74; }
            if (Boton(new Rect(x, y, 400, 60), "Opciones")) opcionesEnPausa = true; y += 74;
            if (Boton(new Rect(x, y, 400, 60), "Controles")) pagina = Pagina.Controles; y += 74;
            if (Boton(new Rect(x, y, 400, 60), "Guía de objetos")) pagina = Pagina.Guia; y += 74;
            if (Red.Activa)
            {
                if (Red.EsServidor && Boton(new Rect(x, y, 400, 60), "Volver a la sala")) gp.Menu();
                if (Red.EsServidor) y += 74;
                if (Boton(new Rect(x, y, 400, 60), Red.EsServidor ? "Cerrar la partida" : "Salir de la partida")) Red.Salir(); y += 74;
            }
            else { if (Boton(new Rect(x, y, 400, 60), "Menú principal")) gp.Menu(); y += 74; }
            if (Boton(new Rect(x, y, 400, 60), "Salir del juego")) gp.SalirDelJuego();
            if (gp.NivelActual) Etiq(new Rect(0, H - 120, W, 30), $"{gp.NivelActual.nombre} · {gp.Puntos} puntos · quedan {Mathf.CeilToInt(gp.Restante) / 60}:{Mathf.CeilToInt(gp.Restante) % 60:00}", centroNormal);
        }

        /// <summary>Ruleta de bailes: 6 casillas en círculo; se señala con el ratón (o 1-6) y se suelta la B.</summary>
        void Ruleta(Jugador j, float W, float H)
        {
            EstilosMenu();
            var c = new Vector2(W / 2, H / 2);
            float radio = 340;   // 11 bailes: así no se pisan las casillas
            Caja(new Rect(c.x - 120, c.y - 50, 240, 100), Tema.Panel);
            Etiq(new Rect(c.x - 120, c.y - 46, 240, 50), j.RuletaSeleccion > 0 ? Bailes.Nombres[j.RuletaSeleccion - 1] : "BAILES", centrado);
            Etiq(new Rect(c.x - 120, c.y + 4, 240, 40), "suelta B para bailar", pequenoCentro);
            for (int i = 1; i <= Bailes.Cantidad; i++)
            {
                float ang = (i - 1) * (360f / Bailes.Cantidad) * Mathf.Deg2Rad;
                var p = c + new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang)) * radio;
                var r = new Rect(p.x - 85, p.y - 38, 170, 76);
                bool sel = j.RuletaSeleccion == i;
                if (sel) Caja(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Oro);
                Caja(r, sel ? Tema.AcentoOscuro : Tema.Panel);
                Etiq(new Rect(r.x, r.y + 6, r.width, 40), Bailes.Nombres[i - 1], sel ? oroCentroTitulo : centrado);
                Etiq(new Rect(r.x, r.y + 44, r.width, 26), i.ToString(), pequenoCentro);
            }
        }

        /// <summary>Texto de ayuda según lo que hay en el punto de mira.</summary>
        static string Ayuda(Jugador j)
        {
            var e = j.Mirando;
            if (!e) return "";
            string lleva = j.Lleva ? j.Lleva.Def.nombre : null;
            switch (e)
            {
                case Servidor s:
                    if (s.Estado == Servidor.EstadoServidor.Vacio)
                        return s.FaltanParaInstalar.Any() ? $"{s.nombreServidor}: falta {string.Join(", ", s.FaltanParaInstalar.Select(p => p.nombre))}" + (lleva != null ? "\n[E] meter " + lleva : "")
                                                          : $"{s.nombreServidor}: [Clic] montar servidor";
                    if (!s.Roto) return $"{s.nombreServidor}: funciona";
                    if (s.AlInstante) return $"{s.nombreServidor}: {s.Averia.nombre}\n[Clic] reparar al instante";
                    if (s.Averia.herramienta) return $"{s.nombreServidor}: {s.Averia.nombre}\n[Clic] reparar con {s.Averia.pieza.nombre} en la mano";
                    if (s.Doble && s.PiezaPuesta) return $"{s.nombreServidor}: {s.Averia.nombre}\n[Clic] reparar entre dos";
                    if (!s.PiezaPuesta) return $"{s.nombreServidor}: {s.Averia.nombre}\n" + (lleva != null ? $"[E] meter {lleva}" : $"necesita {s.Averia.pieza.nombre}");
                    return $"{s.nombreServidor}: {s.Averia.nombre}\n[Clic] reparar";
                case Dispensador d:
                    return lleva == null ? $"[E] coger {d.objeto.nombre}" : (d.objeto == j.Lleva.Def ? $"[E] devolver {lleva}" : d.objeto.nombre);
                case Charco _:
                    return lleva == "Fregona" ? "[Clic] fregar" : "Charco: trae la fregona";
                case CableSuelo _:
                    return "[E] recoger el cable";
                case CuadroElectrico _:
                    return GestorEnergia.Instancia && GestorEnergia.Instancia.Apagon ? "[Clic] rearmar la luz" : "Cuadro eléctrico";
                case Carrito _:
                    return lleva == null ? "[E] empujar el carrito" : "Suelta lo que llevas para empujar el carrito";
                case EnSuelo s2:
                    return s2.Contenido ? $"[E] coger {s2.Contenido.Def.nombre}" : "";
                case Papelera _:
                    return lleva != null ? $"[E] reciclar {lleva}" : "Reciclaje";
                case Telefono t:
                    return t.Sonando ? "[Clic] atender la llamada" : "Teléfono del jefe";
                case EstacionProceso p:
                    if (p.Contenido) return p.manual ? $"{p.Contenido.Def.nombre}\n[Clic] trabajar · [E] coger" : $"[E] coger {p.Contenido.Def.nombre}";
                    return lleva != null ? $"[E] dejar {lleva}" : "Vacía";
                default:
                    if (e.Contenido) return lleva == null ? $"[E] coger {e.Contenido.Def.nombre}" : "";
                    return lleva != null ? $"[E] dejar {lleva}" : "";
            }
        }
    }
}
