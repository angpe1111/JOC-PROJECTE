using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Interfaz provisional con IMGUI (no necesita prefabs ni paquetes):
    /// averías activas arriba, misiones a la derecha, uptime/temperatura/puntos/tiempo, avisos y pantalla final.
    /// Para el juego final conviene rehacerla con UI Toolkit o uGUI.
    /// </summary>
    public partial class HUD : MonoBehaviour
    {
        GUIStyle titulo, normal, pequeno, grande, centrado, normalAjustado;
        // estilos derivados: se crean una sola vez (antes se creaban decenas en cada dibujado)
        GUIStyle ayudaSt, centroNormal, resbalaSt, derechaPeq, subtituloPeq, errorSt, portadaSt, subPortadaSt, oroNormal, oroCentro, oroCentroPeq, oroTitulo, campoSt, oroCentroTitulo, pequenoCentro, equipoSt, avisoSt, relojSt, cabeceraSt, etiquetaSt, oscuroSt, chapaSt, avisoGrandeSt, finSt, oroPistaSt, puntosFinSt, chapitaSt, numeroSt, miniSt, oscuroClaroSt;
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
            portadaSt = Tema.Texto(66, Tema.Tinta, true, TextAnchor.MiddleLeft);
            subPortadaSt = Tema.Texto(22, Tema.Tinta, false, TextAnchor.MiddleLeft);
            oroNormal = Tema.Texto(Tema.TNormal, Oro, true);
            oroTitulo = Tema.Texto(Tema.TTitulo, Oro, true);
            oroCentro = Tema.Texto(Tema.TNormal, Oro, true, TextAnchor.MiddleCenter);
            oroCentroTitulo = Tema.Texto(Tema.TTitulo, Oro, true, TextAnchor.MiddleCenter);
            oroCentroPeq = Tema.Texto(Tema.TPequeno, Oro, false, TextAnchor.UpperCenter, true);
            pequenoCentro = Tema.Texto(Tema.TPequeno + 2, Tema.Tinta, false, TextAnchor.MiddleCenter, true);
            avisoSt = Tema.Texto(14, Tema.Tinta, false, TextAnchor.MiddleLeft, true);
            campoSt = Tema.Campo(24);
            relojSt = Tema.Texto(46, Tema.Tinta, true, TextAnchor.MiddleLeft);
            cabeceraSt = Tema.Texto(44, Tema.Tinta, true, TextAnchor.MiddleLeft);
            etiquetaSt = Tema.Texto(Tema.TNormal, Tema.TintaOscura, true, TextAnchor.MiddleCenter);
            oscuroSt = Tema.Texto(Tema.TPequeno, Tema.TintaOscura, true, TextAnchor.MiddleCenter);
            oscuroClaroSt = Tema.Texto(Tema.TPequeno, Tema.Tinta, false, TextAnchor.MiddleCenter);
            miniSt = Tema.Texto(14, Tema.Apagado, false, TextAnchor.MiddleLeft, true);
            equipoSt = Tema.Texto(15, Tema.Apagado, true, TextAnchor.MiddleCenter);
            numeroSt = Tema.Texto(44, Tema.Acento, true, TextAnchor.MiddleCenter);
            chapitaSt = Tema.Texto(Tema.TNormal + 2, Tema.Tinta, true, TextAnchor.MiddleRight);
            finSt = Tema.Texto(40, Tema.Tinta, true, TextAnchor.MiddleCenter); oroPistaSt = Tema.Texto(Tema.TNormal, Oro, true, TextAnchor.MiddleCenter, true); puntosFinSt = Tema.Texto(36, Tema.TintaOscura, true, TextAnchor.MiddleCenter);
            avisoGrandeSt = Tema.Texto(26, Tema.TintaOscura, true, TextAnchor.MiddleCenter);
            chapaSt = Tema.Texto(Tema.TTitulo, Tema.Tinta, true, TextAnchor.MiddleRight);
        }

        /// <summary>Estrellas dibujadas una a una: las ganadas doradas y las que faltan en gris.</summary>
        void Estrellas(Rect r, int ganadas, GUIStyle s, float paso)
        {
            float x = r.x + (r.width - paso * 3) / 2, lado = Mathf.Min(paso, r.height) * 0.94f;
            for (int i = 0; i < 3; i++)
            {
                var e = new Rect(x + i * paso + (paso - lado) / 2, r.y + (r.height - lado) / 2, lado, lado);
                if (i < ganadas) Tema.Icono(new Rect(e.x, e.y + 2, e.width, e.height), "estrella", new Color(0, 0, 0, 0.45f));
                Tema.Icono(e, "estrella", i < ganadas ? Oro : EstrellaApagada);
            }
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

        void Caja(Rect r, Color c)
        {
            // los paneles son chapas; lo que cubre la pantalla, las rayas y las muestras de color, lisos
            bool panel = r.height > 30 && r.height < 600 && r.width > 30 && c.a > 0.3f && Mathf.Max(c.r, Mathf.Max(c.g, c.b)) < 0.7f;
            if (panel) Tema.Placa(r, c); else CajaLisa(r, c);
        }

        void CajaLisa(Rect r, Color c) => Tema.Caja(r, c, r.height >= 600 || r.width <= 30 || r.height <= 30 ? Mathf.Min(r.height, r.width) / 2f * (r.height >= 600 ? 0 : 1) : Tema.Radio);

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
            if (IntroEstudio.Tapa) return;   // la intro del estudio ocupa toda la pantalla
            Estilos();
            var gp = GestorPartida.Instancia;
            var ga = GestorAverias.Instancia;
            var gm = GestorMisiones.Instancia;
            // Escalado adaptable a cualquier resolución (720p, 1080p, 2K 2560x1440, 4K, ultrawide o ventana estrecha)
            float esc = Mathf.Max(0.35f, Mathf.Min(Screen.height / 1080f, Screen.width / 1600f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(esc, esc, 1));
            var jugandoGp = GestorPartida.Instancia;
            if (jugandoGp && jugandoGp.Jugando && !jugandoGp.EnPausa && !JugadoresLocales.Segundo) { esc *= Opciones.TamHud; GUI.matrix = Matrix4x4.Scale(new Vector3(esc, esc, 1)); }
            float W = Screen.width / esc, H = Screen.height / esc;
            ContadorFps(W, H);

            if (gp && gp.Fase == GestorPartida.Estado.Menu && Proyeccion(W, H)) return;
            if (gp && gp.Fase == GestorPartida.Estado.Menu) { if (Red.Activa) Sala(gp, W, H); else Menu(gp, W, H); return; }
            if (gp && gp.EnPausa) { MenuPausa(gp, W, H); return; }
            if (RecursosRumanos.EnCurso) { RecursosRumanos.Instancia.Dibujar(W, H); return; }
            if (Reparto.Activo) { opcionesEnPausa = false; pagina = Pagina.Inicio; cambiandoJugador = -1; PantallaReparto(gp, W, H); LogroNuevo(W, H); return; }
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
                const float anT = 132;
                int maxVer = Mathf.Min(rotosCache.Count, Mathf.Max(1, Mathf.FloorToInt((W - 380) / (anT + 8))));
                for (int i = 0; i < maxVer; i++)
                {
                    // sin letras: lo que pide (con su aro), lo que hace falta además y el tiempo que queda
                    var s = rotosCache[i];
                    bool caido = s.Estado == Servidor.EstadoServidor.Caido, late = Mathf.Repeat(Time.unscaledTime, 0.7f) < 0.45f;
                    var r = new Rect(x, 18, anT, 110);
                    var c = IconoDe.Urgencia(s);
                    Caja(r, s.EnLlamas ? Tema.Hex(0x5E300F, 0.96f) : caido ? Tema.PeligroOscuro : Tema.Panel);
                    bool vip = GestorSucesos.Instancia && GestorSucesos.Instancia.Vip == s;
                    if (vip) Tema.Marco(r, Color.clear, Oro);
                    Tema.Disco(new Vector2(r.x + 46, r.y + 47), 74, IconoDe.Averia(s), caido && !late ? Tema.ConAlfa(c, 0.45f) : c, 4);
                    if (s.Corto.Length <= 5) GUI.Label(new Rect(r.xMax - 50, r.y + 68, 48, 20), s.Corto, equipoSt);   // lo mismo que lleva pintado en el techo
                    float by = r.y + 22;
                    void Tambien(string icono, Color ci) { if (by > r.y + 60) return; Tema.Insignia(new Vector2(r.xMax - 26, by), 29, icono, ci); by += 31; }
                    if (s.EnLlamas) Tambien("llama", Tema.Hex(0xFF8A2A));
                    if (s.Doble) Tambien("gente", Tema.Info);
                    if (s.Averia && s.Averia.necesitaAltura && !s.EnLlamas) Tambien("escalera", Tema.Crema);
                    if (vip) Tambien("corona", Oro);
                    if (caido && !s.EnLlamas) Tambien("aviso", Tema.Peligro);
                    if (s.Progreso > 0) Barra(new Rect(r.x + 11, r.y + 92, r.width - 22, 10), s.Progreso, Tema.Info);
                    else Barra(new Rect(r.x + 11, r.y + 92, r.width - 22, 10), caido ? 1f : s.FraccionRestante, caido && !late ? Tema.ConAlfa(c, 0.35f) : c);
                    x += anT + 8;
                }
            }

            // ---- estado de la sala (arriba a la derecha) ----
            if (gp)
            {
                float rx = W - 340;
                if (PropHunt.Activo) VendaPropHunt(W, H);
                if (gp.EsPropHunt) { if (PropHunt.Activo) PanelPropHunt(gp, rx); }
                else if (gp.EsContrarreloj) PanelContrarreloj(gp, rx); else if (!gp.EsTutorial) EstadoTurno(gp, ga, rx); else if (gp.Jugando) PanelTutorial(gp, W);

                // ---- misiones (si el turno usa la pizarra, solo se ven cerca de ella) ----
                var gpz = GestorPizarra.Instancia;
                bool verTareas = !gpz || gpz.PuedeVerTareas;
                if (gm && gm.activas.Count > 0 && !verTareas)
                {
                    Caja(new Rect(rx - 10, 266, 340, 64), Tema.Panel);
                    Tema.Icono(new Rect(rx, 279, 36, 36), gpz.Colgada ? "aviso" : "tareas", gpz.Colgada ? Tema.Peligro : Tema.Acento);
                    Etiq(new Rect(rx + 46, 271, 280, 28), gpz.Colgada ? "PIZARRA SIN CONEXIÓN" : $"TAREAS: {gm.activas.Count}", normal);
                    Etiq(new Rect(rx + 46, 298, 280, 28), gpz.Colgada ? "Busca el pendrive en la caja de material" : "Ve a la pizarra del aula para leerlas", pequeno);
                }
                if (gm && gm.activas.Count > 0 && verTareas)
                {
                    float y = 268;
                    Tema.Etiqueta(new Rect(rx - 10, y, 150, 28), Idioma.T("MISIONES"), etiquetaSt, Tema.Crema);
                    y += 36;
                    foreach (var m in gm.activas)
                    {
                        Caja(new Rect(rx - 10, y, 340, 92), Tema.Panel);
                        Etiq(new Rect(rx, y + 3, 240, 32), m.def.titulo, normal);
                        Etiq(new Rect(rx + 240, y + 3, 80, 32), m.Texto, normal);
                        Etiq(new Rect(rx, y + 30, 320, 40), m.def.descripcion, pequeno);
                        Barra(new Rect(rx, y + 74, 300, 8), m.Fraccion, Color.Lerp(Tema.Peligro, Tema.Info, m.Fraccion));
                        y += 100;
                    }
                }

                if (gp.TiempoAviso > 0 && !string.IsNullOrEmpty(gp.MensajeAviso))
                {
                    if (AvisoDibujos.Es(gp.MensajeAviso)) AvisoDibujos.Grande(new Vector2(W / 2, 172), gp.MensajeAviso);
                    else
                    {
                        float am = Mathf.Max(420, centrado.CalcSize(new GUIContent(Idioma.T(gp.MensajeAviso))).x + 60);
                        Tema.Etiqueta(new Rect(W / 2 - am / 2, 140, am, 46), Idioma.T(gp.MensajeAviso), avisoGrandeSt, Tema.Crema);
                    }
                }

                if (gp.Jugando) Sucesos(gp, W);

                if (gp.Fase == GestorPartida.Estado.CuentaAtras)
                {
                    Etiq(new Rect(0, 0, W, H), Mathf.CeilToInt(gp.CuentaAtrasRestante).ToString(), grande);
                    if (!gp.EsTutorial && !gp.EsPropHunt) Consejo(W, H);
                }
                else if (gp.Fase == GestorPartida.Estado.Fin && gp.EsTutorial) FinTutorial(gp, W, H);
                else if (gp.Fase == GestorPartida.Estado.Fin && gp.EsContrarreloj) FinContrarreloj(gp, ga, W, H);
                else if (gp.Fase == GestorPartida.Estado.Fin && gp.EsPropHunt) FinPropHunt(gp, W, H);
                else if (gp.Fase == GestorPartida.Estado.Fin)
                {
                    CajaLisa(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, gp.SalaCaida ? 0.7f : 0.35f));
                    int rep = ga ? ga.Reparados : 0, mis = gm ? gm.Completadas : 0;
                    EstilosMenu();
                    var pf = new Rect(60, H / 2 - 330, 560, 640);
                    Tema.Placa(pf, Tema.Panel, true);
                    float fx = pf.x + 40, fa = pf.width - 80, fy = pf.y + 34;
                    Etiq(new Rect(fx, fy, fa, 50), gp.SalaCaida ? "¡La sala se ha caído!" : "¡Fin del turno!", finSt); fy += 62;
                    if (gp.NivelActual)
                    {
                        var nf = gp.NivelActual; int est = gp.EstrellasFinales;
                        Tema.Ranura(new Rect(fx, fy, fa, 112)); Estrellas(new Rect(fx, fy, fa, 108), est, grande, 118); fy += 122;
                        // qué ha faltado para la siguiente estrella
                        int metaF = est == 0 ? nf.estrella1 : est == 1 ? nf.estrella2 : nf.estrella3, faltan = metaF - gp.Puntos;
                        string pista = gp.EsInfinito ? $"Has aguantado {Contrarreloj.Reloj(gp.Aguantado)} · Récord {Contrarreloj.Reloj(GestorPartida.RecordInfinito)}" : est >= 3 ? "¡Turno perfecto!" : gp.SalaCaida ? "La sala llegó a 0 % de uptime: apaga antes los fuegos y los equipos caídos"
                            : est == 0 ? $"Te faltaron {faltan} puntos para la primera estrella" : est == 1 ? $"Te faltaron {faltan} puntos para la segunda estrella" : $"Te faltaron {faltan} puntos para la tercera estrella";
                        Etiq(new Rect(fx, fy, fa, 50), pista, oroPistaSt); fy += 60;
                    }
                    Tema.Etiqueta(new Rect(fx, fy, fa, 58), Idioma.T($"{gp.Puntos} puntos"), puntosFinSt, Tema.Crema); fy += 74;
                    Etiq(new Rect(fx, fy, fa, 34), $"{rep} averías reparadas  ·  {mis} misiones  ·  uptime {gp.Uptime:0}%", oscuroClaroSt); fy += 30;
                    if (gp.NivelActual) { Etiq(new Rect(fx, fy, fa, 34), (gp.EsRecord ? "¡NUEVO RÉCORD!  " : $"Récord: {gp.RecordActual}  ") + (Red.Activa ? $"· +{gp.Cobrado} € para cada uno" : $"· Dinero para la tienda: {Progreso.Dinero}"), gp.EsRecord ? oroCentroPeq : oscuroClaroSt); }
                    float fb = pf.yMax - 164;
                    if (Red.EsCliente) Etiq(new Rect(fx, fb, fa, 130), "Esperando a que el anfitrión elija qué hacer...", centroNormal);
                    else
                    {
                        if (Boton(new Rect(fx, fb, fa, 64), "Repetir turno (R)", botonGrande, "repetir")) gp.Repetir();
                        if (Boton(new Rect(fx, fb + 74, fa, 56), Red.Activa ? "Volver a la sala (M)" : "Menú principal (M)", null, "casa")) gp.Menu();
                    }
                    Arreglado(ga, gp, W, H);
                    Resumen(W, H);
                }
            }

            // ---- punto de mira y lo que se puede hacer ----
            var j = Jugador.Local;
            if (j && !j.vistaCenital && j.primeraPersona && gp && gp.Jugando && !(PropHunt.Escondiendose && PropHunt.Instancia.Parado(j)))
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
                    Caja(new Rect(W / 2 - 270, 200, 540, 76), Tema.PeligroOscuro);
                    Tema.Icono(new Rect(W / 2 - 258, 216, 42, 42), "aviso", Tema.Acento);
                    Etiq(new Rect(W / 2 - 205, 206, 460, 30), "APAGÓN: rearma el cuadro eléctrico", normal);
                    Etiq(new Rect(W / 2 - 205, 236, 200, 30), $"SAI {ge.CargaSAI:0}%", normal);
                    Barra(new Rect(W / 2 - 60, 244, 310, 12), ge.CargaSAI / 100f, ge.CargaSAI < 35 ? Tema.Peligro : Tema.Acento);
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
            if (mm && gp && gp.Jugando && !gp.EsPropHunt && !Modificadores.Hay(Modificadores.M.SinMapa) && !mm.Grande)   // el mapa diría dónde está cada uno
                mm.Dibujar(JugadoresLocales.Segundo ? new Rect(W - 400, H - 460, 375, 250) : new Rect(W - 475, H - 410, 450, 300));
            // ---- eventos del aula (examen, alarma) ----
            var gau = GestorAula.Instancia;
            if (gau && gp && gp.Jugando && gau.Banner != null)
            {
                Caja(new Rect(W / 2 - 420, 196, 840, 50), gau.HayAlarma && Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f ? Tema.PeligroOscuro : Tema.InfoOscuro);
                Etiq(new Rect(0, 200, W, 44), gau.Banner, centrado);
            }
            // ---- lo nuevo de este turno ----
            bool mostrarAyuda = (!j || !j.VistaDeCelebracion) && (!gau || gau.Banner == null);
            if (mostrarAyuda && gp && gp.Jugando && gp.TiempoNovedades > 0 && gp.NivelActual && !string.IsNullOrEmpty(gp.NivelActual.novedades))
            {
                string extra = AveriasNuevas.Novedades(gp);
                var rn = new Rect(W / 2 - 460, 196, 920, extra != null ? 212 : 150);
                Tema.Placa(rn, Tema.Panel, true);
                Tema.Caja(new Rect(rn.x + 1, rn.y + 14, 5, rn.height - 28), Oro, 2);
                Etiq(new Rect(rn.x + 32, rn.y + 12, 860, 34), $"NUEVO EN ESTE TURNO  ·  {gp.NivelActual.nombre}  ·  {Dificultad.Nombres[(int)gp.DificultadPartida]}", oroNormal);
                Etiq(new Rect(rn.x + 32, rn.y + 46, 856, rn.height - 50), extra != null ? gp.NivelActual.novedades + "\n" + extra : gp.NivelActual.novedades, normalAjustado);
            }
            // ---- póster ----
            if (!poster) poster = FindAnyObjectByType<Poster>();
            if (poster && gp && gp.Jugando && poster.Fraccion > 0.08f)
            {
                Etiq(new Rect(0, H / 2 - 120, W, 30), "Leyendo la letra pequeña del póster…", centroNormal);
                Barra(new Rect(W / 2 - 150, H / 2 - 86, 300, 10), poster.Fraccion, Tema.Acento);
            }
            LogroNuevo(W, H);
            if (mm && gp && gp.Jugando && !gp.EsPropHunt && mm.Grande) mm.Dibujar(Rect.zero, W, H);   // mapa grande, encima de todo
            if (j && j.RuletaAbierta) Ruleta(j, W, H);
            if (Red.Activa)
                Etiq(new Rect(W - 420, H - 64, 400, 30), $"En red · {Jugador.Todos.Count} jugadores", derechaPeq);
        }

        /// <summary>El logro que se acaba de conseguir.</summary>
        void LogroNuevo(float W, float H)
        {
            if (Logros.TiempoUltimo > 0)
            {
                if (Event.current.type == EventType.Repaint) Logros.TiempoUltimo -= Time.unscaledDeltaTime;
                int li = (int)Logros.Ultimo;
                if (Reparto.Activo) H = 484;   // en el reparto va arriba: abajo están el carné y el cuentakilómetros
                Tema.Placa(new Rect(W / 2 - 320, H - 344, 640, 92), Tema.AcentoOscuro, true);
                Tema.Icono(new Rect(W / 2 - 292, H - 328, 60, 60), "trofeo", Oro);
                Etiq(new Rect(W / 2 - 230, H - 334, 520, 34), "¡LOGRO!  " + Logros.Nombres[li], oroCentro);
                Etiq(new Rect(W / 2 - 230, H - 298, 520, 34), Logros.Descripciones[li], pequenoCentro);
            }
        }

        /// <summary>Ayuda, lo que lleva y avisos de un jugador, en su parte de la pantalla (toda o media).</summary>
        void InfoJugador(Jugador j, float x0, float W, float H)
        {
            TeclasAhora(j, x0, W, H);
            float cx = x0 + W / 2;
            if (j.ConCarrito)
            {
                // una casilla por hueco; la pieza elegida, más grande y con el filo mostaza
                float paso = 58, x = cx - j.CapacidadCarrito * paso / 2;
                Tema.Placa(new Rect(x - 52, H - 136, j.CapacidadCarrito * paso + 62, 58), Tema.Panel);
                Tema.Icono(new Rect(x - 42, H - 123, 32, 32), "carro", Tema.Apagado);
                for (int i = 0; i < j.CapacidadCarrito; i++, x += paso)
                {
                    bool esta = i < j.Carga.Count && j.Carga[i], elegida = esta && i == j.Seleccion;
                    var r = new Rect(x + 3, H - (elegida ? 135 : 131), paso - 6, elegida ? 54 : 48);
                    if (!esta) { Tema.Ranura(r); continue; }
                    if (elegida) Tema.Caja(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Tema.Acento, 6);
                    Tema.Pieza(r, j.Carga[i].Def, j.Carga[i].Def.color);
                }
            }
            else if (j.Lleva)
            {
                var d = j.Lleva.Def;
                bool pila = j.Lleva.Usos >= 0;
                var r = new Rect(cx - (pila ? 68 : 40), H - 136, pila ? 136 : 80, 58);
                Tema.Placa(r, Tema.Panel);
                Tema.Pieza(new Rect(r.x + 5, r.y + 4, 70, 50), d, d.color);
                if (pila)
                {
                    EstilosTeclas();
                    Tema.Icono(new Rect(r.x + 80, r.y + 18, 24, 24), "bateria", j.Lleva.Usos <= 1 ? Tema.Peligro : Tema.Ok);
                    GUI.Label(new Rect(r.x + 107, r.y, 28, r.height), j.Lleva.Usos.ToString(), teclaTextoSt);
                }
            }
            if (j.Resbalando) Etiq(new Rect(x0, H / 2 + 100, W, 30), "¡Resbala!", resbalaSt);
            if (j.ConImpulso && j.ImpulsoActual != Jugador.Impulso.Turbo)   // el turbo ya sale con los power-ups
            {
                int n = Mathf.Clamp(j.numeroLocal, 0, 1);
                impulsoMax[n] = Mathf.Max(impulsoMax[n], j.ImpulsoRestante);
                Tema.Disco(new Vector2(cx - 90, H - 222), 38, j.ImpulsoActual == Jugador.Impulso.Cafe ? "cafe" : "zapatilla", Oro);
                Barra(new Rect(cx - 62, H - 227, 150, 10), j.ImpulsoRestante / impulsoMax[n], Oro);
            }
            else impulsoMax[Mathf.Clamp(j.numeroLocal, 0, 1)] = 0.1f;
        }
        readonly float[] impulsoMax = { 0.1f, 0.1f };

        /// <summary>Suceso en marcha (hora punta, cliente VIP...) y, debajo, los últimos avisos. A la izquierda, bajo las averías.</summary>
        void Sucesos(GestorPartida gp, float W)
        {
            var gs = GestorSucesos.Instancia;
            if (gs && gs.Titulo != null)
            {
                bool jefe = gs.Actual == GestorSucesos.Tipo.Jefe, malo = jefe || gs.Actual == GestorSucesos.Tipo.Ciberataque;
                var r = new Rect(20, 134, 440, jefe ? 80 : 58);
                Caja(r, malo ? Tema.PeligroOscuro : Tema.AcentoOscuro);
                Tema.Caja(new Rect(r.x, r.y + 8, 4, r.height - 16), malo ? Tema.Peligro : Oro, 2);
                if (jefe) Barra(new Rect(r.x + 14, r.y + 60, 412, 10), gs.VidaJefe, Tema.Peligro);
                Etiq(new Rect(r.x + 14, r.y + 5, 420, 32), gs.Titulo, oroNormal);
                Etiq(new Rect(r.x + 14, r.y + 31, 420, 24), gs.Detalle, pequeno);
            }
            float ancho = Mathf.Min(440, W / 2 - 480), y = gs && gs.Actual == GestorSucesos.Tipo.Jefe ? 222 : 200;
            var antes = GUI.color;
            foreach (var (texto, queda) in gp.Avisos)
            {
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(queda));
                Caja(new Rect(20, y, ancho, 40), Tema.ConAlfa(Tema.Panel, 0.6f * Mathf.Clamp01(queda)));
                if (AvisoDibujos.Es(texto)) AvisoDibujos.Fila(32, y + 20, 32, texto, Mathf.Clamp01(queda));
                else Etiq(new Rect(30, y, ancho - 16, 40), texto, avisoSt);
                y += 44;
            }
            GUI.color = antes;
        }

        // ------------------------------------------------------------------ teclas grandes: solo lo que se puede hacer ahora
        /// <summary>Una tecla con lo que hace: un dibujo de la acción y, si va con algo, su foto. Las de mantener pulsadas llevan una barra.</summary>
        struct TeclaAyuda { public string tecla, numero; public bool raton, mantener, apagada; public float hecho; public IconoDe.Cosa que, con; }
        readonly System.Collections.Generic.List<TeclaAyuda> teclasAhora = new System.Collections.Generic.List<TeclaAyuda>(6);
        /// <summary>Lo que pide lo que se tiene delante (la foto de la pieza que falta...). hay = ya se lleva en la mano.</summary>
        readonly System.Collections.Generic.List<(IconoDe.Cosa que, bool hay)> pide = new System.Collections.Generic.List<(IconoDe.Cosa, bool)>(4);
        GUIStyle teclaSt, teclaTextoSt;

        void EstilosTeclas()
        {
            if (teclaSt != null) return;
            teclaSt = Tema.Texto(22, Tema.TintaOscura, true, TextAnchor.MiddleCenter);
            teclaTextoSt = Tema.Texto(20, Tema.Tinta, true, TextAnchor.MiddleLeft);
        }

        /// <summary>
        /// Lo que se puede hacer en este momento, sin letras: cada tecla (la que el jugador tenga elegida) con el dibujo de lo que
        /// hace y la foto de la pieza. Encima, si lo que se mira pide algo que no se lleva, la foto de lo que falta.
        /// </summary>
        void TeclasAhora(Jugador j, float x0, float W, float H)
        {
            EstilosTeclas();
            teclasAhora.Clear(); pide.Clear();
            bool ph = PropHunt.Activo;
            if (ph) TeclasPropHunt(j); else Delante(j);

            if (j.ConCarrito)
            {
                if (j.Carga.Count > 1) Mas(j, Teclas.Accion.Pieza, "repetir");
                Mas(j, Teclas.Accion.Carrito, "carro", (IconoDe.Cosa)"soltar");
            }
            else if (j.Lleva)
            {
                if (j.Lleva.Def.segundosBebida > 0) Mas(j, Teclas.Accion.Reparar, "zapatilla", j.Lleva.Def);
                var amigo = j.Companero();
                Mas(j, !amigo || j.Mirando ? Teclas.Accion.Soltar : Teclas.Accion.Coger, amigo ? "gente" : "soltar");
            }
            if (j.PuedeLanzar && Jugador.Todos.Count > 1) Mas(j, Teclas.Accion.Lanzar, "flecha", j.Lleva.Def);
            if (j.PuedeHackear)
            {
                bool listo = j.HackeoRestante <= 0;
                if (!listo) Mas(j, Teclas.Accion.Habilidad, "hackear", default, true, $"{Mathf.CeilToInt(j.HackeoRestante)}");
                else if (GestorAverias.Instancia && rotosCache.Count > 0) Mas(j, Teclas.Accion.Habilidad, "hackear");
            }
            if (!ph && Jugador.Todos.Count > 1 && teclasAhora.Count < 3) Mas(j, Teclas.Accion.Marcar, "senalar");
            if (teclasAhora.Count == 0 && ph) return;
            if (teclasAhora.Count == 0)
            {
                // con las manos vacías y nada delante: lo básico
                string T(Teclas.Accion a) => Teclas.Nombre(Teclas.Tecla(j.numeroLocal, a));
                teclasAhora.Add(new TeclaAyuda { tecla = $"{T(Teclas.Accion.Arriba)} {T(Teclas.Accion.Izquierda)} {T(Teclas.Accion.Abajo)} {T(Teclas.Accion.Derecha)}", que = "mover" });
                Mas(j, Teclas.Accion.Correr, "zapatilla");
                if (j.numeroLocal == 0) Mas(j, Teclas.Accion.Mapa, "mapa");
            }

            if (pide.Count > 0)
            {
                float lado = 58, paso = 66, xp = x0 + W / 2 - (pide.Count - 1) * paso / 2, yp = H - (j.ConCarrito || j.Lleva ? 172 : 112);
                foreach (var (que, hay) in pide)
                {
                    Tema.Disco(new Vector2(xp, yp), lado, que, hay ? Tema.Ok : Tema.Acento, 4);
                    if (hay) Tema.Insignia(new Vector2(xp + 22, yp + 20), 24, "hecho", Tema.Ok);
                    xp += paso;
                }
            }

            // fila de teclas, centrada
            const float alto = 44, hueco = 26;
            float total = -hueco;
            foreach (var t in teclasAhora) total += AnchoAyuda(t) + hueco;
            float x = x0 + (W - total) / 2, y = H - 66;
            Tema.Placa(new Rect(x - 16, y - 8, total + 32, alto + 16), Tema.ConAlfa(Tema.Panel, 0.86f));
            foreach (var t in teclasAhora)
            {
                float at = AnchoTecla(t.tecla), alfa = t.apagada ? 0.45f : 1f, xi = x;
                Tema.Tecla(new Rect(xi, y, at, alto), t.apagada);
                GUI.Label(new Rect(xi, y - 2, at, alto - 2), t.tecla, teclaSt);
                xi += at;
                if (t.raton)
                {
                    Tema.Tecla(new Rect(xi + 4, y, 40, alto), t.apagada);
                    Tema.Icono(new Rect(xi + 11, y + 7, 26, 26), "raton", Tema.TintaOscura);
                    xi += 44;
                }
                if (t.mantener)
                {
                    // hay que mantenerla pulsada: la barra se llena sola una y otra vez, o con lo que se lleva hecho
                    float an = xi - x - 12, f = t.hecho > 0 ? t.hecho : Mathf.Clamp01(Mathf.Repeat(Time.unscaledTime * 0.7f, 1.25f));
                    Tema.Caja(new Rect(x + 6, y + alto - 1, an, 6), Tema.Fondo, 3);
                    Tema.Caja(new Rect(x + 7, y + alto, (an - 2) * f, 4), Tema.Info, 2);
                }
                xi += 10;
                if (t.que.Hay) { Tema.Icono(new Rect(xi, y + 6, 32, 32), t.que.icono, Tema.ConAlfa(t.que.color, alfa)); xi += 38; }
                if (t.con.pieza) { Tema.Foto(new Rect(xi, y - 2, 48, 48), t.con.pieza, alfa); xi += 52; }
                else if (t.con.Hay) { Tema.Icono(new Rect(xi, y + 9, 26, 26), t.con.icono, Tema.ConAlfa(t.con.color, alfa)); xi += 32; }
                if (t.numero != null) GUI.Label(new Rect(xi, y, 60, alto), t.numero, teclaTextoSt);
                x += AnchoAyuda(t) + hueco;
            }
        }
        float AnchoTecla(string t) => Mathf.Max(44, teclaSt.CalcSize(new GUIContent(t)).x + 22);
        float AnchoAyuda(TeclaAyuda t) => AnchoTecla(t.tecla) + (t.raton ? 44 : 0) + 10 + (t.que.Hay ? 38 : 0) + (t.con.pieza ? 52 : t.con.Hay ? 32 : 0)
            + (t.numero != null ? teclaTextoSt.CalcSize(new GUIContent(t.numero)).x + 4 : 0) - 6;

        void Mas(Jugador j, Teclas.Accion a, IconoDe.Cosa que, IconoDe.Cosa con = default, bool apagada = false, string numero = null)
        {
            if (teclasAhora.Count < 4) teclasAhora.Add(new TeclaAyuda { tecla = Teclas.Nombre(Teclas.Tecla(j.numeroLocal, a)), que = que, con = con, apagada = apagada, numero = numero });
        }

        /// <summary>Tecla de reparar (o el clic, para el jugador del ratón): hay que mantenerla. hecho = lo que se lleva de trabajo.</summary>
        void Trabajar(Jugador j, IconoDe.Cosa que, IconoDe.Cosa con = default, float hecho = 0, bool apagada = false)
        {
            teclasAhora.Add(new TeclaAyuda { tecla = Teclas.Nombre(Teclas.Tecla(j.numeroLocal, Teclas.Accion.Reparar)), raton = j.numeroLocal == 0, mantener = !apagada, hecho = hecho, que = que, con = con, apagada = apagada });
        }

        /// <summary>Lo que se puede hacer con lo que se tiene delante.</summary>
        void Delante(Jugador j)
        {
            var e = j.Mirando;
            if (!e) return;
            const Teclas.Accion E = Teclas.Accion.Coger;
            var lleva = j.Lleva ? j.Lleva.Def : null;
            var dentro = e.Contenido ? e.Contenido.Def : null;
            switch (e)
            {
                case Servidor s:
                    if (s.Estado == Servidor.EstadoServidor.Vacio)
                    {
                        bool falta = false, mete = false;
                        foreach (var d in s.FaltanParaInstalar) { falta = true; mete |= d == lleva; pide.Add((d, d == lleva)); }
                        if (!falta) Trabajar(j, "llave", default, s.Progreso); else if (mete) Mas(j, E, "meter", lleva);
                        return;
                    }
                    if (!s.Roto) return;
                    if (s.AlInstante) { Trabajar(j, IconoDe.Dibujo("rayo", Tema.Acento), default, s.Progreso); return; }
                    if (s.PiezaPuesta && !s.Averia.herramienta && !s.EnLlamas) { Trabajar(j, s.Doble ? "gente" : "llave", default, s.Progreso); return; }
                    bool sirve = s.Sirve(lleva);
                    if (s.Averia.herramienta || s.EnLlamas)
                    {
                        if (sirve) Trabajar(j, s.EnLlamas ? "llama" : "llave", lleva, s.Progreso); else pide.Add((s.Averia.pieza, false));
                        return;
                    }
                    if (sirve) Mas(j, E, "meter", lleva); else pide.Add((s.Averia.pieza, false));
                    return;
                case Dispensador d:
                    if (!d.objeto) return;
                    if (lleva && lleva.contenidoCaja) { if (lleva.contenidoCaja == d.objeto) Mas(j, E, "meter", lleva); else pide.Add((d.objeto, false)); return; }
                    if (!j.ConCarrito && lleva == d.objeto) { Mas(j, E, "meter", lleva); return; }
                    if (j.PuedeCoger) { if (d.Ilimitado || d.existencias > 0) Mas(j, E, "mano", d.objeto); else pide.Add((IconoDe.Dibujo("tienda", Tema.Peligro), false)); }
                    return;
                case Charco c:
                    if (c.EsPapel) Trabajar(j, "papel", default, c.Hecho);
                    else if (lleva && lleva == c.fregona) Trabajar(j, "gota", lleva, c.Hecho);
                    else if (c.fregona) pide.Add((c.fregona, false));
                    return;
                case CableSuelo _: Mas(j, E, "mano"); return;
                case CuadroElectrico _: if (GestorEnergia.Instancia && GestorEnergia.Instancia.Apagon) Trabajar(j, IconoDe.Dibujo("rayo", Tema.Acento)); return;
                case Telefono t: if (t.Sonando) Trabajar(j, "telefono"); return;
                case Impresora im: if (im.Atascada) Trabajar(j, "llave", default, im.Progreso); return;
                case Carrito _: if (!lleva) Mas(j, E, "carro"); return;
                case Papelera _: if (lleva) Mas(j, E, "reciclar", lleva); return;
                case Cafetera _: Mas(j, E, "cafe"); return;
                case PuestoVendedor _: Mas(j, E, "tienda"); return;
                case PuestoContratar _: Mas(j, E, "gente"); return;
                case Furgoneta f: if (f.Cajas > 0 && f.Estado == Furgoneta.Fase.Aparcada && j.PuedeCoger) Mas(j, E, "mano", IconoDe.Dibujo("caja", Tema.Hex(0xD9A25C))); return;
                case CajaMaterial cm: if (cm.Cantidad > 0 && j.PuedeCoger) Mas(j, E, "mano", IconoDe.Dibujo("caja", Tema.Hex(0xD9A25C))); return;
                case OrdenadorPizarra pc:
                    if (!pc.Colgado) return;
                    if (pc.TienePendrive) Trabajar(j, "llave", default, pc.Hecho);
                    else if (lleva && lleva == GestorPizarra.Pendrive) Mas(j, E, "meter", lleva);
                    else pide.Add((GestorPizarra.Pendrive, false));
                    return;
                case EstacionProceso p:
                    if (dentro)
                    {
                        if (p.manual && p.Acepta(dentro)) Trabajar(j, "llave", default, p.Hecho);
                        if (j.PuedeCoger) Mas(j, E, "mano", dentro);
                    }
                    else if (lleva && p.Acepta(lleva)) Mas(j, E, "meter", lleva);
                    else foreach (var x in p.procesos) if (x && x.estacion == p.tipo && x.entrada && x.salida) { pide.Add((x.entrada, false)); break; }
                    return;
                default:
                    if (dentro) { if (j.PuedeCoger) Mas(j, E, "mano", dentro); }
                    else if (lleva && e.Acepta(lleva)) Mas(j, E, "meter", lleva);
                    return;
            }
        }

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
                Tema.Placa(new Rect(W / 2 - an / 2, cy - 64, an, 128), Tema.ConAlfa(Tema.Panel, 0.94f), true);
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
            float x = W / 2 - (n * (lado + hueco) - hueco) / 2, y = H - (Logros.TiempoUltimo > 0 ? 444 : 336);
            for (int i = 0; i < PowerUps.Cantidad; i++)
            {
                float queda = pu.Restante((PowerUps.Tipo)i);
                if (queda <= 0) continue;
                bool apagado = queda < 5f && Mathf.Repeat(queda * 2f, 1f) < 0.4f;   // se está acabando
                GUI.color = new Color(1, 1, 1, apagado ? 0.35f : 1f);
                var r = new Rect(x, y, lado, lado);
                Tema.Marco(r, Tema.Panel, PowerUps.Colores[i]);
                GUI.DrawTexture(new Rect(r.x + 9, r.y + 3, lado - 18, lado - 18), PowerUps.Icono((PowerUps.Tipo)i));
                Tema.Barra(new Rect(r.x + 10, r.yMax - 14, lado - 20, 6), queda / (PowerUps.Duracion[i] * Progreso.DuraPoder), PowerUps.Colores[i]);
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
            Tema.Placa(new Rect(r.x - 8, r.y - 40, r.width + 16, r.height + 48), Tema.Panel);
            GUI.DrawTexture(r, img, ScaleMode.ScaleAndCrop, false);
            if (Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f) Tema.Caja(new Rect(r.x + 6, r.y - 25, 12, 12), Tema.Peligro, 6);
            Tema.Icono(new Rect(r.x + 28, r.y - 34, 30, 30), "furgoneta", Tema.Tinta);
            if (f.Estado == Furgoneta.Fase.Aparcada)
                for (int i = 0; i < Mathf.Min(f.Cajas, 14); i++) Tema.Icono(new Rect(r.x + 70 + i * 26, r.y - 30, 22, 22), "caja", Tema.Hex(0xD9A25C));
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
                var que = IconoDe.En(m.pos);
                if (!que.Hay) que = "senalar";
                float an = avisoSt.CalcSize(new GUIContent(m.quien)).x + 62;
                var r = new Rect(Mathf.Clamp(px - an / 2, 10, W - an - 10), c.y - 78, an, 44);
                Tema.Caja(new Rect(r.x + 18, r.y + 7, r.width - 18, 30), Tema.ConAlfa(Tema.Fondo, 0.85f * alfa), 6);
                Tema.Disco(new Vector2(r.x + 22, r.y + 22), 44, que, m.color, 3, alfa);
                GUI.Label(new Rect(r.x + 50, r.y + 7, an, 30), m.quien, avisoSt);
                GUI.color = antesC;
            }
        }


        /// <summary>Reloj, puntos, uptime, temperatura y lo que falta para la siguiente estrella.</summary>
        void EstadoTurno(GestorPartida gp, GestorAverias ga, float rx)
        {
            Tema.Placa(new Rect(rx - 10, 14, 340, 240), Tema.Panel);
            int seg = gp.EsInfinito ? Mathf.FloorToInt(gp.Aguantado) : Mathf.CeilToInt(gp.Restante);
            ChapasModificadores(rx + 340); SubtituloSonido(rx + 340);
            if (Red.Activa && Jugador.Local && Jugador.Local.red && Jugador.Local.red.IsSpawned && Jugador.Local.red.listo.Value) Jugador.Local.red.listo.Value = false;   // para la próxima sala
            // último minuto: el reloj late en rojo
            bool ultimo = gp.Jugando && gp.Restante < 60f;
            var cReloj = ultimo ? Color.Lerp(Tema.Peligro, Tema.Tinta, Mathf.PingPong(Time.unscaledTime * 2f, 1f) * 0.6f) : Tema.Tinta;
            Tema.Ranura(new Rect(rx, 24, 164, 58));
            Tema.Icono(new Rect(rx + 10, 38, 30, 30), "reloj", ultimo ? cReloj : Tema.Acento);
            relojSt.normal.textColor = cReloj;
            GUI.Label(new Rect(rx + 48, 24, 116, 58), $"{seg / 60}:{seg % 60:00}", relojSt);
            Etiq(new Rect(rx + 176, 24, 144, 22), "Puntos", derechaPeq);
            GUI.Label(new Rect(rx + 170, 44, 150, 36), gp.Puntos.ToString(), chapaSt);
            if (gp.Racha > 1)
            {
                Tema.Caja(new Rect(rx + 172, 27, 84, 20), Oro, 3);
                Etiq(new Rect(rx + 172, 27, 84, 20), $"racha x{gp.Racha}", oscuroSt);
            }
            Tema.Icono(new Rect(rx, 93, 24, 24), "pulso", Tema.Apagado);
            Etiq(new Rect(rx + 32, 90, 290, 32), $"Uptime  {gp.Uptime:0}%", normal);
            Barra(new Rect(rx, 121, 320, 12), gp.Uptime / 100f, gp.Uptime < 35 ? Tema.Peligro : gp.Uptime < 70 ? Tema.Acento : Tema.Ok);
            if (ga)
            {
                float t = ga.Temperatura;
                Tema.Icono(new Rect(rx, 144, 24, 24), "termometro", t > 35 ? Tema.Peligro : Tema.Apagado);
                Etiq(new Rect(rx + 32, 141, 290, 32), $"Temperatura  {t:0} °C" + (ga.ClimatizacionRota > 0 ? "  ¡clima averiado!" : ""), ga.ClimatizacionRota > 0 ? pequeno : normal);
                Barra(new Rect(rx, 172, 320, 10), Mathf.InverseLerp(18f, 45f, t), t > 35 ? Tema.Peligro : t > 28 ? Tema.Acento : Tema.Info);
            }

            // ---- lo que falta para la siguiente estrella ----
            if (gp.NivelActual)
            {
                var nv = gp.NivelActual;
                int llevas = gp.Puntos >= nv.estrella3 ? 3 : gp.Puntos >= nv.estrella2 ? 2 : gp.Puntos >= nv.estrella1 ? 1 : 0;
                int desde = llevas == 0 ? 0 : llevas == 1 ? nv.estrella1 : nv.estrella2, meta = llevas == 0 ? nv.estrella1 : llevas == 1 ? nv.estrella2 : nv.estrella3;
                Estrellas(new Rect(rx - 2, 195, 84, 28), llevas, normal, 28);
                Etiq(new Rect(rx + 96, 199, 230, 24), llevas == 3 ? "¡Tres estrellas!" : $"Faltan {meta - gp.Puntos} puntos", pequeno);
                Barra(new Rect(rx, 230, 320, 9), llevas == 3 ? 1f : Mathf.InverseLerp(desde, meta, gp.Puntos), Oro);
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
                Etiq(new Rect(x + 12, y + 6, an - 20, 32), $"Mejor racha: {gp.MejorSeguidas}", oroNormal);
                x += an;
            }
            for (int i = 0; i < n; i++)
            {
                var a = arreglado[i];
                Caja(new Rect(x, y, an - 8, al), Tema.Panel);
                if (a.Key.pieza) Tema.Pieza(new Rect(x + 5, y + 4, 36, 32), a.Key.pieza, a.Key.pieza.color); else Tema.Icono(new Rect(x + 11, y + 9, 22, 22), "llave", Tema.Acento);
                GUI.Label(new Rect(x + 48, y + 10, an - 92, 24), Idioma.T(a.Key.nombre), pequeno);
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
            lista.Sort((a, b) => a.IdPartida.CompareTo(b.IdPartida));   // en el mismo orden en todos los ordenadores
            if (lista.Count > 4) { ResumenGrupo(lista, W, H); return; }
            float ancho = Mathf.Min(300, (W - 680) / lista.Count), x0 = 640 + (W - 660 - ancho * lista.Count) / 2, y = H / 2 + 230;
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
                if (lista.Count < 2) continue;
                Cinta(new Rect(r.x, r.y + 112, r.width, 38), Premios.De(x, lista));
            }
        }

        /// <summary>Con cinco o seis no caben en una fila: van en dos, con su color y las cuentas con dibujos en vez de letras.</summary>
        void ResumenGrupo(System.Collections.Generic.List<Jugador> lista, float W, float H)
        {
            const int porFila = 3; const float al = 104, hueco = 8;
            float ancho = Mathf.Min(400, (W - 680) / porFila), y0 = H / 2 + 380 - 2 * al - hueco;
            for (int i = 0; i < lista.Count; i++)
            {
                var x = lista[i];
                int fila = i / porFila, en = Mathf.Min(porFila, lista.Count - fila * porFila);
                var r = new Rect(640 + (W - 660 - ancho * en) / 2 + (i % porFila) * ancho + 6, y0 + fila * (al + hueco), ancho - 12, al);
                Caja(r, Tema.Panel);
                CajaLisa(new Rect(r.x + 12, r.y + 10, 18, 18), ColorJugador.De(x));
                Etiq(new Rect(r.x + 38, r.y + 5, r.width - 48, 28), x.red ? x.red.NombreMostrado : $"Jugador {i + 1}", oroNormal);
                float paso = (r.width - 20) * 0.22f, px = r.x + 12;   // los metros, que son más largos, se quedan con el resto
                Cuenta(new Rect(px, r.y + 36, paso, 24), "llave", x.ReparacionesTotal.ToString());
                Cuenta(new Rect(px + paso, r.y + 36, paso, 24), "caja", x.PiezasTotal.ToString());
                Cuenta(new Rect(px + paso * 2, r.y + 36, paso, 24), "gota", x.TropiezosTotal.ToString());
                Cuenta(new Rect(px + paso * 3, r.y + 36, r.xMax - 6 - px - paso * 3, 24), "zapatilla", $"{x.MetrosTotal:0} m");
                Cinta(new Rect(r.x, r.yMax - 36, r.width, 36), Premios.De(x, lista));
            }
        }

        void Cuenta(Rect r, string dibujo, string cuanto)
        {
            Tema.Icono(new Rect(r.x, r.y + 2, 20, 20), dibujo, Tema.Apagado);
            Etiq(new Rect(r.x + 26, r.y + 1, r.width - 26, 24), cuanto, pequeno);
        }

        /// <summary>El premio, en una cinta dorada.</summary>
        void Cinta(Rect cinta, string premio)
        {
            Tema.Caja(cinta, Tema.Acento, 6);
            Tema.Icono(new Rect(cinta.x + 8, cinta.y + (cinta.height - 22) / 2, 22, 22), "trofeo", Tema.Hex(0x1B2A30));
            if (premioSt == null) premioSt = Tema.Texto(Tema.TPequeno, Tema.Hex(0x1B2A30), true, TextAnchor.MiddleLeft);
            Etiq(new Rect(cinta.x + 38, cinta.y, cinta.width - 44, cinta.height), premio, premioSt);
        }
        GUIStyle premioSt;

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
            if (px > W - 520 && (py < 350 || py > H - 450)) px = W - 520;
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
                var hacia = new Vector2(d.x, -d.y).normalized;   // la foto de lo que pide, por dentro de la flecha
                Tema.Disco(new Vector2(px, py) - hacia * 50f, 54, IconoDe.Averia(s), IconoDe.Urgencia(s), 3.5f);
            }
        }

        enum Pagina { Inicio, Turnos, Tienda, Taquilla, Opciones, Controles, Multijugador, Logros, Guia, Cine, Modos }
        Pagina pagina = Pagina.Inicio;
        bool opcionesEnPausa;
        GUIStyle boton, botonComprar, botonGrande, deslizTexto, botonPeq, botonPeqSel, casilla;

        void EstilosMenu()
        {
            if (boton != null) return;
            boton = Tema.Boton(22);
            botonGrande = Tema.Boton(30, true); botonComprar = Tema.Boton(22, true);
            deslizTexto = Tema.Texto(Tema.TNormal, Tema.Tinta, true, TextAnchor.MiddleLeft);
            botonPeq = Tema.Boton(16);
            botonPeqSel = Tema.Boton(16, true);
            // botones pequeños: sin saltos de línea y con poco margen (si no, "Very Low" salía como "y")
            foreach (var b in new[] { botonPeq, botonPeqSel }) { b.wordWrap = false; b.clipping = TextClipping.Clip; b.padding = new RectOffset(2, 2, 2, 6); b.fontSize = 15; }
            casilla = Tema.Boton(20); casilla.alignment = TextAnchor.MiddleLeft; casilla.padding = new RectOffset(18, 12, 4, 4);
        }

        /// <summary>Casilla de opciones que se ve marcada o no (con el estilo de etiqueta no se veía).</summary>
        bool Casilla(Rect r, bool valor, string texto)
        {
            bool cambia = Boton(r, "        " + texto, casilla);
            // interruptor a la izquierda: ámbar encendido, gris apagado
            var sw = new Rect(r.x + 16, r.y + r.height / 2 - 11, 40, 22);
            Tema.Caja(sw, valor ? Tema.Acento : Tema.Hex(0x0E2630), 11);
            Tema.Caja(new Rect(valor ? sw.xMax - 19 : sw.x + 3, sw.y + 3, 16, 16), valor ? Tema.TintaOscura : Tema.Apagado, 8);
            return cambia ? !valor : valor;
        }

        readonly System.Collections.Generic.Dictionary<GUIStyle, GUIStyle> conIcono = new System.Collections.Generic.Dictionary<GUIStyle, GUIStyle>();
        bool Boton(Rect r, string texto, GUIStyle s = null, string icono = null)
        {
            s = s ?? boton;
            if (icono != null)
            {
                if (!conIcono.TryGetValue(s, out var c))
                {
                    conIcono[s] = c = new GUIStyle(s) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
                    c.padding = new RectOffset(68, 12, s.padding.top, s.padding.bottom);
                }
                s = c;
            }
            // micro-respuesta: sube 2 px al pasar por encima y se hunde al pulsar
            var e = Event.current;
            bool encima = GUI.enabled && r.Contains(e.mousePosition), abajo = encima && Input.GetMouseButton(0);
            if (encima && !abajo) r.y -= 2f;
            bool pulsado = GUI.Button(r, Idioma.T(texto), s);
            if (icono != null)
            {
                float l = Mathf.Min(34, r.height * 0.56f);
                Tema.Icono(new Rect(r.x + 22, r.y + (r.height - l) / 2 - (abajo ? 0 : 2), l, l), icono, s.normal.textColor == Tema.TintaOscura ? Tema.TintaOscura : encima ? Color.white : Tema.Acento);
            }
            if (pulsado) GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger);
            return pulsado;
        }

        /// <summary>Fondo de los menús: la misma pared del taller (paneles, listón y zócalo) con el título sobre el friso.</summary>
        void Cabecera(float W, float H, string titulo, string icono)
        {
            Tema.Muro(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Hex(0x102832), 0.965f));
            Tema.Caja(new Rect(0, 0, W, 100), Tema.Hex(0x215473), 0);
            Tema.Caja(new Rect(0, 100, W, 9), Tema.Hex(0x0E2C3D), 0);
            Tema.Caja(new Rect(0, 109, W, 3), Tema.Crema, 0);
            Tema.Caja(new Rect(0, 112, W, 7), new Color(0, 0, 0, 0.28f), 0);   // sombra del listón
            Tema.Caja(new Rect(0, H - 16, W, 16), Tema.Hex(0x0A161C), 0);
            float m = Mathf.Max(40, W / 2 - 710);
            Tema.Etiqueta(new Rect(m, 19, 62, 62), "", etiquetaSt, Tema.Acento);
            Tema.Icono(new Rect(m + 12, 31, 38, 38), icono, Tema.TintaOscura);
            Etiq(new Rect(m + 84, 14, W - 2 * m - 460, 70), titulo, cabeceraSt);
            // a la derecha, lo que se lleva ganado
            var gp = GestorPartida.Instancia;
            if (!gp) return;
            int total = 0; foreach (var n in gp.niveles) total += Progreso.Estrellas(n.nombre);
            Chapita(new Rect(W - m - 190, 28, 190, 44), "moneda", $"{Progreso.Dinero} €");
            Chapita(new Rect(W - m - 370, 28, 166, 44), "estrella", $"{total} / {gp.niveles.Count * 3}");
        }

        void Chapita(Rect r, string icono, string texto)
        {
            Tema.Ranura(r);
            Tema.Icono(new Rect(r.x + 10, r.y + 8, r.height - 16, r.height - 16), icono, Tema.Acento);
            GUI.Label(new Rect(r.x + 44, r.y, r.width - 56, r.height), texto, chapitaSt);
        }

        void Menu(GestorPartida gp, float W, float H)
        {
            EstilosMenu();
            if (pagina == Pagina.Inicio)
            {
                // portada: la sala se ve a la derecha; el menú es un armario rack a la izquierda
                CajaLisa(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, 0.18f));
                Tema.Caja(new Rect(AnchoPortada, 0, 26, H), new Color(0, 0, 0, 0.25f), 0);
                Tema.Muro(new Rect(0, 0, AnchoPortada, H), Tema.Hex(0x173743));
                Tema.Carril(new Rect(0, 0, 40, H)); Tema.Carril(new Rect(AnchoPortada - 40, 0, 40, H));
            }
            switch (pagina)
            {
                case Pagina.Inicio: PaginaInicio(gp, W, H); break;
                case Pagina.Turnos: PaginaTurnos(gp, W, H); break;
                case Pagina.Tienda: PaginaTienda(W, H, () => pagina = Pagina.Inicio); break;
                case Pagina.Taquilla: PaginaTaquilla(W, H, () => pagina = Pagina.Inicio); break;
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
                case Pagina.Logros: PaginaLogros(W, H); break;
                case Pagina.Cine: PaginaCine(W, H); break;
                case Pagina.Modos: PaginaModos(gp, W, H, () => pagina = Pagina.Turnos); break;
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
            Cabecera(W, H, "MULTIJUGADOR", "gente");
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
            Tema.Icono(new Rect(x,349,26,26),"red",Tema.Acento);
            Etiq(new Rect(x+38,345,562,34),online ? "Invita a tus amigos con un código" : "Comparte tu IP con los demás",titulo);
            if (Boton(new Rect(x,399,600,58),online ? "Crear sala online" : "Crear partida local"))
            {
                Opciones.Nombre=campoNombre; Opciones.Guardar();
                if (online) _ = Red.ConectarRelay(true); else Red.CrearPartida();
            }
            Caja(new Rect(x-20,501,640,189),Tema.Panel);
            Tema.Icono(new Rect(x,514,26,26),"gente",Tema.Acento);
            Etiq(new Rect(x+38,510,562,34),"Unirse a una partida",titulo);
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
            VolverAEntrar(W,752);
            if (Boton(new Rect(W/2-160,826,320,60),"Volver")) { Red.UltimoError=null; pagina=Pagina.Inicio; }
        }

        /// <summary>Sala de espera de la partida en red: el anfitrión elige turno; los demás esperan.</summary>
        System.Collections.Generic.List<string> ips;
        float tIPs;

        void Sala(GestorPartida gp, float W, float H)
        {
            EstilosMenu();
            if (tiendaEnSala) { PaginaTienda(W, H, () => tiendaEnSala = false); return; }
            if (modosEnSala) { PaginaModos(gp, W, H, () => modosEnSala = false); return; }
            if (taquillaEnSala) { PaginaTaquilla(W, H, () => taquillaEnSala = false); return; }
            if (Red.EsCliente && !Red.Conectado)
            {
                Cabecera(W, H, "MULTIJUGADOR", "gente");
                Etiq(new Rect(0, 300, W, 80), "Conectando...", grande);
                Etiq(new Rect(0, 400, W, 40), Red.Online ? "Sala " + Red.CodigoSala : $"con {Opciones.UltimaIP}", centrado);
                if (Boton(new Rect(W / 2 - 160, 480, 320, 60), "Cancelar")) Red.Salir();
                return;
            }
            Cabecera(W, H, Red.EsServidor ? "TU PARTIDA" : "EN LA PARTIDA", "gente");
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
                CajaLisa(new Rect(x + 12, yy + 7, 20, 20), ColorJugador.De(jj));   // su color
                Etiq(new Rect(x + 40, yy, 545, 34), n, normal);
                if (jj.red.listo.Value) Tema.Icono(new Rect(x + 552, yy + 2, 28, 28), "hecho", Tema.Ok);
                Retardo(jj, new Rect(x + 590, yy, 110, 34));
                if (Red.EsServidor && jj != Jugador.Local && Boton(new Rect(x + 700, yy, 90, 32), Seguro("echar" + jj.red.OwnerClientId) ? "¿Seguro?" : "Echar", botonPeq) && Confirmar("echar" + jj.red.OwnerClientId)) Red.Echar(jj);
                yy += 40;
            }
            PanelPasivas(W / 2 + 424, 230, W);
            y += 70 + 40 * Red.MaxJugadores;
            if (Red.EsServidor)
            {
                int listos = Jugador.Todos.Count(q => q && q.red && q.red.listo.Value), otros = Jugador.Todos.Count(q => q && q.red && q != Jugador.Local);
                Etiq(new Rect(0, y, W, 34), otros > 0 ? $"Elige el turno. Listos: {listos} de {otros}" : "Elige el turno cuando estéis todos:", centrado);
                y += 46;
                // repartidos en la columna de 800: a la derecha empieza el panel de pasivas
                int nt = Mathf.Max(1, gp.niveles.Count);
                float at = Mathf.Min(260, (800f - 10 * (nt - 1)) / nt), bx = W / 2 - (nt * (at + 10) - 10) / 2;
                for (int i = 0; i < gp.niveles.Count; i++)
                    if (Boton(new Rect(bx + i * (at + 10), y, at, 64), gp.niveles[i].nombre)) gp.ElegirNivel(i);
                y += 74;
                if (Boton(new Rect(W / 2 - 400, y, 192, 48), "Tutorial", null, "ayuda")) gp.ElegirNivel(GestorPartida.IndiceTutorial);
                if (Boton(new Rect(W / 2 - 198, y, 192, 48), "Contrarreloj", null, "reloj")) gp.ElegirNivel(GestorPartida.IndiceContrarreloj);
                if (Boton(new Rect(W / 2 + 4, y, 192, 48), "Prop Hunt", null, "caja")) gp.ElegirNivel(GestorPartida.IndicePropHunt);
                if (Boton(new Rect(W / 2 + 206, y, 194, 48), "Más modos", null, "estrella")) modosEnSala = true;
                y += 60;
                // dificultad (la del anfitrión vale para todos)
                for (int d = 0; d < 3; d++)
                    if (Boton(new Rect(W / 2 - 310 + d * 210, y, 200, 46), "Dificultad: " + Dificultad.Nombres[d], (int)Dificultad.Elegida == d ? botonPeqSel : botonPeq))
                        { Dificultad.Elegida = (Dificultad.Nivel)d; Opciones.Guardar(); }
                y += 56;
                AjustesTurno(W / 2 - 400, y, 800);
                y += 56;
                if (Boton(new Rect(W / 2 - 400, y, 260, 60), "Taquilla", null, "persona")) taquillaEnSala = true;
                if (Boton(new Rect(W / 2 - 130, y, 260, 60), $"Tienda · {Progreso.Dinero} €", null, "tienda")) tiendaEnSala = true;
                if (Boton(new Rect(W / 2 + 140, y, 260, 60), "Cerrar la partida")) Red.Salir();
            }
            else
            {
                Etiq(new Rect(0, y, W, 40), "Esperando a que el anfitrión elija el turno...", centrado);
                var mio = Jugador.Local ? Jugador.Local.red : null;
                if (mio && Boton(new Rect(W / 2 - 160, y + 134, 320, 60), mio.listo.Value ? "Listo" : "Estoy listo", mio.listo.Value ? botonPeqSel : null, "hecho")) mio.listo.Value = !mio.listo.Value;
                if (Boton(new Rect(W / 2 - 400, y + 60, 260, 60), "Taquilla", null, "persona")) taquillaEnSala = true;
                if (Boton(new Rect(W / 2 - 130, y + 60, 260, 60), $"Tienda · {Progreso.Dinero} €", null, "tienda")) tiendaEnSala = true;
                if (Boton(new Rect(W / 2 + 140, y + 60, 260, 60), "Salir de la partida")) Red.Salir();
            }
        }

        const float AnchoPortada = 720;
        static readonly GUIContent tituloC = new GUIContent();
        void PaginaInicio(GestorPartida gp, float W, float H)
        {
            const float x = 76, ancho = AnchoPortada - 2 * x, medio = ancho / 2 - 7;
            // rótulo atornillado
            var rot = new Rect(x, 56, ancho, 232);
            Tema.Placa(rot, Tema.Hex(0x215473), true);
            // las letras, del tamaño que quepa en la placa (el título cambia con el idioma)
            tituloC.text = Idioma.T("INFORMÁTICO"); portadaSt.fontSize = 66;
            float sobra = portadaSt.CalcSize(tituloC).x / (ancho - 68);
            if (sobra > 1) portadaSt.fontSize = Mathf.FloorToInt(66 / sobra);
            Etiq(new Rect(x + 34, 74, ancho - 60, 84), "TALLER", portadaSt);
            Etiq(new Rect(x + 34, 146, ancho - 50, 84), "INFORMÁTICO", portadaSt);
            Tema.Caja(new Rect(x + 36, 240, ancho - 72, 3), Tema.Acento, 0);
            Etiq(new Rect(x + 36, 248, ancho - 72, 30), "Mantén viva la sala de servidores", subPortadaSt);
            float y = 312;
            if (!string.IsNullOrEmpty(Red.UltimoError)) { Etiq(new Rect(x, y - 16, ancho, 30), Red.UltimoError, errorSt); y += 22; }
            if (Boton(new Rect(x, y, ancho, 88), "Jugar", botonGrande, "jugar")) pagina = Pagina.Turnos; y += 100;
            if (Boton(new Rect(x, y, ancho, 64), "Multijugador", null, "gente")) { Red.UltimoError = null; pagina = Pagina.Multijugador; } y += 75;
            if (Boton(new Rect(x, y, ancho, 64), $"Taquilla · {Personajes.Nombres[Opciones.Personaje]}", null, "persona")) pagina = Pagina.Taquilla; y += 75;
            if (Boton(new Rect(x, y, medio, 64), $"Tienda · {Progreso.Dinero} €", null, "tienda")) pagina = Pagina.Tienda;
            if (Boton(new Rect(x + medio + 14, y, medio, 64), $"Logros {Logros.Conseguidos}/{Logros.Cantidad}", null, "trofeo")) pagina = Pagina.Logros; y += 75;
            if (Boton(new Rect(x, y, medio, 64), "Opciones", null, "ajustes")) pagina = Pagina.Opciones;
            if (Boton(new Rect(x + medio + 14, y, medio, 64), "Controles", null, "mando")) pagina = Pagina.Controles; y += 75;
            if (Boton(new Rect(x, y, medio, 64), "Guía de objetos", null, "libro")) pagina = Pagina.Guia;
            if (Boton(new Rect(x + medio + 14, y, medio, 64), "Cine", null, "jugar")) pagina = Pagina.Cine; y += 75;
            if (Boton(new Rect(x, y, ancho, 52), Seguro("salir") ? "¿Seguro? Pulsa otra vez" : "Salir", null, "salir") && Confirmar("salir")) gp.SalirDelJuego(); y += 63;
            int total = 0; foreach (var n in gp.niveles) total += Progreso.Estrellas(n.nombre);
            if (SobreDiario.Pendiente && Boton(new Rect(x, H - 176, ancho, 54), $"Abrir el sobre de hoy · +{SobreDiario.Premio} €", null, "moneda")) SobreDiario.Cobrar();
            var pie = new Rect(x, H - 112, ancho, 72);
            Tema.Placa(pie, Tema.Panel);
            Barra(new Rect(pie.x + 20, pie.y + 46, ancho - 40, 10), total / Mathf.Max(1f, gp.niveles.Count * 3f), Oro);
            Etiq(new Rect(pie.x + 20, pie.y + 12, 300, 28), $"★ {total} / {gp.niveles.Count * 3} estrellas", oroNormal);
        }

        Poster poster;
        string campoFps;

        /// <summary>Elegir personaje: una tarjeta con foto por cada uno; se pulsa la tarjeta entera.</summary>
        void PaginaPersonaje(float W, float H, System.Action volver)
        {
            EstilosMenu();
            Cabecera(W, H, "PERSONAJE", "persona");
            Etiq(new Rect(0, 146, W, 30), "En multijugador, las pasivas de cada personaje valen para todo el equipo. Dos iguales no suman: mejor uno de cada.", pequenoCentro);
            int n = Personajes.Cantidad, elegido = Opciones.Personaje;
            float sep = n > 4 ? 22 : 40, ancho = Mathf.Min(380, (W - 120 - (n - 1) * sep) / n), x0 = W / 2 - (n * ancho + (n - 1) * sep) / 2, y = 190;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + i * (ancho + sep), y, ancho, 600);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger); Personajes.Elegir(i); }
                bool encima = r.Contains(Event.current.mousePosition), sel = i == elegido;
                Tema.Placa(r, encima || sel ? Tema.PanelAlto : Tema.Panel, true);
                if (sel) GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Oro, 4, 7);
                else if (encima) Tema.Marco(r, Color.clear, Tema.Apagado);
                // el personaje en 3D andando y girando (si no se puede, su foto)
                Texture foto = Escaparate.Vista(i);
                if (!foto) foto = Personajes.Retrato(i);
                float hf = Mathf.Min(ancho - 52, 250), yt = r.y + 26 + hf;
                Tema.Ranura(new Rect(r.x + 26, r.y + 26, ancho - 52, hf));
                if (foto) GUI.DrawTexture(new Rect(r.x + 30, r.y + 30, ancho - 60, hf - 8), foto, ScaleMode.ScaleToFit);   // sin recortar
                Etiq(new Rect(r.x, yt + 8, ancho, 40), Personajes.Nombres[i], sel ? oroCentroTitulo : centrado);
                Etiq(new Rect(r.x + 20, yt + 48, ancho - 40, 62), Personajes.Descripciones[i], pequenoCentro);
                Etiq(new Rect(r.x + 20, yt + 116, ancho - 40, 82), Personajes.Pasivas[i][0], oroCentroPeq);
                Etiq(new Rect(r.x + 20, yt + 200, ancho - 40, 64), Personajes.Pasivas[i][1], oroCentroPeq);
                if (sel) Tema.Etiqueta(new Rect(r.x + ancho / 2 - 90, r.yMax - 52, 180, 36), Idioma.T("ELEGIDO"), etiquetaSt, Tema.Acento);
                else Etiq(new Rect(r.x, r.y + r.height - 50, ancho, 34), "Pulsa para elegir", pequenoCentro);
            }
            // color del jugador: cambia su ropa (shader), el aro del suelo, el nombre y el punto del minimapa
            int nc = ColorJugador.Colores.Length; float lado = 56, sepC = 14, cx = W / 2 - (nc * lado + (nc - 1) * sepC) / 2;
            Etiq(new Rect(0, y + 612, W, 30), $"Color: {ColorJugador.Nombres[Mathf.Clamp(Opciones.ColorJugador, 0, nc - 1)]}", centroNormal);
            for (int c = 0; c < nc; c++)
            {
                var rc = new Rect(cx + c * (lado + sepC), y + 646, lado, lado);
                Tema.Ranura(new Rect(rc.x - 4, rc.y - 4, rc.width + 8, rc.height + 8));
                Tema.Caja(rc, ColorJugador.Colores[c], 4);
                Tema.Caja(new Rect(rc.x, rc.y, rc.width, 3), new Color(1, 1, 1, 0.35f), 2);
                if (c == Opciones.ColorJugador) GUI.DrawTexture(new Rect(rc.x - 6, rc.y - 6, rc.width + 12, rc.height + 12), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Oro, 4, 7);
                if (GUI.Button(rc, GUIContent.none, GUIStyle.none))
                    ElegirColor(c);
            }
            if (Boton(new Rect(W / 2 - 160, y + 718, 320, 60), "Volver")) volver();
        }

        void PaginaTurnos(GestorPartida gp, float W, float H)
        {
            Cabecera(W, H, "ELIGE TURNO", "reloj");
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
            TarjetaTutorial(gp, new Rect(W / 2 - 400, 284, 800, 76));
            TarjetaContrarreloj(gp, new Rect(W / 2 - 400, 366, 800, 76));
            TarjetaPropHunt(gp, new Rect(W / 2 - 400, 448, 800, 76));
            float y = 530;
            for (int i = 0; i < gp.niveles.Count; i++)
            {
                var n = gp.niveles[i];
                var r = new Rect(W / 2 - 400, y, 800, 102);
                bool abierto = gp.Desbloqueado(i);
                // toda la tarjeta es un botón (con pantallas escaladas el ratón puede llegar algo desplazado)
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && abierto) { GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger); gp.ElegirNivel(i); }
                bool encima = abierto && r.Contains(Event.current.mousePosition);
                Tema.Placa(r, !abierto ? Tema.ConAlfa(Tema.Panel, 0.6f) : encima ? Tema.PanelAlto : Tema.Panel); if (encima) Tema.Marco(r, Color.clear, Tema.Acento);
                Tema.Ranura(new Rect(r.x + 14, r.y + 14, 60, r.height - 28));
                if (abierto) GUI.Label(new Rect(r.x + 14, r.y + 14, 60, r.height - 28), (i + 1).ToString(), numeroSt); else Tema.Icono(new Rect(r.x + 26, r.y + 35, 36, 36), "candado", Tema.Apagado);
                Etiq(new Rect(r.x + 90, r.y + 4, 340, 34), n.nombre, titulo);
                Etiq(new Rect(r.x + 90, r.y + 37, 340, 66), abierto ? n.descripcion : $"Consigue al menos 1 estrella en «{gp.niveles[i - 1].nombre}» para desbloquearlo", pequeno);
                Estrellas(new Rect(r.x + 430, r.y + 4, 150, 40), Progreso.Estrellas(n.nombre), titulo, 40);
                Tema.Icono(new Rect(r.x + 440, r.y + 46, 18, 18), "trofeo", Tema.Apagado);
                Etiq(new Rect(r.x + 464, r.y + 43, 130, 30), $"Récord {Progreso.Record(n.nombre)}", pequeno);
                Tema.Icono(new Rect(r.x + 440, r.y + 74, 18, 18), "reloj", Tema.Apagado);
                Etiq(new Rect(r.x + 464, r.y + 71, 130, 30), $"{n.duracion / 60:0} min", pequeno);
                GUI.Box(new Rect(r.x + 600, r.y + 14, 180, 78), Idioma.T(abierto ? "Jugar" : "Bloqueado"), encima ? botonGrande : boton);
                y += 107;
            }
            if (Boton(new Rect(W / 2 - 400, y + 6, 392, 60), "Más modos", null, "estrella")) pagina = Pagina.Modos;
            if (Boton(new Rect(W / 2 + 8, y + 6, 392, 60), "Volver")) pagina = Pagina.Inicio;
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

        float Deslizador(float y, float W, string nombre, float valor, float min, float max, string formato)
        {
            Etiq(new Rect(W / 2 - 380, y, 300, 40), nombre, deslizTexto);
            float v = Tema.Deslizador(new Rect(W / 2 - 60, y + 7, 340, 26), valor, min, max);
            Etiq(new Rect(W / 2 + 300, y, 120, 40), string.Format(formato, v), deslizTexto);
            return v;
        }

        static readonly (string nombre, string icono)[] Pestanas = { ("Juego", "mando"), ("Sonido", "nota"), ("Pantalla", "sistema"), ("Accesibilidad", "persona") };
        int pestana;

        void PaginaOpciones(float W, float H, System.Action volver)
        {
            EstilosMenu();
            Cabecera(W, H, "OPCIONES", "ajustes");
            for (int i = 0; i < Pestanas.Length; i++)
                if (Boton(new Rect(W / 2 - 440 + i * 222, 134, 214, 56), Pestanas[i].nombre, pestana == i ? botonPeqSel : botonPeq, Pestanas[i].icono)) { pestana = i; campoFps = null; }
            Tema.Placa(new Rect(W / 2 - 440, 202, 880, 600), Tema.Panel, true);
            float y = 232;
            if (pestana == 0)
            {
                Etiq(new Rect(W / 2 - 380, y, 300, 40), "Idioma", deslizTexto);
                for (int i = 0; i < Idioma.Codigos.Length; i++)
                    if (Boton(new Rect(W / 2 - 60 + i * 96, y, 92, 40), Idioma.NombresPropios[i], Idioma.Actual == i ? botonPeqSel : botonPeq)) { Idioma.Actual = i; }
                y += 58;
                Opciones.Sensibilidad = Deslizador(y, W, "Sensibilidad del ratón", Opciones.Sensibilidad, 0.2f, 3f, "{0:0.0}x"); y += 48;
                Opciones.CampoVision = Deslizador(y, W, "Campo de visión", Opciones.CampoVision, 55, 100, "{0:0}°"); y += 48;
                bool inv = Casilla(new Rect(W / 2 - 380, y, 310, 44), Opciones.InvertirY, "Invertir ratón vertical");
                if (inv != Opciones.InvertirY) Opciones.InvertirY = inv; y += 54;
                bool fijo = Casilla(new Rect(W / 2 - 380, y, 700, 44), Opciones.CorrerFijo, "Correr con una pulsación, sin mantener la tecla");
                if (fijo != Opciones.CorrerFijo) Opciones.CorrerFijo = fijo; y += 58;
                Etiq(new Rect(W / 2 - 380, y, 310, 40), "Segundo jugador aquí", deslizTexto);
                for (int i = 0; i < Opciones.NombresLocal.Length; i++)
                    if (Boton(new Rect(W / 2 - 60 + i * 164, y, 158, 40), Opciones.NombresLocal[i], Opciones.ModoLocal == i ? botonPeqSel : botonPeq)) Opciones.ModoLocal = i;
                y += 54;
            }
            else if (pestana == 1)
            {
                Opciones.VolumenGeneral = Deslizador(y, W, "Volumen general", Opciones.VolumenGeneral, 0, 1, "{0:P0}"); y += 48;
                Opciones.VolumenMusica = Deslizador(y, W, "Música", Opciones.VolumenMusica, 0, 1, "{0:P0}"); y += 48;
                Opciones.VolumenBailes = Deslizador(y, W, "Música de los bailes", Opciones.VolumenBailes, 0, 1, "{0:P0}"); y += 48;
                Opciones.VolumenEfectos = Deslizador(y, W, "Efectos", Opciones.VolumenEfectos, 0, 1, "{0:P0}"); y += 48;
                Opciones.VolumenAlarmas = Deslizador(y, W, "Alarmas y averías", Opciones.VolumenAlarmas, 0, 1, "{0:P0}"); y += 68;
                bool sub = Casilla(new Rect(W / 2 - 380, y, 700, 44), Opciones.Subtitulos, "Escribir en pantalla los sonidos importantes");
                if (sub != Opciones.Subtitulos) Opciones.Subtitulos = sub;
            }
            else if (pestana == 2)
            {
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
                    // barra de 20 a 240 (al final del todo: automático, los de la pantalla) y casilla para escribir el número
                    bool vs = Opciones.VSync;
                    int fpsAhora = Opciones.FpsMaximo;
                    GUI.enabled = !vs;
                    float inicial = fpsAhora <= 0 ? 250f : Mathf.Clamp(fpsAhora,20,250);
                    float v = Tema.Deslizador(new Rect(W / 2 - 60, y + 4, 250, 26), inicial, 20f, 250f);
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
                    Etiq(new Rect(W / 2 - 60, y + 34, 330, 22), vs ? "Con VSync manda la pantalla" : Opciones.FpsMaximo <= 0 ? "Automático (los de la pantalla)" : $"{Opciones.FpsMaximo} FPS", pequeno);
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
                y += 58;
                bool verFps = Casilla(new Rect(W / 2 - 380, y, 310, 44), Opciones.MostrarFps, "Contador de FPS");
                if (verFps != Opciones.MostrarFps) Opciones.MostrarFps = verFps;
                bool cuidar = Casilla(new Rect(W / 2 - 60, y, 480, 44), Opciones.CuidarGrafica, "No forzar la gráfica");
                if (cuidar != Opciones.CuidarGrafica) Opciones.CuidarGrafica = cuidar; y += 54;
                bool bat = Casilla(new Rect(W / 2 - 380, y, 700, 44), Opciones.AhorrarBateria, "Ahorrar batería con el portátil sin enchufar (30 FPS)");
                if (bat != Opciones.AhorrarBateria) Opciones.AhorrarBateria = bat; y += 54;
            }
            else
            {
                bool dal = Casilla(new Rect(W / 2 - 380, y, 700, 44), Opciones.Daltonico, "Colores para daltónicos");
                if (dal != Opciones.Daltonico) Opciones.Daltonico = dal;
                Etiq(new Rect(W / 2 - 340, y + 44, 400, 30), "Bien y mal pasan a ser azul y naranja", pequeno);
                foreach (var (col, k) in new[] { (Tema.Ok, 0), (Tema.Acento, 1), (Tema.Peligro, 2) }) Tema.Caja(new Rect(W / 2 + 120 + k * 60, y + 42, 50, 26), col, 5);
                y += 92;
                bool quieta = Casilla(new Rect(W / 2 - 380, y, 700, 44), Opciones.SinSacudidas, "Sin sacudidas ni destellos");
                if (quieta != Opciones.SinSacudidas) Opciones.SinSacudidas = quieta; y += 68;
                Opciones.TamHud = Deslizador(y, W, "Tamaño de los marcadores", Opciones.TamHud, 0.8f, 1.2f, "{0:P0}"); y += 48;
                Etiq(new Rect(W / 2 - 380, y, 700, 30), "Para tener más tiempo en las reparaciones: «Reparar», en la página de turnos", pequeno);
            }
            if (Boton(new Rect(W / 2 - 440, 826, 432, 60), Time.unscaledTime < copiadoHasta ? "Copiado" : "Copiar informe de errores", null, "papel")) { Informe.Copiar(); copiadoHasta = Time.unscaledTime + 2; }
            if (Boton(new Rect(W / 2 + 8, 826, 432, 60), "Volver")) { Opciones.Guardar(); volver(); }
        }

        /// <summary>Guía de objetos: una ficha por cosa, con su color de la partida, de dónde sale y para qué sirve.</summary>
        void PaginaGuia(float W, float H, System.Action volver)
        {
            EstilosMenu();
            Cabecera(W, H, guiaIconos ? "GUÍA DE ICONOS" : "GUÍA DE OBJETOS", "libro");
            guiaBusca = GUI.TextField(new Rect(W / 2 + 40, 34, 260, 44), guiaBusca, 24, campoSt); Etiq(new Rect(W / 2 - 80, 34, 110, 44), "Buscar", derechaPeq);
            bool Casa(string a, string b) => guiaBusca.Trim().Length == 0 || Llano(Idioma.T(a) + " " + Idioma.T(b)).Contains(Llano(guiaBusca.Trim()));
            var fichas = GuiaObjetos.Fichas.Where(q => Casa(q.nombre, q.texto)).ToArray(); var iconosG = GuiaObjetos.Iconos.Where(q => Casa(q.nombre, q.texto)).ToArray();
            int n = guiaIconos ? iconosG.Length : fichas.Length, filas = Mathf.Max(1, (n + 1) / 2);
            const float ancho = 720, sep = 8;
            float alto = Mathf.Min(82, (H - 144 - 92) / filas - sep);   // que los botones de abajo quepan siempre
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(W / 2 - ancho - 10 + (i / filas) * (ancho + 20), 144 + (i % filas) * (alto + sep), ancho, alto);
                Caja(r, Tema.Panel);
                var q = new Rect(r.x + 10, r.y + 8, 66, alto - 16);
                if (guiaIconos)
                {
                    var g = iconosG[i];
                    Tema.Ranura(q);
                    Tema.Icono(new Rect(q.x + 14, q.y + (q.height - 38) / 2, 38, 38), g.icono, g.color);
                    Etiq(new Rect(r.x + 90, r.y + 6, ancho - 106, 30), g.nombre, normal);
                    Etiq(new Rect(r.x + 90, r.y + 34, ancho - 106, 42), g.texto, pequeno);
                    continue;
                }
                Tema.Pieza(q, GuiaObjetos.DefDe(fichas[i]), GuiaObjetos.ColorDe(fichas[i]));
                Etiq(new Rect(r.x + 90, r.y + 6, ancho - 106, 30), fichas[i].nombre, normal);
                Etiq(new Rect(r.x + 90, r.y + 34, ancho - 106, 42), fichas[i].texto, pequeno);
            }
            if (n == 0) Etiq(new Rect(0, 160, W, 50), "No hay nada con ese nombre", centrado);
            float yb = 144 + filas * (alto + sep) + 12;
            if (Boton(new Rect(W / 2 - 330, yb, 320, 60), "Volver")) { guiaIconos = false; volver(); }
            if (Boton(new Rect(W / 2 + 10, yb, 320, 60), guiaIconos ? "Ver los objetos" : "Ver los iconos")) guiaIconos = !guiaIconos;
        }
        bool guiaIconos; string guiaBusca = "";
        /// <summary>Sin mayúsculas ni tildes, para buscar.</summary>
        static string Llano(string s)
        {
            var b = new System.Text.StringBuilder();
            foreach (char c in s.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD))
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) b.Append(c);
            return b.ToString();
        }

        void PaginaLogros(float W, float H)
        {
            EstilosMenu();
            Cabecera(W, H, "LOGROS", "trofeo");
            float y = 150; int mitad = (Logros.Cantidad + 1) / 2;
            for (int i = 0; i < Logros.Cantidad; i++)
            {
                bool si = Logros.Tiene((Logros.Id)i);
                var r = new Rect(i < mitad ? W / 2 - 710 : W / 2 + 10, y + (i % mitad) * 82, 700, 76);   // dos columnas: con 16 ya no cabían en una
                Tema.Placa(r, si ? Tema.PanelAlto : Tema.ConAlfa(Tema.Panel, 0.7f));
                Tema.Ranura(new Rect(r.x + 10, r.y + 8, 60, 60)); Tema.Icono(new Rect(r.x + 21, r.y + 19, 38, 38), si ? "trofeo" : "candado", si ? Oro : Tema.Linea);
                Etiq(new Rect(r.x + 86, r.y + 10, 600, 30), Logros.Nombres[i], si ? oroNormal : normal);
                Etiq(new Rect(r.x + 86, r.y + 42, 600, 30), si || i < 3 || i >= 12 ? Logros.Descripciones[i] : "???  (sigue jugando)", pequeno);
            }
            y += mitad * 82;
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
            Cabecera(W, H, "CONTROLES", "mando");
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
                Caja(new Rect(x0, y, 940, 42), i % 2 == 0 ? Tema.Panel : Tema.ConAlfa(Tema.Panel, 0.7f));
                Etiq(new Rect(x0 + 20, y + 6, 340, 34), Teclas.Nombres[i], normal);
                for (int jg = 0; jg < 2; jg++)
                {
                    bool esta = cambiandoJugador == jg && cambiandoAccion == a;
                    var r = new Rect(jg == 0 ? colA : colB, y + 3, ancho, 36);
                    string txt = esta ? "Pulsa una tecla…" : Teclas.Nombre(Teclas.Tecla(jg, a));
                    if (Boton(r, txt, esta ? botonPeqSel : botonPeq)) { cambiandoJugador = jg; cambiandoAccion = a; }
                }
                y += 45;
            }
            Etiq(new Rect(x0, y + 4, 940, 30), "Pulsa una casilla y luego la tecla nueva · clic derecho la deja vacía · Esc cancela · si la tecla ya se usaba, se intercambian", pequeno);
            Etiq(new Rect(x0, y + 30, 1300, 30), "Fijos: rueda del ratón acerca/aleja · clic izquierdo también repara · Esc o P pausa · mando: palanca, A coger, X reparar, B soltar, LB correr", pequeno);
            if (Boton(new Rect(W / 2 - 330, y + 70, 300, 60), "Restablecer")) { Teclas.Restablecer(); cambiandoJugador = -1; }
            if (Boton(new Rect(W / 2 + 30, y + 70, 300, 60), "Volver")) { cambiandoJugador = -1; volver(); }
        }

        void MenuPausa(GestorPartida gp, float W, float H)
        {
            EstilosMenu();
            CajaLisa(new Rect(0, 0, W, H), Tema.ConAlfa(Tema.Fondo, 0.62f));
            if (opcionesEnPausa) { PaginaOpciones(W, H, () => opcionesEnPausa = false); return; }
            if (pagina == Pagina.Controles) { PaginaControles(W, H, () => pagina = Pagina.Inicio); return; }
            if (pagina == Pagina.Guia) { PaginaGuia(W, H, () => pagina = Pagina.Inicio); return; }
            float x = W / 2 - 210, y = 296, alto = 74 * (Red.Activa ? Red.EsCliente ? 6 : 8 : 7) + 176;
            Tema.Placa(new Rect(x - 40, 170, 500, alto), Tema.Panel, true);
            Tema.Etiqueta(new Rect(x, 200, 420, 66), Idioma.T("PAUSA"), puntosFinSt, Tema.Crema);
            if (Red.Activa) { Etiq(new Rect(x - 30, 270, 480, 28), "En red el turno sigue corriendo para los demás", pequenoCentro); y += 10; }
            PanelPasivas(W / 2 + 284, 170, W);
            if (Red.Activa) ListaJugadores(W / 2 - 284 - 400, 170);
            if (Boton(new Rect(x, y, 420, 70), "Continuar", botonGrande, "jugar")) gp.Reanudar(); y += 84;
            if (!Red.EsCliente) { if (Boton(new Rect(x, y, 420, 62), Seguro("repetir") ? "¿Seguro? Pulsa otra vez" : "Reiniciar turno", null, "repetir") && Confirmar("repetir")) gp.Repetir(); y += 74; }
            if (Boton(new Rect(x, y, 420, 62), "Opciones", null, "ajustes")) opcionesEnPausa = true; y += 74;
            if (Boton(new Rect(x, y, 420, 62), "Controles", null, "mando")) pagina = Pagina.Controles; y += 74;
            if (Boton(new Rect(x, y, 420, 62), "Guía de objetos", null, "libro")) pagina = Pagina.Guia; y += 74;
            if (Red.Activa)
            {
                if (Red.EsServidor && Boton(new Rect(x, y, 420, 62), "Volver a la sala", null, "gente")) gp.Menu();
                if (Red.EsServidor) y += 74;
                if (Boton(new Rect(x, y, 420, 62), Red.EsServidor ? "Cerrar la partida" : "Salir de la partida", null, "red")) Red.Salir(); y += 74;
            }
            else { if (Boton(new Rect(x, y, 420, 62), "Menú principal", null, "casa")) gp.Menu(); y += 74; }
            if (Boton(new Rect(x, y, 420, 62), Seguro("salir") ? "¿Seguro? Pulsa otra vez" : "Salir del juego", null, "salir") && Confirmar("salir")) gp.SalirDelJuego();
            if (gp.NivelActual && !gp.EsTutorial && !gp.EsPropHunt && !gp.EsReparto) Etiq(new Rect(0, H - 70, W, 30), gp.EsInfinito ? $"{gp.NivelActual.nombre} · {gp.Puntos} puntos" : $"{gp.NivelActual.nombre} · {gp.Puntos} puntos · quedan {Mathf.CeilToInt(gp.Restante) / 60}:{Mathf.CeilToInt(gp.Restante) % 60:00}", centroNormal);
        }

        /// <summary>Ruleta de bailes: los que lleva cada uno, en círculo; se señala con el ratón (o con los números) y se suelta la B.</summary>
        void Ruleta(Jugador j, float W, float H)
        {
            EstilosMenu();
            var c = new Vector2(W / 2, H / 2);
            float radio = 340;   // hasta 12 bailes: así no se pisan las casillas
            var lleva = Bailes.Ruleta;
            Caja(new Rect(c.x - 120, c.y - 50, 240, 100), Tema.Panel);
            Etiq(new Rect(c.x - 120, c.y - 46, 240, 50), j.RuletaSeleccion > 0 && j.RuletaSeleccion <= lleva.Count ? Bailes.Nombres[lleva[j.RuletaSeleccion - 1] - 1] : "BAILES", centrado);
            Etiq(new Rect(c.x - 120, c.y + 4, 240, 40), "suelta B para bailar", pequenoCentro);
            for (int i = 1; i <= lleva.Count; i++)
            {
                float ang = (i - 1) * (360f / lleva.Count) * Mathf.Deg2Rad;
                var p = c + new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang)) * radio;
                var r = new Rect(p.x - 85, p.y - 38, 170, 76);
                bool sel = j.RuletaSeleccion == i;
                Tema.Marco(r, sel ? Tema.AcentoOscuro : Tema.Panel, sel ? Oro : Tema.Linea);
                Etiq(new Rect(r.x, r.y + 6, r.width, 40), Bailes.Nombres[lleva[i - 1] - 1], sel ? oroCentroTitulo : centrado);
                Etiq(new Rect(r.x, r.y + 44, r.width, 26), i.ToString(), pequenoCentro);
            }
        }
    }
}
