using System.Threading.Tasks;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TallerInformatico
{
    /// <summary>
    /// Multijugador LAN o Unity Relay (hasta 6).
    /// Uno crea la partida (anfitrión) y los demás se unen con su IP local o código de sala.
    ///
    /// Cómo funciona: el anfitrión es el único que simula la partida (averías, tiempos, puntos, piezas...).
    /// Cada jugador mueve a su propio personaje (NetworkTransform) y le pide al anfitrión lo que quiere hacer
    /// (coger, meter una pieza, reparar...). El anfitrión manda unas 15 veces por segundo una "foto" con el estado
    /// de la sala y los demás la copian: equipos, piezas (dónde está cada una), charcos, carritos, misiones...
    /// De la foto solo viaja lo que ha cambiado desde la anterior (FotoCorta).
    /// Los avisos y los sonidos van aparte, como mensajes sueltos.
    /// </summary>
    public partial class Red : MonoBehaviour
    {
        public const ushort Puerto = 7777;
        public const int MaxJugadores = 6;
        const string MsgFoto = "Taller.Foto", MsgAviso = "Taller.Aviso", MsgSonido = "Taller.Sonido", MsgRecargar = "Taller.Recargar", MsgAula = "Taller.Aula", MsgLogro = "Taller.Logro", MsgMarca = "Taller.Marca";
        // la foto corta va aparte: quien la entiende lo dice al entrar, y a las versiones de antes se les sigue mandando la entera
        const string MsgCorta = "Taller.FotoCorta", MsgEntiendo = "Taller.EntiendoCorta";
        const float CadaFoto = 1f / 15f;
        const byte VersionFoto = 12;   // 12: potenciadores, camiones y garaje del reparto; 9: pasivas nuevas; 8: mejoras y cosméticos de cada jugador; 7: jefe final y piezas nuevas; 6: power-ups; 5: averías para dos y resumen del turno; 4: sucesos (hora punta, VIP, ciberataque); 3: dificultad, racha, novedades, papeles y pizarra

        public enum Accion : byte { Pulsar, SoltarSuelo, DejarCarrito, CambiarSeleccion, Vendedor, Contratar, Habilidad, Beber, Marcar, SaltarPaso, Disfraz, Quieto, Silbar, Cazar, Lanzar, Propina, Llave, Bocina, Estado, Garaje, Capsula, Loco, Golpazo, Embiste }
        enum TipoDinamico : byte { EnSuelo, Carrito, Charco, Cable, Cliente }

        public static Red Instancia { get; private set; }
        /// <summary>Prefab del jugador en red (lo pone GestorPartida).</summary>
        public static GameObject PrefabJugador;
        public static string UltimoError;
        /// <summary>Al volver al menú tras salir de una partida en red, abrir la página de Multijugador.</summary>
        public static bool AbrirMultijugador;
        /// <summary>Salimos nosotros a propósito (no es un error ni hay que recargar dos veces).</summary>
        static bool saliendoAPosta;
        const string MotivoLlena = "La partida está llena", MotivoVersion = "Tu versión del juego no coincide con la del anfitrión";

        static NetworkManager NM => NetworkManager.Singleton;
        /// <summary>¿Hay una partida en red en marcha (como anfitrión o como cliente)?</summary>
        public static bool Activa => NM && NM.IsListening;
        public static bool EsServidor => Activa && NM.IsServer;
        /// <summary>Unido a la partida de otro: aquí no se simula nada, solo se copia la foto.</summary>
        public static bool EsCliente => Activa && !NM.IsServer;
        public static bool Conectado => EsServidor || (EsCliente && NM.IsConnectedClient);
        /// <summary>¿Este proceso lleva la partida? (jugando solo o como anfitrión)</summary>
        public static bool Simula => !EsCliente;
        public static bool HayOtros => EsServidor && NM.ConnectedClientsIds.Count > 1;
        public static int NumJugadores => EsServidor ? NM.ConnectedClientsIds.Count : Jugador.Todos.Count;
        public static ulong MiId => Activa ? NM.LocalClientId : 0;

        /// <summary>Jugador cuya acción se está procesando (para mandarle a él sus avisos).</summary>
        public static Jugador Actor { get; private set; }

        /// <summary>Diario de lo que pasa en la red (para la prueba automática).</summary>
        public static readonly System.Text.StringBuilder Diario = new System.Text.StringBuilder();
        static void Anotar(string s) { Diario.AppendLine($"[{Time.realtimeSinceStartup:0.0}] {s}"); }

        // ---- índices de lo que hay en la escena (iguales en todos los ordenadores) ----
        static readonly List<Estacion> estaticas = new List<Estacion>();
        static readonly Dictionary<Estacion, int> indiceEstatica = new Dictionary<Estacion, int>();
        static readonly List<Npc> npcs = new List<Npc>();
        static readonly Dictionary<int, IdRed> dinamicos = new Dictionary<int, IdRed>();
        static readonly Dictionary<int, Objeto> objetos = new Dictionary<int, Objeto>();
        static int siguienteId = 1;

        float tFoto;
        readonly Dictionary<(ulong, string), float> ultimoAviso = new Dictionary<(ulong, string), float>();

        // ------------------------------------------------------------------ arrancar y parar
        // La LAN y el juego local nunca necesitan inicializar los servicios online.
        public static string CodigoSala { get; private set; }
        public static bool Online => !string.IsNullOrEmpty(CodigoSala);
        public static string EstadoRelay { get; private set; }
        static int intentoRelay;

        public static void CancelarRelay()
        {
            intentoRelay++;
            EstadoRelay = null;
        }

        public static async Task<bool> ConectarRelay(bool crear, string codigo = "")
        {
            if (EstadoRelay != null || Activa) return false;
            UltimoError = null;
            codigo = (codigo ?? "").Trim().ToUpperInvariant();
            if (!crear && (codigo.Length != 6 || !codigo.All(c => (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))))
            {
                UltimoError = "Introduce el código de 6 caracteres de la sala.";
                return false;
            }
            int intento = ++intentoRelay;
            var cierre = Application.exitCancellationToken;
            bool Cancelado() => intento != intentoRelay || cierre.IsCancellationRequested;
            try
            {
                EstadoRelay = "Conectando con Unity…";
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                if (Cancelado()) return false;
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                if (Cancelado()) return false;
                EstadoRelay = crear ? "Creando sala…" : "Buscando sala…";
                Unity.Networking.Transport.Relay.RelayServerData datos;
                if (crear)
                {
                    var plaza = await RelayService.Instance.CreateAllocationAsync(MaxJugadores - 1);
                    if (Cancelado()) return false;
                    codigo = await RelayService.Instance.GetJoinCodeAsync(plaza.AllocationId);
                    datos = AllocationUtils.ToRelayServerData(plaza, "dtls");
                }
                else
                {
                    var plaza = await RelayService.Instance.JoinAllocationAsync(codigo);
                    datos = AllocationUtils.ToRelayServerData(plaza, "dtls");
                }
                if (Cancelado() || Activa || !PrefabJugador) return false;
                Asegurar();
                saliendoAPosta = false;
                Indexar();
                NM.NetworkConfig.ConnectionData = Huella();
                NM.GetComponent<UnityTransport>().SetRelayServerData(datos);
                CodigoSala = codigo;
                if (!crear) Recordar(codigo, null);
                if (!(crear ? NM.StartHost() : NM.StartClient()))
                {
                    UltimoError = "No se pudo iniciar la conexión online.";
                    CodigoSala = null;
                    return false;
                }
                Registrar();
                QuitarJugadorSolo();
                return true;
            }
            catch (Exception ex)
            {
                if (Cancelado()) return false;
                CodigoSala = null;
                UltimoError = "No se pudo conectar. Comprueba internet e inténtalo de nuevo.";
                if (ex is RelayServiceException relay)
                {
                    switch (relay.Reason)
                    {
                        case RelayExceptionReason.JoinCodeNotFound:
                        case RelayExceptionReason.AllocationNotFound:
                        case RelayExceptionReason.EntityNotFound:
                            UltimoError = "Código incorrecto o sala cerrada."; break;
                        case RelayExceptionReason.Conflict:
                            UltimoError = "La sala está llena o ya no admite jugadores."; break;
                        default: UltimoError = "Relay no disponible (" + relay.Reason + ")."; break;
                    }
                }
                Debug.LogWarning("[Taller] " + EstadoRelay + " " + ex.GetType().Name + " " +
                    (ex is RequestFailedException fallo ? fallo.ErrorCode.ToString() : ""));
                return false;
            }
            finally { if (intento == intentoRelay) EstadoRelay = null; }
        }
        static void Asegurar()
        {
            if (Instancia) return;
            var go = new GameObject("Red");
            DontDestroyOnLoad(go);
            go.SetActive(false);   // así el NetworkManager arranca ya configurado
            var transporte = go.AddComponent<UnityTransport>();
            var nm = go.AddComponent<NetworkManager>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transporte,
                PlayerPrefab = PrefabJugador,
                ConnectionApproval = true,
                EnableSceneManagement = false,   // todos tienen ya la misma sala; las recargas las manda el anfitrión
                TickRate = 30,
            };
            if (PrefabJugador) nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = PrefabJugador });
            // si no hay nadie en esa IP, rendirse en unos 10 segundos (por defecto son 60)
            transporte.ConnectTimeoutMS = 1000;
            transporte.MaxConnectAttempts = 10;
            Instancia = go.AddComponent<Red>();
            go.SetActive(true);
            nm.ConnectionApprovalCallback = Aprobar;
            nm.OnClientStopped += AlPararCliente;
            nm.OnConnectionEvent += (m, e) => Anotar($"conexión: {e.EventType} cliente {e.ClientId}");
            nm.OnConnectionEvent += AlCambiarConexion;
            SceneManager.sceneLoaded += (e, m) => AlCargarEscena();
        }

        /// <summary>Crea la partida en este ordenador. 'soloLocal' = solo para pruebas en el mismo PC.</summary>
        public static bool CrearPartida(bool soloLocal = false)
        {
            UltimoError = null;
            if (!PrefabJugador) { UltimoError = "Falta el prefab del jugador en red"; return false; }
            Asegurar();
            if (Activa) return true;
            saliendoAPosta = false;
            Indexar();
            NM.NetworkConfig.ConnectionData = Huella();
            CodigoSala = null;
            NM.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", Puerto, soloLocal ? "127.0.0.1" : "0.0.0.0");
            if (!NM.StartHost()) { UltimoError = $"No se ha podido crear la partida (¿el puerto {Puerto} está ocupado?)"; return false; }
            Registrar();
            QuitarJugadorSolo();
            return true;
        }

        /// <summary>Se une a la partida del ordenador con esa IP (en la misma red).</summary>
        public static bool Unirse(string ip)
        {
            UltimoError = null;
            ip = (ip ?? "").Trim();
            if (!System.Net.IPAddress.TryParse(ip, out var dir) || dir.AddressFamily != AddressFamily.InterNetwork)
            { UltimoError = "Esa IP no es válida (ejemplo: 192.168.1.20)"; return false; }
            if (!PrefabJugador) { UltimoError = "Falta el prefab del jugador en red"; return false; }
            Asegurar();
            if (Activa) return true;
            saliendoAPosta = false;
            Indexar();
            NM.NetworkConfig.ConnectionData = Huella();
            CodigoSala = null;
            NM.GetComponent<UnityTransport>().SetConnectionData(ip, Puerto);
            if (!NM.StartClient()) { UltimoError = "No se ha podido conectar"; return false; }
            Recordar(null, ip);
            Registrar();
            QuitarJugadorSolo();
            return true;
        }

        /// <summary>Sale de la partida en red y vuelve al menú (en solitario).</summary>
        public static void Salir() => Salir(null);

        /// <summary>Sale de la partida; si hay motivo, se enseña en la página de Multijugador.</summary>
        static void Salir(string motivo)
        {
            if (!Activa) return;
            saliendoAPosta = true;
            UltimoError = motivo;
            AbrirMultijugador = EsCliente || motivo != null;
            NM.Shutdown();
            Progreso.Remoto = null;
            Instancia?.Invoke(nameof(VolverAlMenu), 0.1f);
        }

        /// <summary>Lo que tiene que coincidir entre el anfitrión y los demás para jugar juntos.</summary>
        static byte[] Huella() => System.Text.Encoding.UTF8.GetBytes($"{Application.version}|{VersionFoto}|{estaticas.Count}");

        /// <summary>Pasa a español los motivos de desconexión de Netcode (los nuestros ya lo están).</summary>
        static string Traducir(string motivo)
        {
            if (string.IsNullOrEmpty(motivo)) return "Se ha perdido la conexión con el anfitrión";
            if (motivo == MotivoEchado || motivo.StartsWith(MotivoLlena) || motivo.StartsWith(MotivoVersion)) return motivo;
            var m = motivo.ToLowerInvariant();
            if (m.Contains("host") && m.Contains("shut")) return "El anfitrión ha cerrado la partida";
            if (m.Contains("failed to connect") || m.Contains("timed out") || m.Contains("timeout") || m.Contains("unable to connect"))
                return "No hay ninguna partida en esa IP (o el cortafuegos la bloquea)";
            return "Se ha perdido la conexión con el anfitrión";
        }

        void VolverAlMenu() { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }

        static void Registrar()
        {
            var cm = NM.CustomMessagingManager;
            cortas.Clear(); entrando.Clear(); largoAntes = 0; pedirCortas = 0;
            cm.RegisterNamedMessageHandler(MsgFoto, (de, r) => { if (!NM.IsServer) { PedirCortas(); LeerFoto(r); } });
            cm.RegisterNamedMessageHandler(MsgCorta, (de, r) => { if (!NM.IsServer) LeerCorta(r); });
            cm.RegisterNamedMessageHandler(MsgEntiendo, (de, r) => { if (NM.IsServer) cortas[de] = false; });
            cm.RegisterNamedMessageHandler(MsgAviso, (de, r) => { r.ReadValueSafe(out string t); GestorPartida.Instancia?.AvisoLocal(t); });
            cm.RegisterNamedMessageHandler(MsgSonido, (de, r) =>
            {
                r.ReadValueSafe(out byte s); r.ReadValueSafe(out bool hay); r.ReadValueSafe(out Vector3 p);
                GestorSonido.Instancia?.TocarLocal((GestorSonido.Sonido)s, hay ? p : (Vector3?)null);
            });
            cm.RegisterNamedMessageHandler(MsgAula, (de, r) =>
            {
                r.ReadValueSafe(out byte tipo); r.ReadValueSafe(out float dur);
                GestorAula.Instancia?.EventoRemoto(tipo, dur);
            });
            cm.RegisterNamedMessageHandler(MsgLogro, (de, r) =>
            {
                r.ReadValueSafe(out byte id);
                Logros.Conseguir((Logros.Id)id);
            });
            cm.RegisterNamedMessageHandler(MsgMarca, (de, r) =>
            {
                r.ReadValueSafe(out int dueno); r.ReadValueSafe(out byte color); r.ReadValueSafe(out Vector3 p);
                r.ReadValueSafe(out string quien); r.ReadValueSafe(out string texto);
                if (!NM.IsServer) Marcas.Poner(dueno, quien, ColorJugador.Colores[Mathf.Clamp(color, 0, ColorJugador.Colores.Length - 1)], p, texto);
            });
            cm.RegisterNamedMessageHandler(MsgRecargar, (de, r) =>
            {
                Anotar("recibo: recargar la sala");
                if (!NM.IsServer) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
        }

        static void Aprobar(NetworkManager.ConnectionApprovalRequest pet, NetworkManager.ConnectionApprovalResponse res)
        {
            // los que acaban de pasar por aquí tardan un momento en constar como conectados: también cuentan
            entrando.RemoveAll(e => Time.frameCount - e.cuando > 5 || NM.ConnectedClientsIds.Contains(e.id));
            int n = NM.ConnectedClientsIds.Count + entrando.Count;
            bool llena = n >= MaxJugadores;
            bool otraVersion = pet.ClientNetworkId != NetworkManager.ServerClientId && !Huella().SequenceEqual(pet.Payload ?? new byte[0]);
            bool vale = !llena && !otraVersion;
            res.Approved = vale;
            res.CreatePlayerObject = vale;
            res.Reason = llena ? $"{MotivoLlena} (máximo {MaxJugadores})" : otraVersion ? $"{MotivoVersion} (aquí se juega a la {Application.version})" : null;
            res.Position = SitioLibre(n);
            res.Rotation = Quaternion.identity;
            res.Pending = false;
            if (vale && pet.ClientNetworkId != NetworkManager.ServerClientId) entrando.Add((pet.ClientNetworkId, Time.frameCount));
        }
        static readonly List<(ulong id, int cuando)> entrando = new List<(ulong, int)>();

        public static Vector3 PuntoSalida(int i) => new Vector3(-1.2f + 0.8f * (i % MaxJugadores), 0.05f, 0.6f);

        /// <summary>El primer sitio de salida donde no haya nadie, empezando por el que toca (si alguien se fue, puede estar cogido).</summary>
        static Vector3 SitioLibre(int n)
        {
            for (int i = 0; i < MaxJugadores; i++)
            {
                var p = PuntoSalida(n + i); bool libre = true;
                foreach (var j in Jugador.Todos) if (j && (j.transform.position - p).sqrMagnitude < 0.6f * 0.6f) { libre = false; break; }
                if (libre) return p;
            }
            return PuntoSalida(n);
        }

        /// <summary>Qué lugar ocupa entre los que juegan: el número de la red no sirve, porque crece cada vez que alguien sale y vuelve.</summary>
        static int Puesto(Jugador yo)
        {
            int n = 0;
            foreach (var j in Jugador.Todos) if (j && j.red && j.red.OwnerClientId < yo.red.OwnerClientId) n++;
            return n;
        }

        static void AlPararCliente(bool eraAnfitrion)
        {
            Progreso.Remoto = null;
            Anotar($"cliente parado (era anfitrión: {eraAnfitrion}, a posta: {saliendoAPosta}, motivo: {(NM ? NM.DisconnectReason : "-")})");
            bool eraOnline = Online; CodigoSala = null;
            if (eraAnfitrion) return;
            if (saliendoAPosta) { saliendoAPosta = false; return; }   // Salir() ya vuelve al menú
            // nos han echado, no había partida o se ha ido el anfitrión: a la página de Multijugador con el motivo
            UltimoError = eraOnline && (!NM || string.IsNullOrEmpty(NM.DisconnectReason)) ? "Se perdió la conexión con la sala." : Traducir(NM ? NM.DisconnectReason : null);
            AbrirMultijugador = true;
            if (Instancia) Instancia.Invoke(nameof(VolverAlMenu), 0.1f);
        }

        /// <summary>El anfitrión avisa a todos cuando alguien se va.</summary>
        static void AlCambiarConexion(NetworkManager nm, ConnectionEventData e)
        {
            if (e.EventType != ConnectionEvent.ClientDisconnected || !nm.IsServer || nm.ShutdownInProgress || e.ClientId == NetworkManager.ServerClientId) return;
            cortas.Remove(e.ClientId);
            var j = Jugador.Todos.FirstOrDefault(x => x && x.red && x.red.OwnerClientId == e.ClientId);
            string n = j ? j.red.NombreMostrado : $"Jugador {e.ClientId + 1}";
            GestorPartida.Instancia?.Aviso($"{n} ha salido de la partida");
        }

        static void QuitarJugadorSolo()
        {
            foreach (var j in FindObjectsByType<Jugador>())
                if (!j.GetComponent<JugadorRed>()) { j.gameObject.SetActive(false); Destroy(j.gameObject); }
            Jugador.Local = Jugador.Todos.FirstOrDefault(j => j.red && j.red.IsOwner);
        }

        static void AlCargarEscena()
        {
            Indexar();
            Anotar($"sala cargada (en red: {Activa}, jugadores: {Jugador.Todos.Count}, clientes: {(EsServidor ? NM.ConnectedClientsIds.Count : -1)})");
            if (!Activa) return;
            QuitarJugadorSolo();
            if (EsServidor) foreach (var j in Jugador.Todos.ToList()) j.Vaciar();   // turno nuevo: manos vacías
            var yo = Jugador.Local;
            if (yo) yo.Teletransportar(PuntoSalida(Puesto(yo)));
        }

        /// <summary>El anfitrión manda recargar la sala a todos (repetir turno o volver al menú de la partida).</summary>
        public static void Recargar()
        {
            Anotar($"recargar: hay otros = {HayOtros}");
            if (!HayOtros) return;
            using var w = new FastBufferWriter(8, Allocator.Temp);
            w.WriteValueSafe((byte)1);
            NM.CustomMessagingManager.SendNamedMessage(MsgRecargar, Clientes(), w);
        }

        static List<ulong> Clientes() => NM.ConnectedClientsIds.Where(id => id != NetworkManager.ServerClientId).ToList();

        /// <summary>
        /// IPs de este ordenador en la red local (para decírselas a los demás). Primero la de la red de verdad
        /// (la que tiene puerta de enlace: wifi o cable); al final las de VPN y máquinas virtuales.
        /// </summary>
        public static List<string> MisIPs()
        {
            var lista = new List<(string ip, int nota)>();
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    var props = ni.GetIPProperties();
                    bool puerta = props.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(System.Net.IPAddress.Any));
                    string desc = (ni.Description + " " + ni.Name).ToLowerInvariant();
                    bool virtual_ = desc.Contains("virtual") || desc.Contains("vmware") || desc.Contains("hyper-v") || desc.Contains("vethernet")
                                    || desc.Contains("tailscale") || desc.Contains("zerotier") || desc.Contains("hamachi") || desc.Contains("vpn") || desc.Contains("wsl");
                    foreach (var ua in props.UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork || System.Net.IPAddress.IsLoopback(ua.Address)) continue;
                        var b = ua.Address.GetAddressBytes();
                        bool cgnat = b[0] == 100 && b[1] >= 64 && b[1] <= 127;   // Tailscale y similares
                        bool privada = b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
                        int nota = (puerta ? 0 : 4) + (virtual_ || cgnat ? 2 : 0) + (privada ? 0 : 1);
                        lista.Add((ua.Address.ToString(), nota));
                    }
                }
            }
            catch (Exception) { }
            return lista.OrderBy(x => x.nota).Select(x => x.ip).Distinct().ToList();
        }

        // ------------------------------------------------------------------ avisos y sonidos
        /// <summary>Marca qué jugador está haciendo algo, para que sus avisos le lleguen solo a él.</summary>
        public static ContextoActor Como(Jugador j) => new ContextoActor(j);

        public readonly struct ContextoActor : IDisposable
        {
            readonly Jugador antes;
            public ContextoActor(Jugador j) { antes = Actor; Actor = j; }
            public void Dispose() { Actor = antes; }
        }

        /// <summary>Reparte un aviso. Devuelve true si ya se ha mandado a otro jugador (y no hay que enseñarlo aquí).</summary>
        public static bool Avisar(string texto)
        {
            if (!EsServidor) return false;
            if (Actor && Actor.red && !Actor.red.IsOwner)
            {
                Instancia.MandarAviso(Actor.red.OwnerClientId, texto);
                return true;
            }
            if (!Actor && HayOtros) foreach (var id in Clientes()) Instancia.MandarAviso(id, texto);
            return false;
        }

        /// <summary>Un aviso para todos, lo haya provocado quien lo haya provocado.</summary>
        public static void AvisarATodos(string texto)
        {
            GestorPartida.Instancia?.AvisoLocal(texto);
            if (HayOtros) foreach (var id in Clientes()) Instancia.MandarAviso(id, texto);
        }

        void MandarAviso(ulong id, string texto)
        {
            // el mismo aviso repetido cada fotograma (p. ej. "Necesitas la fregona") se manda como mucho dos veces por segundo
            var clave = (id, texto);
            if (ultimoAviso.TryGetValue(clave, out float t) && Time.unscaledTime - t < 0.5f) return;
            ultimoAviso[clave] = Time.unscaledTime;
            using var w = new FastBufferWriter(256, Allocator.Temp, 4096);
            w.WriteValueSafe(texto);
            NM.CustomMessagingManager.SendNamedMessage(MsgAviso, id, w);
        }

        public static void DifundirSonido(GestorSonido.Sonido s, Vector3? donde)
        {
            if (!HayOtros) return;
            using var w = new FastBufferWriter(32, Allocator.Temp);
            w.WriteValueSafe((byte)s); w.WriteValueSafe(donde.HasValue); w.WriteValueSafe(donde ?? Vector3.zero);
            NM.CustomMessagingManager.SendNamedMessage(MsgSonido, Clientes(), w, NetworkDelivery.Unreliable);
        }

        /// <summary>El anfitrión avisa a los demás de un evento del aula (1 examen, 2 alarma) para su cartel.</summary>
        public static void DifundirEventoAula(int tipo, float duracion)
        {
            if (!HayOtros) return;
            using var w = new FastBufferWriter(16, Allocator.Temp);
            w.WriteValueSafe((byte)tipo); w.WriteValueSafe(duracion);
            NM.CustomMessagingManager.SendNamedMessage(MsgAula, Clientes(), w, NetworkDelivery.Reliable);
        }

        /// <summary>La mejora más alta de la tienda entre los que juegan (solo lo sabe el anfitrión, que la manda en la foto).</summary>
        public static int MejoraDelEquipo(Progreso.Mejora m)
        {
            if (!EsServidor) return 0;
            int n = 0;
            foreach (var j in Jugador.Todos)
                if (j && j.red && j.red.IsSpawned) n = Mathf.Max(n, Progreso.DeJuntas(j.red.mejoras.Value, m));
            return n;
        }

        /// <summary>Logro para todos los de la partida, lo consiga quien lo consiga (un cliente se lo dice al anfitrión y este, a los demás).</summary>
        public static void DifundirLogro(Logros.Id id)
        {
            Logros.Conseguir(id);
            if (EsCliente)
            {
                var yo = Jugador.Local;
                if (yo && yo.red && yo.red.IsSpawned) yo.red.CompartirLogro(id);
                return;
            }
            if (!HayOtros) return;
            using var w = new FastBufferWriter(8, Allocator.Temp);
            w.WriteValueSafe((byte)id);
            NM.CustomMessagingManager.SendNamedMessage(MsgLogro, Clientes(), w, NetworkDelivery.Reliable);
        }

        /// <summary>El anfitrión enseña una marca ("¡aquí!") a los demás ordenadores.</summary>
        public static void DifundirMarca(int dueno, string quien, int color, Vector3 pos, string texto)
        {
            if (!HayOtros) return;
            using var w = new FastBufferWriter(256, Allocator.Temp, 4096);
            w.WriteValueSafe(dueno); w.WriteValueSafe((byte)Mathf.Max(0, color)); w.WriteValueSafe(pos); w.WriteValueSafe(quien); w.WriteValueSafe(texto);
            NM.CustomMessagingManager.SendNamedMessage(MsgMarca, Clientes(), w, NetworkDelivery.Reliable);
        }

        // ------------------------------------------------------------------ acciones de los jugadores
        /// <summary>Referencia a una estación que entienden todos: estática (índice + 1) o dinámica (-id). 0 = nada.</summary>
        public static int Ref(Estacion e)
        {
            if (!e) return 0;
            if (indiceEstatica.TryGetValue(e, out int i)) return i + 1;
            var id = e.GetComponent<IdRed>();
            return id && id.Id > 0 ? -id.Id : 0;
        }

        public static Estacion Resolver(int r)
        {
            if (r > 0) return r - 1 < estaticas.Count ? estaticas[r - 1] : null;
            if (r < 0 && dinamicos.TryGetValue(-r, out var id) && id) return id.GetComponent<Estacion>();
            return null;
        }

        /// <summary>El anfitrión hace lo que ha pedido un jugador remoto.</summary>
        public static void Ejecutar(Jugador j, Accion a, int objetivo)
        {
            if (!EsServidor || !j) return;
            using (Como(j))
            {
                switch (a)
                {
                    case Accion.Pulsar:
                        var e = Resolver(objetivo);
                        if (e && j.Alcanza(e, 2.5f)) { j.ForzarMirando(e); j.EjecutarPulsar(); }
                        else Anotar($"acción ignorada: {(e ? e.name : "nada")} queda lejos de {j.name}");
                        break;
                    case Accion.SoltarSuelo: j.EjecutarSoltarAlSuelo(); break;
                    case Accion.DejarCarrito: j.EjecutarDejarCarrito(); break;
                    case Accion.Lanzar: j.EjecutarLanzar(objetivo); break;
                    case Accion.CambiarSeleccion: j.EjecutarCambiarSeleccion(); break;
                    case Accion.Habilidad: j.EjecutarHabilidad(); break;
                    case Accion.Beber: j.EjecutarBeber(); break;
                    case Accion.Marcar: j.EjecutarMarcar(Resolver(objetivo)); break;
                    case Accion.Disfraz: case Accion.Quieto: case Accion.Silbar: case Accion.Cazar: if (PropHunt.Instancia) PropHunt.Instancia.Ejecutar(j, a, objetivo); break;
                    case Accion.Propina: case Accion.Llave: case Accion.Bocina: case Accion.Estado: case Accion.Garaje: case Accion.Capsula: case Accion.Loco: case Accion.Golpazo: case Accion.Embiste: if (Reparto.Instancia) Reparto.Instancia.Ejecutar(j, a, objetivo); break;
                    case Accion.SaltarPaso: if (Tutorial.Instancia) Tutorial.Instancia.Saltar(j); break;
                    case Accion.Vendedor:
                        var pv = PuestoVendedor.Instancia;
                        if (pv && j.Alcanza(pv, 3.5f)) pv.Encargar(j, objetivo);
                        break;
                    case Accion.Contratar:
                        var pc = PuestoContratar.Instancia;
                        if (pc && j.Alcanza(pc, 4.5f)) pc.Contratar(j, objetivo);
                        break;
                }
            }
        }

        // ------------------------------------------------------------------ índices
        static bool EsDinamica(Estacion e) => e is EnSuelo || e is Carrito || e is Charco || e is CableSuelo;

        static void Indexar()
        {
            estaticas.Clear(); indiceEstatica.Clear(); npcs.Clear();
            var lista = FindObjectsByType<Estacion>(FindObjectsInactive.Include)
                .Where(e => !EsDinamica(e) && !e.GetComponent<IdRed>() && e.gameObject.scene == SceneManager.GetActiveScene())
                .OrderBy(e => Mathf.RoundToInt(e.transform.position.x * 100))
                .ThenBy(e => Mathf.RoundToInt(e.transform.position.z * 100))
                .ThenBy(e => Mathf.RoundToInt(e.transform.position.y * 100))
                .ThenBy(e => e.name, StringComparer.Ordinal);
            foreach (var e in lista) { indiceEstatica[e] = estaticas.Count; estaticas.Add(e); }
            npcs.AddRange(FindObjectsByType<Npc>(FindObjectsInactive.Include).Where(n => !(n is Cliente)).OrderBy(n => n.name, StringComparer.Ordinal));
            foreach (var k in dinamicos.Where(p => !p.Value).Select(p => p.Key).ToList()) dinamicos.Remove(k);
            foreach (var k in objetos.Where(p => !p.Value).Select(p => p.Key).ToList()) objetos.Remove(k);
        }

        internal static void Baja(IdRed id)
        {
            if (id.EsObjeto) { if (objetos.TryGetValue(id.Id, out var o) && (!o || o.gameObject == id.gameObject)) objetos.Remove(id.Id); }
            else if (dinamicos.TryGetValue(id.Id, out var d) && (!d || d == id)) dinamicos.Remove(id.Id);
        }

        static int IdDe(Component c, bool esObjeto)
        {
            var id = c.GetComponent<IdRed>();
            if (!id) id = c.gameObject.AddComponent<IdRed>();
            if (id.Id == 0)
            {
                id.Id = siguienteId++;
                id.EsObjeto = esObjeto;
                if (esObjeto) objetos[id.Id] = (Objeto)c; else dinamicos[id.Id] = id;
            }
            return id.Id;
        }

        public static int IdObjeto(Objeto o) => o ? (EsServidor ? IdDe(o, true) : (o.GetComponent<IdRed>()?.Id ?? 0)) : 0;
        public static Objeto ObjetoPorId(int id) => id != 0 && objetos.TryGetValue(id, out var o) ? o : null;

        // ------------------------------------------------------------------ foto (anfitrión)
        void LateUpdate()
        {
            if (!HayOtros) return;
            tFoto -= Time.unscaledDeltaTime;
            if (tFoto > 0) return;
            tFoto = CadaFoto;
            using var w = new FastBufferWriter(8192, Allocator.Temp, 1 << 20);
            try { EscribirFoto(w); }
            catch (Exception ex) { Debug.LogException(ex); return; }
            MandarFoto(w);
        }

        /// <summary>Quién entiende la foto corta, y si ya tiene la anterior para montarla.</summary>
        static readonly Dictionary<ulong, bool> cortas = new Dictionary<ulong, bool>();
        static readonly List<ulong> deAntes = new List<ulong>(), sinBase = new List<ulong>(), alDia = new List<ulong>();
        static byte[] fotoAhora = new byte[16384], fotoAntes = new byte[16384], trozos;
        static int largoAntes;

        /// <summary>A cada uno la que entiende: entera, la primera de las cortas (también entera) o solo lo que ha cambiado.</summary>
        static void MandarFoto(FastBufferWriter w)
        {
            deAntes.Clear(); sinBase.Clear(); alDia.Clear();
            foreach (var id in NM.ConnectedClientsIds)
                if (id != NetworkManager.ServerClientId) (!cortas.TryGetValue(id, out bool tiene) ? deAntes : tiene ? alDia : sinBase).Add(id);
            if (deAntes.Count > 0) NM.CustomMessagingManager.SendNamedMessage(MsgFoto, deAntes, w, NetworkDelivery.ReliableFragmentedSequenced);
            if (sinBase.Count + alDia.Count == 0) return;

            int largo = w.Length;
            if (fotoAhora.Length < largo) fotoAhora = new byte[Mathf.NextPowerOfTwo(largo)];
            using (var r = new FastBufferReader(w, Allocator.Temp)) r.ReadBytesSafe(ref fotoAhora, largo);
            uint suma = FotoCorta.Suma(fotoAhora, largo);
            if (sinBase.Count > 0) MandarCorta(sinBase, false, largo, suma, fotoAhora, largo);
            if (alDia.Count > 0)
            {
                int cuantos = FotoCorta.Encoger(fotoAhora, largo, fotoAntes, largoAntes, ref trozos);   // antes de nombrar 'trozos': puede hacerlo crecer
                MandarCorta(alDia, true, largo, suma, trozos, cuantos);
            }
            foreach (var id in sinBase) cortas[id] = true;
            (fotoAhora, fotoAntes) = (fotoAntes, fotoAhora); largoAntes = largo;
        }

        static void MandarCorta(List<ulong> quienes, bool cambios, int largo, uint suma, byte[] datos, int cuantos)
        {
            using var w = new FastBufferWriter(cuantos + 16, Allocator.Temp);
            w.WriteValueSafe(cambios); w.WriteValueSafe(largo); w.WriteValueSafe(suma); w.WriteValueSafe(cuantos);
            w.WriteBytesSafe(datos, cuantos);
            NM.CustomMessagingManager.SendNamedMessage(MsgCorta, quienes, w, NetworkDelivery.ReliableFragmentedSequenced);
        }

        static float pedirCortas;
        /// <summary>Le dice al anfitrión que aquí se entienden las cortas (uno de una versión anterior no hace caso y sigue con las enteras).</summary>
        static void PedirCortas()
        {
            if (Time.unscaledTime < pedirCortas) return;
            pedirCortas = Time.unscaledTime + 3f;
            using var w = new FastBufferWriter(4, Allocator.Temp);
            w.WriteValueSafe((byte)1);
            NM.CustomMessagingManager.SendNamedMessage(MsgEntiendo, NetworkManager.ServerClientId, w);
        }

        static void LeerCorta(FastBufferReader r)
        {
            r.ReadValueSafe(out bool cambios); r.ReadValueSafe(out int largo); r.ReadValueSafe(out uint suma); r.ReadValueSafe(out int cuantos);
            if (largo <= 0 || largo > 1 << 20 || cuantos < 0 || cuantos > r.Length - r.Position) return;
            int hueco = Mathf.NextPowerOfTwo(Mathf.Max(largo, 1024));
            if (fotoAhora.Length < hueco) fotoAhora = new byte[hueco];
            bool bien;
            if (cambios)
            {
                if (trozos == null || trozos.Length < cuantos) trozos = new byte[Mathf.NextPowerOfTwo(Mathf.Max(cuantos, 1024))];
                r.ReadBytesSafe(ref trozos, cuantos);
                bien = FotoCorta.Estirar(trozos, cuantos, fotoAntes, largoAntes, fotoAhora, largo);
            }
            else { bien = cuantos == largo; if (bien) r.ReadBytesSafe(ref fotoAhora, largo); }
            if (!bien || FotoCorta.Suma(fotoAhora, largo) != suma)
            {
                // no cuadra con la anterior: se pide una entera y se empieza de nuevo
                if (largoAntes > 0) { Anotar("foto corta que no cuadra: pido una entera"); pedirCortas = 0; }
                largoAntes = 0; PedirCortas();
                return;
            }
            (fotoAhora, fotoAntes) = (fotoAntes, fotoAhora); largoAntes = largo;
            using var foto = new FastBufferReader(fotoAntes, Allocator.Temp, largo);
            LeerFoto(foto);
        }

        static void Bloque(FastBufferWriter w, Action<FastBufferWriter> escribir)
        {
            int inicio = w.Position;
            w.WriteValueSafe(0);
            escribir(w);
            int fin = w.Position;
            w.Seek(inicio);
            w.WriteValueSafe(fin - inicio - 4);
            w.Seek(fin);
        }

        // listas que se reutilizan en cada foto (15 por segundo) para no crear basura
        static readonly List<Component> bufDin = new List<Component>();
        static readonly List<Objeto> bufObj = new List<Objeto>();
        static readonly List<Jugador> bufJug = new List<Jugador>();
        static readonly Dictionary<Transform, (byte, long, string)> bufPadres = new Dictionary<Transform, (byte, long, string)>();

        static void EscribirFoto(FastBufferWriter w)
        {
            var gp = GestorPartida.Instancia;
            w.WriteValueSafe(VersionFoto);
            w.WriteValueSafe((ushort)estaticas.Count);
            gp.EscribirRed(w);
            foreach (Progreso.Mejora m in Enum.GetValues(typeof(Progreso.Mejora))) w.WriteValueSafe((byte)Progreso.Nivel(m));
            var ge = GestorEnergia.Instancia;
            w.WriteValueSafe(ge && ge.Apagon); w.WriteValueSafe(ge ? ge.CargaSAI : 100f);
            var gm = GestorMisiones.Instancia;
            w.WriteValueSafe((byte)(gm ? gm.activas.Count : 0));
            if (gm)
                foreach (var m in gm.activas)
                {
                    w.WriteValueSafe((short)gm.posibles.IndexOf(m.def)); w.WriteValueSafe(m.restante);
                    w.WriteValueSafe((short)m.progreso); w.WriteValueSafe(m.uptimeSeguido);
                }

            GestorSucesos.Instancia.EscribirRed(w);
            PowerUps.Instancia.EscribirRed(w);

            // 1) lo que aparece y desaparece: dónde está y qué es
            var dins = bufDin; dins.Clear();
            dins.AddRange(FindObjectsByType<EnSuelo>()); dins.AddRange(FindObjectsByType<Carrito>());
            dins.AddRange(FindObjectsByType<Charco>()); dins.AddRange(FindObjectsByType<CableSuelo>());
            dins.AddRange(FindObjectsByType<Cliente>());
            w.WriteValueSafe((ushort)dins.Count);
            foreach (var c in dins)
            {
                w.WriteValueSafe(IdDe(c, false));
                var t = c.transform;
                w.WriteValueSafe(t.position); w.WriteValueSafe(t.rotation);
                switch (c)
                {
                    case EnSuelo s:
                        w.WriteValueSafe((byte)TipoDinamico.EnSuelo);
                        w.WriteValueSafe((short)gp.IndiceObjeto(s.Contenido ? s.Contenido.Def : null));
                        break;
                    case Carrito _: w.WriteValueSafe((byte)TipoDinamico.Carrito); break;
                    case Charco _: w.WriteValueSafe((byte)TipoDinamico.Charco); break;
                    case CableSuelo _: w.WriteValueSafe((byte)TipoDinamico.Cable); break;
                    case Cliente cl: w.WriteValueSafe((byte)TipoDinamico.Cliente); w.WriteValueSafe(cl.Yendose); w.WriteValueSafe(cl.Contento); break;
                }
            }

            // 2) las piezas: qué son y de qué cuelgan (mano, mesa, carrito, suelo...)
            var objs = bufObj; objs.Clear();
            foreach (var o in FindObjectsByType<Objeto>()) if (o.enabled && o.Def) objs.Add(o);
            w.WriteValueSafe((ushort)objs.Count);
            var cache = bufPadres; cache.Clear();
            foreach (var o in objs)
            {
                w.WriteValueSafe(IdDe(o, true));
                w.WriteValueSafe((short)gp.IndiceObjeto(o.Def));
                w.WriteValueSafe((short)o.Usos);
                var padre = o.transform.parent;
                if (!padre || !cache.TryGetValue(padre, out var ref_)) { ref_ = Padre(padre); if (padre) cache[padre] = ref_; }
                w.WriteValueSafe(ref_.Item1); w.WriteValueSafe(ref_.Item2); w.WriteValueSafe(ref_.Item3);
                var t = o.transform;
                w.WriteValueSafe(ref_.Item1 == 0 ? t.position : t.localPosition);
                w.WriteValueSafe(ref_.Item1 == 0 ? t.rotation : t.localRotation);
                w.WriteValueSafe(t.localScale.x);
                var et = t.Find("Etiqueta");
                w.WriteValueSafe(!et || et.gameObject.activeSelf);
            }

            // 3) estado de las estaciones que aparecen y desaparecen
            int nEst = 0;
            foreach (var c in dins) if (c is Estacion) nEst++;
            w.WriteValueSafe((ushort)nEst);
            foreach (var c in dins) if (c is Estacion e) { w.WriteValueSafe(e.GetComponent<IdRed>().Id); Bloque(w, e.EscribirRed); }

            // 4) estado de las estaciones fijas (servidores, mesas, cuadro...)
            foreach (var e in estaticas) Bloque(w, x => { if (e) e.EscribirRed(x); });

            // 5) jefe y becario
            w.WriteValueSafe((byte)npcs.Count);
            foreach (var n in npcs)
            {
                bool act = n && n.gameObject.activeSelf;
                w.WriteValueSafe(act);
                w.WriteValueSafe(act ? n.transform.position : Vector3.zero); w.WriteValueSafe(act ? n.transform.rotation : Quaternion.identity);
            }

            // 6) jugadores: carrito y lo que llevan
            var js = bufJug; js.Clear();
            foreach (var j in Jugador.Todos) if (j && j.red && j.red.IsSpawned) js.Add(j);
            w.WriteValueSafe((byte)js.Count);
            foreach (var j in js)
            {
                w.WriteValueSafe(j.red.OwnerClientId);
                w.WriteValueSafe(j.ConCarrito); w.WriteValueSafe((byte)j.Seleccion); w.WriteValueSafe(j.Trabajando); w.WriteValueSafe(j.Aturdido > 0);
                w.WriteValueSafe(IdObjeto(j.EnMano));
                w.WriteValueSafe((byte)j.Carga.Count);
                foreach (var o in j.Carga) w.WriteValueSafe(IdObjeto(o));
            }
        }

        /// <summary>De qué cuelga un objeto, de forma que lo entiendan los demás: (tipo, id, ruta del hijo).</summary>
        static (byte, long, string) Padre(Transform t)
        {
            for (var cur = t; cur; cur = cur.parent)
            {
                var jr = cur.GetComponent<JugadorRed>();
                if (jr) return (3, (long)jr.OwnerClientId, Ruta(cur, t));
                var id = cur.GetComponent<IdRed>();
                if (id && !id.EsObjeto && id.Id > 0) return (2, id.Id, Ruta(cur, t));
                var e = cur.GetComponent<Estacion>();
                if (e && indiceEstatica.TryGetValue(e, out int i)) return (1, i, Ruta(cur, t));
            }
            return (0, 0, "");
        }

        static string Ruta(Transform raiz, Transform t)
        {
            if (t == raiz) return "";
            var partes = new List<string>();
            for (var cur = t; cur && cur != raiz; cur = cur.parent) partes.Add(cur.name);
            partes.Reverse();
            return string.Join("/", partes);
        }

        // ------------------------------------------------------------------ foto (los demás)
        static readonly HashSet<int> vistos = new HashSet<int>();
        static bool avisadoDesfase;

        static void LeerFoto(FastBufferReader r)
        {
            var gp = GestorPartida.Instancia;
            if (!gp) return;
            r.ReadValueSafe(out byte version);
            r.ReadValueSafe(out ushort numEstaticas);
            if (version != VersionFoto || numEstaticas != estaticas.Count)
            {
                if (!avisadoDesfase) Debug.LogWarning($"[Red] La sala del anfitrión no coincide con esta ({numEstaticas} estaciones allí, {estaticas.Count} aquí). ¿Versiones distintas del juego?");
                avisadoDesfase = true;
                Salir(MotivoVersion);   // mejor salir con un mensaje claro que quedarse congelado
                return;
            }
            gp.LeerRed(r);
            var mejoras = new int[Enum.GetValues(typeof(Progreso.Mejora)).Length];
            for (int i = 0; i < mejoras.Length; i++) { r.ReadValueSafe(out byte b); mejoras[i] = b; }
            Progreso.Remoto = mejoras;
            r.ReadValueSafe(out bool apagon); r.ReadValueSafe(out float carga);
            GestorEnergia.Instancia?.AplicarRed(apagon, carga);
            r.ReadValueSafe(out byte nm);
            var gm = GestorMisiones.Instancia;
            gm?.activas.Clear();
            for (int i = 0; i < nm; i++)
            {
                r.ReadValueSafe(out short def); r.ReadValueSafe(out float rest); r.ReadValueSafe(out short prog); r.ReadValueSafe(out float up);
                if (gm && def >= 0 && def < gm.posibles.Count)
                    gm.activas.Add(new GestorMisiones.Mision { def = gm.posibles[def], restante = rest, progreso = prog, uptimeSeguido = up });
            }

            GestorSucesos.Instancia.LeerRed(r);
            PowerUps.Instancia.LeerRed(r);

            // 1) dinámicos
            vistos.Clear();
            r.ReadValueSafe(out ushort nd);
            for (int i = 0; i < nd; i++)
            {
                r.ReadValueSafe(out int id); r.ReadValueSafe(out Vector3 pos); r.ReadValueSafe(out Quaternion rot); r.ReadValueSafe(out byte tipo);
                short def = -1; bool yendose = false, contento = false;
                if (tipo == (byte)TipoDinamico.EnSuelo) r.ReadValueSafe(out def);
                if (tipo == (byte)TipoDinamico.Cliente) { r.ReadValueSafe(out yendose); r.ReadValueSafe(out contento); }
                vistos.Add(id);
                if (!dinamicos.TryGetValue(id, out var d) || !d)
                {
                    d = CrearDinamico((TipoDinamico)tipo, gp.ObjetoPorIndice(def), pos, rot);
                    if (!d) continue;
                    d.Id = id;
                    dinamicos[id] = d;
                }
                if (tipo == (byte)TipoDinamico.Cliente)
                {
                    var seg = d.GetComponent<SeguirRed>();
                    seg.Objetivo(pos, rot);
                    var cl = d.GetComponent<Cliente>();
                    if (yendose && !cl.Yendose) cl.IrseVisual(contento);
                }
                else d.transform.SetPositionAndRotation(pos, rot);
            }
            foreach (var k in dinamicos.Keys.Where(k => !vistos.Contains(k)).ToList())
            {
                var d = dinamicos[k];
                dinamicos.Remove(k);
                if (d) { d.gameObject.SetActive(false); Destroy(d.gameObject); }
            }

            // 2) objetos
            vistos.Clear();
            var yo = Jugador.Local;
            r.ReadValueSafe(out ushort no);
            for (int i = 0; i < no; i++)
            {
                r.ReadValueSafe(out int id); r.ReadValueSafe(out short def); r.ReadValueSafe(out short usos);
                r.ReadValueSafe(out byte tipoPadre); r.ReadValueSafe(out long idPadre); r.ReadValueSafe(out string ruta);
                r.ReadValueSafe(out Vector3 p); r.ReadValueSafe(out Quaternion q); r.ReadValueSafe(out float esc); r.ReadValueSafe(out bool etiqueta);
                var od = gp.ObjetoPorIndice(def);
                if (!od) continue;
                vistos.Add(id);
                if (!objetos.TryGetValue(id, out var o) || !o || o.Def != od)
                {
                    if (o) Destroy(o.gameObject);
                    o = Objeto.Crear(od, p);
                    var idr = o.gameObject.AddComponent<IdRed>();
                    idr.Id = id; idr.EsObjeto = true;
                    objetos[id] = o;
                }
                o.Usos = usos;
                var padre = BuscarPadre(tipoPadre, idPadre, ruta);
                if (tipoPadre != 0 && !padre) continue;   // aún no ha llegado su dueño
                if (o.transform.parent != padre)
                {
                    o.transform.SetParent(padre, false);
                    bool mio = yo && padre && padre.IsChildOf(yo.transform);
                    foreach (var rr in o.GetComponentsInChildren<Renderer>(true))
                        rr.shadowCastingMode = mio ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                }
                if (padre) { o.transform.localPosition = p; o.transform.localRotation = q; }
                else o.transform.SetPositionAndRotation(p, q);
                o.transform.localScale = Vector3.one * esc;
                var et = o.transform.Find("Etiqueta");
                if (et && et.gameObject.activeSelf != etiqueta) et.gameObject.SetActive(etiqueta);
            }
            foreach (var k in objetos.Keys.Where(k => !vistos.Contains(k)).ToList())
            {
                var o = objetos[k];
                objetos.Remove(k);
                if (o) { o.gameObject.SetActive(false); Destroy(o.gameObject); }
            }

            // 3) estado de los dinámicos
            r.ReadValueSafe(out ushort ne);
            for (int i = 0; i < ne; i++)
            {
                r.ReadValueSafe(out int id);
                var e = dinamicos.TryGetValue(id, out var d) && d ? d.GetComponent<Estacion>() : null;
                LeerBloque(r, e);
            }

            // 4) estaciones fijas
            foreach (var e in estaticas) LeerBloque(r, e);

            // 5) jefe y becario
            r.ReadValueSafe(out byte nn);
            for (int i = 0; i < nn; i++)
            {
                r.ReadValueSafe(out bool act); r.ReadValueSafe(out Vector3 pos); r.ReadValueSafe(out Quaternion rot);
                if (i >= npcs.Count || !npcs[i]) continue;
                var n = npcs[i];
                if (n.gameObject.activeSelf != act) n.gameObject.SetActive(act);
                if (!act) continue;
                var seg = n.GetComponent<SeguirRed>() ?? n.gameObject.AddComponent<SeguirRed>();
                seg.Objetivo(pos, rot);
            }

            // 6) jugadores
            r.ReadValueSafe(out byte nj);
            for (int i = 0; i < nj; i++)
            {
                r.ReadValueSafe(out ulong cid); r.ReadValueSafe(out bool carro); r.ReadValueSafe(out byte sel); r.ReadValueSafe(out bool trab); r.ReadValueSafe(out bool aturdido);
                r.ReadValueSafe(out int mano); r.ReadValueSafe(out byte nc);
                var lleva = new List<Objeto>();
                for (int k = 0; k < nc; k++) { r.ReadValueSafe(out int oc); var o = ObjetoPorId(oc); if (o) lleva.Add(o); }
                var j = Jugador.Todos.FirstOrDefault(x => x && x.red && x.red.OwnerClientId == cid);
                if (j) j.EspejoEstado(carro, sel, trab, ObjetoPorId(mano), lleva);
                if (j && !j.EsPropio) j.EspejoAturdido(aturdido);
            }
        }

        static void LeerBloque(FastBufferReader r, Estacion e)
        {
            r.ReadValueSafe(out int largo);
            int inicio = r.Position;
            if (e)
            {
                try { e.LeerRed(r); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
            r.Seek(inicio + largo);
        }

        static Transform BuscarPadre(byte tipo, long id, string ruta)
        {
            Transform raiz = null;
            switch (tipo)
            {
                case 1: raiz = id >= 0 && id < estaticas.Count && estaticas[(int)id] ? estaticas[(int)id].transform : null; break;
                case 2: raiz = dinamicos.TryGetValue((int)id, out var d) && d ? d.transform : null; break;
                case 3: var j = Jugador.Todos.FirstOrDefault(x => x && x.red && x.red.OwnerClientId == (ulong)id); raiz = j ? j.transform : null; break;
            }
            if (!raiz) return null;
            return string.IsNullOrEmpty(ruta) ? raiz : raiz.Find(ruta);
        }

        static IdRed CrearDinamico(TipoDinamico tipo, ObjetoDef def, Vector3 pos, Quaternion rot)
        {
            GameObject go;
            switch (tipo)
            {
                case TipoDinamico.EnSuelo: if (!def) return null; go = EnSuelo.CrearVacio(def, pos, rot).gameObject; break;
                case TipoDinamico.Carrito: go = Carrito.Crear(pos, rot, null).gameObject; break;
                case TipoDinamico.Charco: go = Charco.Crear(pos, null, null).gameObject; break;
                case TipoDinamico.Cable: go = CableSuelo.Crear(pos, rot.eulerAngles.y).gameObject; break;
                case TipoDinamico.Cliente:
                    go = new GameObject("Usuario");
                    go.transform.SetPositionAndRotation(pos, rot);
                    go.AddComponent<Cliente>();
                    go.AddComponent<SeguirRed>().Objetivo(pos, rot);
                    break;
                default: return null;
            }
            var id = go.AddComponent<IdRed>();
            return id;
        }
    }
}
