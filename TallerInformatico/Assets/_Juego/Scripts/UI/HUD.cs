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
        GUIStyle titulo, normal, pequeno, grande, centrado;
        // estilos derivados: se crean una sola vez (antes se creaban decenas en cada dibujado)
        GUIStyle ayudaSt, centroNormal, resbalaSt, derechaPeq, subtituloPeq, errorSt, portadaSt, subPortadaSt, oroNormal, oroCentro, oroTitulo, campoSt;
        Texture2D blanco;
        static readonly Color Oro = new Color(1f, 0.85f, 0.2f), EstrellaApagada = new Color(0.32f, 0.32f, 0.38f);

        void Start()
        {
            // al volver de una partida en red (o si no se ha podido entrar), abrir directamente Multijugador
            if (Red.AbrirMultijugador) { Red.AbrirMultijugador = false; pagina = Pagina.Multijugador; }
        }

        void Estilos()
        {
            if (titulo != null) return;
            blanco = Texture2D.whiteTexture;
            normal = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold };
            normal.normal.textColor = Color.white;
            titulo = new GUIStyle(normal) { fontSize = 26 };
            pequeno = new GUIStyle(normal) { fontSize = 15, fontStyle = FontStyle.Normal, wordWrap = true };
            grande = new GUIStyle(normal) { fontSize = 64, alignment = TextAnchor.MiddleCenter };
            centrado = new GUIStyle(titulo) { alignment = TextAnchor.MiddleCenter };
            ayudaSt = new GUIStyle(normal) { alignment = TextAnchor.UpperCenter, fontSize = 22 };
            centroNormal = new GUIStyle(normal) { alignment = TextAnchor.MiddleCenter };
            resbalaSt = new GUIStyle(centroNormal); resbalaSt.normal.textColor = new Color(0.5f, 0.8f, 1f);
            derechaPeq = new GUIStyle(pequeno) { alignment = TextAnchor.MiddleRight };
            subtituloPeq = new GUIStyle(pequeno) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
            errorSt = new GUIStyle(centroNormal); errorSt.normal.textColor = new Color(1f, 0.45f, 0.35f);
            portadaSt = new GUIStyle(grande) { fontSize = 84 };
            subPortadaSt = new GUIStyle(centrado); subPortadaSt.normal.textColor = new Color(0.5f, 0.8f, 1f);
            oroNormal = new GUIStyle(normal); oroNormal.normal.textColor = Oro;
            oroTitulo = new GUIStyle(titulo); oroTitulo.normal.textColor = Oro;
            oroCentro = new GUIStyle(oroNormal) { alignment = TextAnchor.MiddleCenter };
            campoSt = new GUIStyle(GUI.skin.textField) { fontSize = 24, alignment = TextAnchor.MiddleLeft };
        }

        /// <summary>Estrellas dibujadas una a una: las ganadas doradas y las que faltan en gris.</summary>
        void Estrellas(Rect r, int ganadas, GUIStyle s, float paso)
        {
            var old = GUI.contentColor;
            float x = r.x + (r.width - paso * 3) / 2;
            for (int i = 0; i < 3; i++)
            {
                GUI.contentColor = i < ganadas ? Oro : EstrellaApagada;
                GUI.Label(new Rect(x + i * paso, r.y, paso, r.height), "★", s);
            }
            GUI.contentColor = old;
        }

        void Caja(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, blanco); GUI.color = old; }

        void Barra(Rect r, float f, Color c)
        {
            Caja(r, new Color(0.15f, 0.15f, 0.15f));
            Caja(new Rect(r.x, r.y, r.width * Mathf.Clamp01(f), r.height), c);
        }

        void OnGUI()
        {
            Estilos();
            var gp = GestorPartida.Instancia;
            var ga = GestorAverias.Instancia;
            var gm = GestorMisiones.Instancia;
            float esc = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(esc, esc, 1));
            float W = Screen.width / esc, H = 1080f;

            if (gp && gp.Fase == GestorPartida.Estado.Menu) { if (Red.Activa) Sala(gp, W, H); else Menu(gp, W, H); return; }
            if (gp && gp.EnPausa) { MenuPausa(gp, W, H); return; }

            // ---- averías activas (arriba, de más urgente a menos) ----
            if (ga)
            {
                float x = 20;
                var rotos = ga.Rotos.OrderByDescending(s => s.EnLlamas).ThenByDescending(s => s.Estado == Servidor.EstadoServidor.Caido)
                    .ThenBy(s => s.Restante).Take(Mathf.Max(1, Mathf.FloorToInt((W - 380) / 200)));
                foreach (var s in rotos)
                {
                    bool caido = s.Estado == Servidor.EstadoServidor.Caido;
                    var r = new Rect(x, 20, 188, 104);
                    Caja(r, s.EnLlamas ? new Color(0.8f, 0.3f, 0f, 0.85f) : caido ? new Color(0.45f, 0f, 0f, 0.8f) : new Color(0, 0, 0, 0.65f));
                    GUI.Label(new Rect(r.x + 8, r.y + 4, 175, 26), s.nombreServidor, normal);
                    GUI.Label(new Rect(r.x + 8, r.y + 28, 175, 22), s.Averia.nombre, pequeno);
                    if (s.Averia.pieza)
                    {
                        Caja(new Rect(r.x + 8, r.y + 54, 22, 22), s.PiezaPuesta && !s.Averia.herramienta ? new Color(0.3f, 0.9f, 0.4f) : s.Averia.pieza.color);
                        GUI.Label(new Rect(r.x + 36, r.y + 55, 150, 22), s.PiezaPuesta && !s.Averia.herramienta ? "pieza puesta" : s.Averia.pieza.nombre, pequeno);
                    }
                    else GUI.Label(new Rect(r.x + 8, r.y + 55, 175, 22), "solo reparar", pequeno);
                    if (caido) GUI.Label(new Rect(r.x + 8, r.y + 78, 175, 24), s.EnLlamas ? "¡FUEGO!" : "¡CAÍDO!", normal);
                    else Barra(new Rect(r.x + 8, r.y + 86, 172, 9), s.FraccionRestante, Color.Lerp(Color.red, Color.green, s.FraccionRestante));
                    x += 198;
                }
            }

            // ---- estado de la sala (arriba a la derecha) ----
            if (gp)
            {
                float rx = W - 340;
                Caja(new Rect(rx - 10, 14, 340, 196), new Color(0, 0, 0, 0.55f));
                int seg = Mathf.CeilToInt(gp.Restante);
                GUI.Label(new Rect(rx, 20, 320, 36), $"Turno  {seg / 60}:{seg % 60:00}", titulo);
                GUI.Label(new Rect(rx, 56, 320, 36), $"Puntos  {gp.Puntos}", titulo);
                GUI.Label(new Rect(rx, 98, 320, 26), $"Uptime  {gp.Uptime:0}%", normal);
                Barra(new Rect(rx, 126, 300, 14), gp.Uptime / 100f, Color.Lerp(Color.red, new Color(0.2f, 0.9f, 0.4f), gp.Uptime / 100f));
                if (ga)
                {
                    float t = ga.Temperatura;
                    GUI.Label(new Rect(rx, 148, 320, 26), $"Temperatura  {t:0} °C" + (ga.ClimatizacionRota > 0 ? "  ¡clima averiado!" : ""), normal);
                    Barra(new Rect(rx, 176, 300, 10), Mathf.InverseLerp(18f, 45f, t), Color.Lerp(new Color(0.3f, 0.7f, 1f), Color.red, Mathf.InverseLerp(21f, 40f, t)));
                }

                // ---- misiones ----
                if (gm && gm.activas.Count > 0)
                {
                    float y = 224;
                    GUI.Label(new Rect(rx, y, 320, 28), "MISIONES", normal);
                    y += 30;
                    foreach (var m in gm.activas)
                    {
                        Caja(new Rect(rx - 10, y, 340, 92), new Color(0.1f, 0.12f, 0.25f, 0.75f));
                        GUI.Label(new Rect(rx, y + 4, 240, 26), m.def.titulo, normal);
                        GUI.Label(new Rect(rx + 240, y + 4, 80, 26), m.Texto, normal);
                        GUI.Label(new Rect(rx, y + 30, 320, 40), m.def.descripcion, pequeno);
                        Barra(new Rect(rx, y + 74, 300, 8), m.Fraccion, Color.Lerp(Color.red, new Color(0.4f, 0.7f, 1f), m.Fraccion));
                        y += 100;
                    }
                }

                if (gp.TiempoAviso > 0 && !string.IsNullOrEmpty(gp.MensajeAviso))
                {
                    Caja(new Rect(W / 2 - 330, 140, 660, 44), new Color(0, 0, 0, 0.55f));
                    GUI.Label(new Rect(0, 142, W, 40), gp.MensajeAviso, centrado);
                }

                if (gp.Fase == GestorPartida.Estado.CuentaAtras)
                    GUI.Label(new Rect(0, 0, W, H), Mathf.CeilToInt(gp.CuentaAtrasRestante).ToString(), grande);
                else if (gp.Fase == GestorPartida.Estado.Fin)
                {
                    Caja(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.65f));
                    GUI.Label(new Rect(0, H / 2 - 140, W, 80), gp.SalaCaida ? "¡La sala se ha caído!" : "¡Fin del turno!", grande);
                    int rep = ga ? ga.Reparados : 0, mis = gm ? gm.Completadas : 0;
                    GUI.Label(new Rect(0, H / 2 - 20, W, 50), $"{gp.Puntos} puntos", centrado);
                    GUI.Label(new Rect(0, H / 2 + 30, W, 50), $"{rep} averías reparadas  ·  {mis} misiones  ·  uptime {gp.Uptime:0}%", centrado);
                    if (gp.NivelActual)
                    {
                        Estrellas(new Rect(0, H / 2 - 230, W, 90), gp.EstrellasFinales, grande, 90);
                        GUI.Label(new Rect(0, H / 2 + 80, W, 40), (gp.EsRecord ? "¡NUEVO RÉCORD!  " : $"Récord: {Progreso.Record(gp.NivelActual.nombre)}  ") + $"· Dinero para la tienda: {Progreso.Dinero}", centrado);
                    }
                    EstilosMenu();
                    if (Red.EsCliente)
                        GUI.Label(new Rect(0, H / 2 + 150, W, 40), "Esperando a que el anfitrión elija qué hacer...", centrado);
                    else
                    {
                        if (Boton(new Rect(W / 2 - 330, H / 2 + 140, 300, 60), "Repetir turno (R)")) gp.Repetir();
                        if (Boton(new Rect(W / 2 + 30, H / 2 + 140, 300, 60), Red.Activa ? "Volver a la sala (M)" : "Menú principal (M)")) gp.Menu();
                    }
                }
            }

            // ---- punto de mira y lo que se puede hacer ----
            var j = Jugador.Local;
            if (j && j.primeraPersona && gp && gp.Jugando)
            {
                Caja(new Rect(W / 2 - 2, H / 2 - 12, 4, 24), new Color(1, 1, 1, 0.8f));
                Caja(new Rect(W / 2 - 12, H / 2 - 2, 24, 4), new Color(1, 1, 1, 0.8f));
            }
            if (j && gp && gp.Jugando)
            {
                string ayuda = Ayuda(j);
                if (!string.IsNullOrEmpty(ayuda))
                    GUI.Label(new Rect(0, H / 2 + 30, W, 60), ayuda, ayudaSt);
                if (j.ConCarrito)
                {
                    string c = "Carrito: ";
                    for (int i = 0; i < j.CapacidadCarrito; i++)
                        c += i < j.Carga.Count ? (i == j.Seleccion ? $"[{j.Carga[i].Def.nombre}] " : j.Carga[i].Def.nombre + " ") : "· ";
                    GUI.Label(new Rect(0, H - 120, W, 30), c + "  (Tab cambiar · G aparcar)", centroNormal);
                }
                else if (j.Lleva)
                {
                    string extra = j.Lleva.Usos >= 0 ? $"  (batería {j.Lleva.Usos})" : "";
                    GUI.Label(new Rect(0, H - 120, W, 30), "Llevas: " + j.Lleva.Def.nombre + extra + "   (Q soltar)", centroNormal);
                }
                if (j.Resbalando) GUI.Label(new Rect(0, H / 2 + 100, W, 30), "¡Resbala!", resbalaSt);
                var ge = GestorEnergia.Instancia;
                if (ge && ge.Apagon)
                {
                    Caja(new Rect(W / 2 - 220, 200, 440, 70), new Color(0.4f, 0f, 0f, 0.75f));
                    GUI.Label(new Rect(W / 2 - 210, 204, 420, 30), "APAGÓN: rearma el cuadro eléctrico", normal);
                    GUI.Label(new Rect(W / 2 - 210, 234, 200, 30), $"SAI {ge.CargaSAI:0}%", normal);
                    Barra(new Rect(W / 2 - 100, 242, 300, 14), ge.CargaSAI / 100f, Color.Lerp(Color.red, Color.yellow, ge.CargaSAI / 100f));
                }
            }

            GUI.Label(new Rect(20, H - 64, 1600, 60),
                "WASD andar · Mayús correr · Espacio saltar · E coger/dejar · Clic o F mantener: reparar · Q soltar · G carrito · Tab pieza · V cámara · Esc pausa",
                pequeno);
            if (Red.Activa)
                GUI.Label(new Rect(W - 420, H - 64, 400, 30), $"En red · {Jugador.Todos.Count} jugadores", derechaPeq);
        }

        enum Pagina { Inicio, Turnos, Tienda, Opciones, Controles, Multijugador }
        Pagina pagina = Pagina.Inicio;
        bool opcionesEnPausa;
        GUIStyle boton, botonGrande, deslizTexto, botonPeq, botonPeqSel, casilla;

        void EstilosMenu()
        {
            if (boton != null) return;
            boton = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold, wordWrap = true };
            botonGrande = new GUIStyle(boton) { fontSize = 30, fixedHeight = 0 };
            deslizTexto = new GUIStyle(normal) { alignment = TextAnchor.MiddleLeft };
            botonPeq = new GUIStyle(boton) { fontSize = 16 };
            botonPeqSel = new GUIStyle(botonPeq); botonPeqSel.normal.textColor = botonPeqSel.hover.textColor = Oro;
            casilla = new GUIStyle(boton) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16, 10, 4, 4) };
        }

        /// <summary>Casilla de opciones que se ve marcada o no (con el estilo de etiqueta no se veía).</summary>
        bool Casilla(Rect r, bool valor, string texto)
        {
            if (Boton(r, (valor ? "■  " : "□  ") + texto + (valor ? "   (sí)" : "   (no)"), casilla)) return !valor;
            return valor;
        }

        bool Boton(Rect r, string texto, GUIStyle s = null)
        {
            bool pulsado = GUI.Button(r, texto, s ?? boton);
            if (pulsado) GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger);
            return pulsado;
        }

        void Menu(GestorPartida gp, float W, float H)
        {
            EstilosMenu();
            Caja(new Rect(0, 0, W, H), new Color(0.02f, 0.03f, 0.06f, pagina == Pagina.Inicio ? 0.7f : 0.88f));
            switch (pagina)
            {
                case Pagina.Inicio: PaginaInicio(gp, W, H); break;
                case Pagina.Turnos: PaginaTurnos(gp, W, H); break;
                case Pagina.Tienda: PaginaTienda(W, H); break;
                case Pagina.Opciones: PaginaOpciones(W, H, () => pagina = Pagina.Inicio); break;
                case Pagina.Controles: PaginaControles(W, H, () => pagina = Pagina.Inicio); break;
                case Pagina.Multijugador: PaginaMultijugador(W, H); break;
            }
        }

        // ------------------------------------------------------------------ multijugador
        string campoNombre, campoIP;

        void PaginaMultijugador(float W, float H)
        {
            campoNombre ??= Opciones.Nombre;
            campoIP ??= Opciones.UltimaIP;
            var campo = campoSt;
            GUI.Label(new Rect(0, 80, W, 80), "MULTIJUGADOR", grande);
            GUI.Label(new Rect(0, 165, W, 40), $"En la misma red (wifi o cable), hasta {Red.MaxJugadores} jugadores. Gratis: no usa internet.", subtituloPeq);
            float x = W / 2 - 300, y = 240;
            GUI.Label(new Rect(x, y, 200, 44), "Tu nombre", deslizTexto);
            campoNombre = GUI.TextField(new Rect(x + 200, y, 400, 44), campoNombre, 24, campo); y += 80;

            Caja(new Rect(x - 20, y - 10, 640, 150), new Color(0.1f, 0.13f, 0.22f, 0.92f));
            GUI.Label(new Rect(x, y, 600, 34), "Crear partida (eres el anfitrión)", titulo);
            GUI.Label(new Rect(x, y + 36, 600, 30), "Los demás se unen con tu IP. Tu ordenador lleva la partida.", pequeno);
            if (Boton(new Rect(x, y + 74, 600, 56), "Crear partida")) { Opciones.Nombre = campoNombre; Opciones.Guardar(); Red.CrearPartida(); }
            y += 175;

            Caja(new Rect(x - 20, y - 10, 640, 150), new Color(0.1f, 0.13f, 0.22f, 0.92f));
            GUI.Label(new Rect(x, y, 600, 34), "Unirse a una partida", titulo);
            GUI.Label(new Rect(x, y + 40, 180, 34), "IP del anfitrión", deslizTexto);
            campoIP = GUI.TextField(new Rect(x + 180, y + 36, 420, 40), campoIP, 15, campo);
            if (Boton(new Rect(x, y + 84, 600, 56), "Unirse"))
            {
                Opciones.Nombre = campoNombre; Opciones.UltimaIP = campoIP; Opciones.Guardar();
                Red.Unirse(campoIP);
            }
            y += 180;
            if (!string.IsNullOrEmpty(Red.UltimoError))
                GUI.Label(new Rect(0, y, W, 34), Red.UltimoError, errorSt);
            if (Boton(new Rect(W / 2 - 160, y + 50, 320, 60), "Volver")) { Red.UltimoError = null; pagina = Pagina.Inicio; }
        }

        /// <summary>Sala de espera de la partida en red: el anfitrión elige turno; los demás esperan.</summary>
        System.Collections.Generic.List<string> ips;
        float tIPs;

        void Sala(GestorPartida gp, float W, float H)
        {
            EstilosMenu();
            Caja(new Rect(0, 0, W, H), new Color(0.02f, 0.03f, 0.06f, 0.85f));
            if (Red.EsCliente && !Red.Conectado)
            {
                GUI.Label(new Rect(0, 300, W, 80), "Conectando...", grande);
                GUI.Label(new Rect(0, 400, W, 40), $"con {Opciones.UltimaIP}", centrado);
                if (Boton(new Rect(W / 2 - 160, 480, 320, 60), "Cancelar")) Red.Salir();
                return;
            }
            GUI.Label(new Rect(0, 70, W, 80), Red.EsServidor ? "TU PARTIDA" : "EN LA PARTIDA", grande);
            if (Red.EsServidor)
            {
                if (ips == null || Time.unscaledTime > tIPs) { ips = Red.MisIPs(); tIPs = Time.unscaledTime + 3f; }
                if (ips.Count == 0) GUI.Label(new Rect(0, 160, W, 40), "No encuentro tu IP: ¿estás conectado a una red?", centrado);
                else
                {
                    GUI.Label(new Rect(0, 150, W, 40), "Los demás se unen con esta IP:  " + ips[0], centrado);
                    if (ips.Count > 1) GUI.Label(new Rect(0, 190, W, 28), "si no funciona, prueba con:  " + string.Join("   ·   ", ips.Skip(1).Take(3)), subtituloPeq);
                }
            }
            // jugadores
            float x = W / 2 - 400, y = 230;
            Caja(new Rect(x, y, 800, 50 + 40 * Red.MaxJugadores), new Color(0.1f, 0.13f, 0.22f, 0.92f));
            GUI.Label(new Rect(x + 20, y + 8, 760, 34), $"Jugadores ({Jugador.Todos.Count}/{Red.MaxJugadores})", titulo);
            float yy = y + 50;
            foreach (var jj in Jugador.Todos.Where(x2 => x2 && x2.red).OrderBy(x2 => x2.red.OwnerClientId))
            {
                string n = jj.red.NombreMostrado;
                if (jj.red.OwnerClientId == 0) n += "  (anfitrión)";
                if (jj == Jugador.Local) n += "  · tú";
                GUI.Label(new Rect(x + 40, yy, 720, 34), n, normal);
                yy += 40;
            }
            y += 70 + 40 * Red.MaxJugadores;
            if (Red.EsServidor)
            {
                GUI.Label(new Rect(0, y, W, 34), "Elige el turno cuando estéis todos:", centrado);
                y += 46;
                float bx = W / 2 - 400;
                for (int i = 0; i < gp.niveles.Count; i++)
                    if (Boton(new Rect(bx + i * 270, y, 260, 64), gp.niveles[i].nombre)) gp.ElegirNivel(i);
                y += 90;
                if (Boton(new Rect(W / 2 - 160, y, 320, 60), "Cerrar la partida")) Red.Salir();
            }
            else
            {
                GUI.Label(new Rect(0, y, W, 40), "Esperando a que el anfitrión elija el turno...", centrado);
                if (Boton(new Rect(W / 2 - 160, y + 60, 320, 60), "Salir de la partida")) Red.Salir();
            }
        }

        void PaginaInicio(GestorPartida gp, float W, float H)
        {
            GUI.Label(new Rect(0, 150, W, 100), "TALLER INFORMÁTICO", portadaSt);
            GUI.Label(new Rect(0, 255, W, 40), "Sala de servidores", subPortadaSt);
            float x = W / 2 - 200, y = 340;
            if (!string.IsNullOrEmpty(Red.UltimoError)) GUI.Label(new Rect(0, 295, W, 34), Red.UltimoError, errorSt);
            if (Boton(new Rect(x, y, 400, 74), "JUGAR", botonGrande)) pagina = Pagina.Turnos; y += 90;
            if (Boton(new Rect(x, y, 400, 60), "Multijugador (red local)")) { Red.UltimoError = null; pagina = Pagina.Multijugador; } y += 74;
            if (Boton(new Rect(x, y, 400, 60), $"Tienda  ({Progreso.Dinero} €)")) pagina = Pagina.Tienda; y += 74;
            if (Boton(new Rect(x, y, 400, 60), "Opciones")) pagina = Pagina.Opciones; y += 74;
            if (Boton(new Rect(x, y, 400, 60), "Controles")) pagina = Pagina.Controles; y += 74;
            if (Boton(new Rect(x, y, 400, 60), "Salir")) gp.SalirDelJuego();
            int total = 0; foreach (var n in gp.niveles) total += Progreso.Estrellas(n.nombre);
            GUI.Label(new Rect(0, H - 110, W, 30), $"Estrellas: {total} / {gp.niveles.Count * 3}", oroCentro);
        }

        void PaginaTurnos(GestorPartida gp, float W, float H)
        {
            GUI.Label(new Rect(0, 80, W, 80), "ELIGE TURNO", grande);
            float y = 200;
            for (int i = 0; i < gp.niveles.Count; i++)
            {
                var n = gp.niveles[i];
                var r = new Rect(W / 2 - 400, y, 800, 130);
                // toda la tarjeta es un botón (con pantallas escaladas el ratón puede llegar algo desplazado)
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Coger); gp.ElegirNivel(i); }
                bool encima = r.Contains(Event.current.mousePosition);
                Caja(r, encima ? new Color(0.16f, 0.2f, 0.34f, 0.95f) : new Color(0.1f, 0.13f, 0.22f, 0.92f));
                GUI.Label(new Rect(r.x + 20, r.y + 10, 400, 34), n.nombre, titulo);
                GUI.Label(new Rect(r.x + 20, r.y + 48, 400, 76), n.descripcion, pequeno);
                Estrellas(new Rect(r.x + 430, r.y + 6, 150, 40), Progreso.Estrellas(n.nombre), titulo, 40);
                GUI.Label(new Rect(r.x + 440, r.y + 52, 150, 30), $"Récord {Progreso.Record(n.nombre)}", pequeno);
                GUI.Label(new Rect(r.x + 440, r.y + 82, 150, 30), $"{n.duracion / 60:0} min", pequeno);
                GUI.Box(new Rect(r.x + 600, r.y + 20, 180, 90), "Jugar", encima ? botonGrande : boton);
                y += 145;
            }
            if (Boton(new Rect(W / 2 - 160, y + 10, 320, 60), "Volver")) pagina = Pagina.Inicio;
        }

        void PaginaTienda(float W, float H)
        {
            GUI.Label(new Rect(0, 80, W, 80), "TIENDA", grande);
            GUI.Label(new Rect(0, 170, W, 40), $"Dinero: {Progreso.Dinero} €   (los puntos de cada turno se suman aquí)", centrado);
            float y = 230;
            foreach (Progreso.Mejora m in System.Enum.GetValues(typeof(Progreso.Mejora)))
            {
                var r = new Rect(W / 2 - 400, y, 800, 84);
                Caja(r, new Color(0.1f, 0.13f, 0.22f, 0.92f));
                int nv = Progreso.Nivel(m);
                GUI.Label(new Rect(r.x + 20, r.y + 8, 420, 34), $"{m}  {new string('■', nv)}{new string('□', Progreso.NivelMaximo - nv)}", titulo);
                GUI.Label(new Rect(r.x + 20, r.y + 48, 460, 30), Progreso.Descripcion(m), pequeno);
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
            GUI.Label(new Rect(W / 2 - 380, y, 300, 40), nombre, deslizTexto);
            float v = GUI.HorizontalSlider(new Rect(W / 2 - 60, y + 14, 340, 30), valor, min, max);
            GUI.Label(new Rect(W / 2 + 300, y, 120, 40), string.Format(formato, v), deslizTexto);
            return v;
        }

        void PaginaOpciones(float W, float H, System.Action volver)
        {
            EstilosMenu();
            GUI.Label(new Rect(0, 80, W, 80), "OPCIONES", grande);
            float y = 200;
            Opciones.VolumenGeneral = Deslizador(y, W, "Volumen general", Opciones.VolumenGeneral, 0, 1, "{0:P0}"); y += 56;
            Opciones.VolumenMusica = Deslizador(y, W, "Música", Opciones.VolumenMusica, 0, 1, "{0:P0}"); y += 56;
            Opciones.VolumenEfectos = Deslizador(y, W, "Efectos", Opciones.VolumenEfectos, 0, 1, "{0:P0}"); y += 56;
            Opciones.Sensibilidad = Deslizador(y, W, "Sensibilidad del ratón", Opciones.Sensibilidad, 0.2f, 3f, "{0:0.0}x"); y += 56;
            Opciones.CampoVision = Deslizador(y, W, "Campo de visión", Opciones.CampoVision, 55, 100, "{0:0}°"); y += 64;
            bool inv = Casilla(new Rect(W / 2 - 380, y, 500, 44), Opciones.InvertirY, "Invertir ratón vertical");
            if (inv != Opciones.InvertirY) Opciones.InvertirY = inv; y += 54;
            bool comp = Casilla(new Rect(W / 2 - 380, y, 500, 44), Opciones.PantallaCompleta, "Pantalla completa");
            if (comp != Opciones.PantallaCompleta) Opciones.PantallaCompleta = comp; y += 60;
            GUI.Label(new Rect(W / 2 - 380, y, 300, 40), "Calidad gráfica", deslizTexto);
            var nombres = QualitySettings.names;
            for (int i = 0; i < nombres.Length; i++)
            {
                bool sel = Opciones.Calidad == i;
                var s = sel ? botonPeqSel : botonPeq;
                if (Boton(new Rect(W / 2 - 60 + i * 72, y, 68, 40), nombres[i].Length > 7 ? nombres[i].Substring(0, 7) : nombres[i], s)) Opciones.Calidad = i;
            }
            y += 70;
            if (Boton(new Rect(W / 2 - 160, y, 320, 60), "Volver")) { Opciones.Guardar(); volver(); }
        }

        void PaginaControles(float W, float H, System.Action volver)
        {
            EstilosMenu();
            GUI.Label(new Rect(0, 80, W, 80), "CONTROLES", grande);
            string[,] filas = {
                { "WASD", "Andar" }, { "Mayús", "Correr" }, { "Espacio", "Saltar" }, { "Ratón", "Mirar" },
                { "E", "Coger / dejar / meter pieza" }, { "Clic izq. o F (mantener)", "Reparar, fregar, atender..." },
                { "Q", "Soltar al suelo" }, { "G", "Aparcar el carrito" }, { "Tab", "Cambiar pieza del carrito" },
                { "V", "Primera / tercera persona" }, { "Esc o P", "Pausa" } };
            float y = 200;
            for (int i = 0; i < filas.GetLength(0); i++)
            {
                Caja(new Rect(W / 2 - 400, y, 800, 44), new Color(0.1f, 0.13f, 0.22f, i % 2 == 0 ? 0.9f : 0.7f));
                GUI.Label(new Rect(W / 2 - 380, y + 6, 330, 34), filas[i, 0], oroNormal);
                GUI.Label(new Rect(W / 2 - 40, y + 6, 430, 34), filas[i, 1], normal);
                y += 48;
            }
            if (Boton(new Rect(W / 2 - 160, y + 20, 320, 60), "Volver")) volver();
        }

        void MenuPausa(GestorPartida gp, float W, float H)
        {
            EstilosMenu();
            Caja(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.7f));
            if (opcionesEnPausa) { PaginaOpciones(W, H, () => opcionesEnPausa = false); return; }
            if (pagina == Pagina.Controles) { PaginaControles(W, H, () => pagina = Pagina.Inicio); return; }
            GUI.Label(new Rect(0, 200, W, 90), "PAUSA", grande);
            if (Red.Activa) GUI.Label(new Rect(0, 280, W, 34), "En red el turno sigue corriendo para los demás", subtituloPeq);
            float x = W / 2 - 200, y = 330;
            if (Boton(new Rect(x, y, 400, 70), "Continuar", botonGrande)) gp.Reanudar(); y += 86;
            if (!Red.EsCliente) { if (Boton(new Rect(x, y, 400, 60), "Reiniciar turno")) gp.Repetir(); y += 74; }
            if (Boton(new Rect(x, y, 400, 60), "Opciones")) opcionesEnPausa = true; y += 74;
            if (Boton(new Rect(x, y, 400, 60), "Controles")) pagina = Pagina.Controles; y += 74;
            if (Red.Activa)
            {
                if (Red.EsServidor && Boton(new Rect(x, y, 400, 60), "Volver a la sala")) gp.Menu();
                if (Red.EsServidor) y += 74;
                if (Boton(new Rect(x, y, 400, 60), Red.EsServidor ? "Cerrar la partida" : "Salir de la partida")) Red.Salir(); y += 74;
            }
            else { if (Boton(new Rect(x, y, 400, 60), "Menú principal")) gp.Menu(); y += 74; }
            if (Boton(new Rect(x, y, 400, 60), "Salir del juego")) gp.SalirDelJuego();
            if (gp.NivelActual) GUI.Label(new Rect(0, H - 120, W, 30), $"{gp.NivelActual.nombre} · {gp.Puntos} puntos · quedan {Mathf.CeilToInt(gp.Restante) / 60}:{Mathf.CeilToInt(gp.Restante) % 60:00}", centroNormal);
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
                    if (s.Averia.herramienta) return $"{s.nombreServidor}: {s.Averia.nombre}\n[Clic] reparar con {s.Averia.pieza.nombre} en la mano";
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
