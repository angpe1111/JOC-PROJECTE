using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TallerInformatico
{
    /// <summary>
    /// Prueba automática del multijugador con dos procesos de verdad:
    /// el editor hace de anfitrión (menú Taller > Prueba de red) y arranca el juego compilado como segundo jugador
    /// (Build/TallerInformatico.exe -prueba-red-cliente 127.0.0.1 salida.txt).
    /// El segundo jugador coge una RAM, repara un servidor, recicla la pieza rota, suelta y recoge algo del suelo
    /// y comprueba que sigue conectado cuando el anfitrión repite el turno. Cada uno escribe lo que ha visto.
    /// </summary>
    public class PruebaRed : MonoBehaviour
    {
        public const string ResultadoAnfitrion = "Temp/resultado_red.txt";
        public const string ProgresoAnfitrion = "Temp/progreso_red.txt";
        public const string Ejecutable = "Build/TallerInformatico.exe";

        public bool esCliente;
        public string ipAnfitrion = "127.0.0.1";
        public string salida = "Temp/resultado_red_cliente.txt";

        readonly StringBuilder log = new StringBuilder();
        int bien, mal;
        bool recargada;
        System.Diagnostics.Process proceso;

        void Comprobar(bool ok, string que)
        {
            if (ok) bien++; else mal++;
            log.AppendLine((ok ? "OK    " : "FALLO ") + que);
            Guardar(false);
        }

        void Guardar(bool fin)
        {
            var texto = $"{(esCliente ? "CLIENTE" : "ANFITRIÓN")}: {bien} bien, {mal} fallos{(fin ? "  FIN" : "")}\n" + log + "-- diario de red --\n" + Red.Diario;
            // el otro proceso puede estar leyendo el archivo justo ahora: se reintenta
            for (int i = 0; i < 50; i++)
            {
                try { File.WriteAllText(esCliente ? salida : ProgresoAnfitrion, texto); return; }
                catch (IOException) { System.Threading.Thread.Sleep(10); }
            }
        }

        void OnEnable() { Application.logMessageReceived += AlLog; SceneManager.sceneLoaded += AlCargar; }
        void OnDisable() { Application.logMessageReceived -= AlLog; SceneManager.sceneLoaded -= AlCargar; }
        void AlCargar(Scene s, LoadSceneMode m) { recargada = true; }

        void AlLog(string msg, string pila, LogType tipo)
        {
            if (tipo == LogType.Error || tipo == LogType.Exception || tipo == LogType.Assert)
            {
                mal++;
                log.AppendLine("ERROR " + msg.Split('\n')[0]);
            }
        }

        /// <summary>El ejecutable arranca la prueba si se lo piden en la línea de comandos.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void DesdeLineaDeComandos()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-prueba-red-cliente");
            if (i < 0) return;
            var go = new GameObject("Prueba de red (cliente)");
            DontDestroyOnLoad(go);
            var p = go.AddComponent<PruebaRed>();
            p.esCliente = true;
            if (i + 1 < args.Length) p.ipAnfitrion = args[i + 1];
            if (i + 2 < args.Length) p.salida = args[i + 2];
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            DontDestroyOnLoad(gameObject);
            yield return null;
            if (esCliente) yield return Cliente();
            else yield return Anfitrion();
        }

        // ------------------------------------------------------------------ anfitrión (editor)
        IEnumerator Anfitrion()
        {
            var gp = GestorPartida.Instancia;
            bool relay = File.Exists("Temp/prueba_con_relay");
            if (relay)
            {
                File.Delete("Temp/prueba_con_relay");
                var tarea = Red.ConectarRelay(true);
                while (!tarea.IsCompleted) yield return null;
                Comprobar(tarea.Result && Red.Online, "crea una sala en Unity Relay " + Red.UltimoError);
                if (!tarea.Result) { yield return Terminar(); yield break; }
            }
            else Comprobar(Red.CrearPartida(true), "crea la partida (anfitrión)");
            yield return null;
            Comprobar(Jugador.Local && Jugador.Local.red && Jugador.Local.red.IsOwner, "el anfitrión tiene su jugador de red");
            Comprobar(Jugador.Todos.Count == 1, $"el jugador de un solo jugador se quita ({Jugador.Todos.Count} jugadores)");

            var exe = Path.GetFullPath(Ejecutable);
            var salidaCliente = Path.GetFullPath(salida);
            if (File.Exists(salidaCliente)) File.Delete(salidaCliente);
            if (!File.Exists(exe)) { Comprobar(false, "no encuentro " + exe + " (compila antes)"); yield return Terminar(); yield break; }
            string destino = relay ? "relay:" + Red.CodigoSala : "127.0.0.1";
            proceso = System.Diagnostics.Process.Start(exe, $"-prueba-red-cliente {destino} \"{salidaCliente}\" -screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile \"{Path.GetFullPath("Temp/cliente.log")}\"");

            float lim = Time.realtimeSinceStartup + 60f;
            while (NetworkManager.Singleton.ConnectedClientsIds.Count < 2 && Time.realtimeSinceStartup < lim) yield return null;
            Comprobar(NetworkManager.Singleton.ConnectedClientsIds.Count == 2, "se une el segundo jugador");
            lim = Time.realtimeSinceStartup + 10f;
            while (Jugador.Todos.Count < 2 && Time.realtimeSinceStartup < lim) yield return null;
            var remoto = Jugador.Todos.FirstOrDefault(j => j != Jugador.Local);
            Comprobar(remoto, "aparece su personaje en la sala del anfitrión");

            // turno tranquilo: solo la avería que ponemos nosotros
            var ga = GestorAverias.Instancia; var gm = GestorMisiones.Instancia;
            gp.ElegirNivel(0);
            gp.EmpezarYa();
            ga.pausado = true; gm.pausado = true;
            GestorSucesos.Instancia.pausado = true;
            PowerUps.Instancia.pausado = true;
            if (GestorEventos.Instancia) GestorEventos.Instancia.enabled = false;
            if (GestorTickets.Instancia) GestorTickets.Instancia.enabled = false;
            if (GestorEnergia.Instancia) GestorEnergia.Instancia.enabled = false;
            foreach (var j in FindObjectsByType<Jefe>()) j.gameObject.SetActive(false);
            yield return new WaitForSeconds(1f);
            var srv = ga.Equipos.First(e => e.nombreServidor == "SRV-A1");
            ga.Romper(srv, ga.averias.First(a => a.nombre == "RAM dañada"), true);
            Comprobar(srv.Roto, "SRV-A1 se avería");

            float distMin = 99f;
            lim = Time.realtimeSinceStartup + 90f;
            while (srv.Roto && Time.realtimeSinceStartup < lim)
            {
                if (remoto) distMin = Mathf.Min(distMin, Vector3.Distance(remoto.transform.position, srv.transform.position));
                yield return null;
            }
            Comprobar(distMin < 2.5f, $"el personaje del otro se mueve hasta SRV-A1 (llega a {distMin:0.0} m)");
            Comprobar(!srv.Roto, "el otro jugador repara SRV-A1");
            Comprobar(gp.Puntos > 0, $"suma puntos para todos ({gp.Puntos})");
            ScreenCapture.CaptureScreenshot("Temp/captura_red_anfitrion.png");

            // un cliente VIP: el otro tiene que ver cuál es
            lim = Time.realtimeSinceStartup + 60f;
            while (!LeerCliente().Contains("LISTO VIP") && Time.realtimeSinceStartup < lim) yield return null;
            Comprobar(GestorSucesos.Instancia.Empezar(GestorSucesos.Tipo.Vip), "empieza un cliente VIP");

            // power-up: cae uno, lo activa el otro y el efecto llega a los dos
            lim = Time.realtimeSinceStartup + 40f;
            while (!LeerCliente().Contains("LISTO POWER") && Time.realtimeSinceStartup < lim) yield return null;
            PowerUps.Instancia.Soltar(PowerUps.Tipo.Overclock, new Vector3(0, 0, -3.5f));
            lim = Time.realtimeSinceStartup + 20f;
            while (!PowerUps.Activo(PowerUps.Tipo.Overclock) && Time.realtimeSinceStartup < lim) yield return null;
            Comprobar(PowerUps.Activo(PowerUps.Tipo.Overclock) && Jugador.Local.ConImpulso, $"el otro coge el overclock y corren los dos ({PowerUps.Instancia.UltimoQuien})");

            // avería para dos: el otro solo va muy despacio; con los dos, se acaba
            lim = Time.realtimeSinceStartup + 40f;
            while (!LeerCliente().Contains("LISTO DOBLE") && Time.realtimeSinceStartup < lim) yield return null;
            var doble = ga.Equipos.First(e => e.tipo == TipoDispositivo.Servidor && e.Estado == Servidor.EstadoServidor.Funcionando && !e.escondido);
            doble.Averiar(gp.catalogoAverias.First(a => a.nombre == "Desenchufado"));
            doble.PonerDoble();
            lim = Time.realtimeSinceStartup + 40f;
            while (!LeerCliente().Contains("SOLO DESPACIO") && Time.realtimeSinceStartup < lim) yield return null;
            Comprobar(doble.Roto && doble.Progreso > 0, $"uno solo no la acaba enseguida (va por {doble.Progreso:P0})");
            Comprobar(Marcas.Activas.Count == 1, $"ve la marca del otro jugador ({(Marcas.Activas.Count > 0 ? Marcas.Activas[0].quien + ": " + Marcas.Activas[0].texto : "nada")})");
            yield return Ir(doble);
            float t0 = Time.realtimeSinceStartup, p0 = doble.Progreso;
            while (doble.Roto && Time.realtimeSinceStartup - t0 < 20f) { Jugador.Local.MantenerTrabajo(Time.deltaTime); yield return null; }
            Comprobar(!doble.Roto, $"entre los dos la reparan ({Time.realtimeSinceStartup - t0:0.0} s desde el {p0:P0})");
            Jugador.Local.MarcarAqui();
            lim = Time.realtimeSinceStartup + 20f;
            while (!LeerCliente().Contains("MARCA VISTA") && Time.realtimeSinceStartup < lim) yield return null;
            typeof(GestorPartida).GetProperty("Restante").GetSetMethod(true).Invoke(gp, new object[] { 0.05f });   // se acaba el turno: el resumen llega a los dos

            // espera a que el otro termine su parte y repite el turno
            lim = Time.realtimeSinceStartup + 60f;
            while (!LeerCliente().Contains("FASE1") && Time.realtimeSinceStartup < lim) yield return null;
            Comprobar(LeerCliente().Contains("FASE1"), "el otro jugador termina su parte");
            gp.Repetir();
            yield return new WaitForSeconds(4f);
            var nm = NetworkManager.Singleton;
            log.AppendLine($"(tras repetir: NetworkManager {(nm ? "sí" : "no")}, escuchando {(nm && nm.IsListening)}, clientes {(nm ? nm.ConnectedClientsIds.Count : -1)}, " +
                $"objetos de red {(nm && nm.SpawnManager != null ? nm.SpawnManager.SpawnedObjectsList.Count : -1)}, jugadores {string.Join(", ", Jugador.Todos.Select(x => x ? x.name : "null"))})");
            Comprobar(NetworkManager.Singleton && NetworkManager.Singleton.ConnectedClientsIds.Count == 2, "tras repetir el turno sigue conectado");
            Comprobar(Jugador.Todos.Count == 2, $"tras repetir el turno hay 2 jugadores ({Jugador.Todos.Count})");

            lim = Time.realtimeSinceStartup + 40f;
            while (!LeerCliente().Contains("FIN") && Time.realtimeSinceStartup < lim) yield return null;
            yield return Terminar();
        }

        string LeerCliente()
        {
            try { return File.Exists(Path.GetFullPath(salida)) ? File.ReadAllText(Path.GetFullPath(salida)) : ""; }
            catch (Exception) { return ""; }
        }

        IEnumerator Terminar()
        {
            var cliente = LeerCliente();
            var texto = $"RESULTADO: {bien} bien, {mal} fallos\n{log}-- diario de red --\n{Red.Diario}\n----- jugador 2 -----\n{cliente}";
            File.WriteAllText(ResultadoAnfitrion, texto);
            Debug.Log("[Prueba de red]\n" + texto);
            yield return new WaitForSeconds(1f);
            try { if (proceso != null && !proceso.HasExited) proceso.Kill(); } catch (Exception) { }
            if (Red.Activa) NetworkManager.Singleton.Shutdown();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ segundo jugador (ejecutable)
        Jugador J => Jugador.Local;
        string Lleva => J && J.Lleva ? J.Lleva.Def.nombre : "nada";

        IEnumerator Ir(Estacion e)
        {
            var j = J;
            j.Teletransportar(e.PuntoDeUso + Vector3.up * 0.05f);
            for (int i = 0; i < 3; i++) { j.Mover(Vector3.zero, Time.deltaTime); yield return null; }
            var b = e.GetComponent<Collider>().bounds;
            float y = Mathf.Clamp(b.max.y - 0.15f, 0.3f, j.ojos.position.y);
            j.MirarA(new Vector3(b.center.x, y, b.center.z));
            yield return null;
            j.BuscarEstacion();
            // El teletransporte de prueba salta la interpolación habitual. Dar tiempo al envío y recepción de la pose.
            yield return new WaitForSecondsRealtime(1.0f);
            j.BuscarEstacion();
            if (j.Mirando != e) log.AppendLine($"(aviso: al ir a {e.name} mira a {(j.Mirando ? j.Mirando.name : "nada")})");
        }

        IEnumerator Esperar(Func<bool> cond, float segundos)
        {
            float lim = Time.realtimeSinceStartup + segundos;
            while (!cond() && Time.realtimeSinceStartup < lim) yield return null;
        }

        IEnumerator Cliente()
        {
            yield return new WaitForSeconds(0.5f);
            if (ipAnfitrion.StartsWith("relay:"))
            {
                var tarea = Red.ConectarRelay(false,ipAnfitrion.Substring(6));
                while (!tarea.IsCompleted) yield return null;
                Comprobar(tarea.Result, "se une por código de Relay " + Red.UltimoError);
                if (!tarea.Result) { Guardar(true); Application.Quit(); yield break; }
            }
            else Comprobar(Red.Unirse(ipAnfitrion), "se une a " + ipAnfitrion);
            yield return Esperar(() => Red.Conectado && J && J.red, 30f);
            Comprobar(Red.Conectado, "conectado al anfitrión");
            Comprobar(J && J.red && J.red.IsOwner, "tiene su propio jugador de red");
            yield return Esperar(() => Jugador.Todos.Count == 2, 10f);
            Comprobar(Jugador.Todos.Count == 2, $"ve al anfitrión ({Jugador.Todos.Count} jugadores)");

            var gp = GestorPartida.Instancia;
            yield return Esperar(() => gp.Fase == GestorPartida.Estado.Jugando && Eq("SRV-A1") && Eq("SRV-A1").Roto, 40f);
            var srv = Eq("SRV-A1");
            Comprobar(gp.Fase == GestorPartida.Estado.Jugando, "le llega que el turno ha empezado");
            Comprobar(srv && srv.Roto && srv.Averia && srv.Averia.nombre == "RAM dañada", $"ve la avería del anfitrión ({(srv && srv.Averia ? srv.Averia.nombre : "-")})");

            var ram = FindObjectsByType<Dispensador>().First(d => d.objeto && d.objeto.nombre == "RAM");
            yield return Ir(ram);
            J.PulsarAccion();
            yield return Esperar(() => Lleva == "RAM", 3f);
            Comprobar(Lleva == "RAM", $"coge una RAM (lleva {Lleva})");

            yield return Ir(srv);
            J.PulsarAccion();
            yield return Esperar(() => srv.PiezaPuesta, 3f);
            Comprobar(srv.PiezaPuesta && Lleva == "nada", $"mete la RAM en SRV-A1 (lleva {Lleva})");

            float lim = Time.realtimeSinceStartup + 10f;
            while (srv.Roto && Time.realtimeSinceStartup < lim) { J.MantenerTrabajo(Time.deltaTime); yield return null; }
            Comprobar(!srv.Roto, "repara SRV-A1 manteniendo Reparar");
            yield return Esperar(() => Lleva == "RAM rota" && gp.Puntos > 0, 3f);
            Comprobar(Lleva == "RAM rota", $"le queda la RAM rota en la mano (lleva {Lleva})");
            Comprobar(gp.Puntos > 0, $"ve los puntos del equipo ({gp.Puntos})");

            var papelera = FindObjectsByType<Papelera>().OrderBy(p => Vector3.Distance(p.transform.position, J.transform.position)).First();
            yield return Ir(papelera);
            J.PulsarAccion();
            yield return Esperar(() => Lleva == "nada", 3f);
            Comprobar(Lleva == "nada", "recicla la RAM rota");

            yield return Ir(ram);
            J.PulsarAccion();
            yield return Esperar(() => Lleva == "RAM", 3f);
            J.Teletransportar(new Vector3(0, 0.05f, -3.5f));   // a un pasillo despejado
            J.transform.rotation = Quaternion.identity;
            yield return new WaitForSeconds(0.4f);
            J.SoltarAlSuelo();
            yield return Esperar(() => FindObjectsByType<EnSuelo>().Length > 0 && Lleva == "nada", 3f);
            var suelo = FindObjectsByType<EnSuelo>().FirstOrDefault();
            Comprobar(suelo && Lleva == "nada", "suelta la RAM al suelo y se ve en el suelo");
            if (suelo)
            {
                yield return Ir(suelo);
                J.PulsarAccion();
                yield return Esperar(() => Lleva == "RAM", 3f);
                yield return Esperar(() => FindObjectsByType<EnSuelo>().Length == 0, 3f);
                Comprobar(Lleva == "RAM" && FindObjectsByType<EnSuelo>().Length == 0, "la recoge del suelo");
                yield return Ir(ram);
                J.PulsarAccion();
                yield return Esperar(() => Lleva == "nada", 3f);
                Comprobar(Lleva == "nada", "la devuelve a su caja");
            }
            log.AppendLine("LISTO VIP"); Guardar(false);
            yield return Esperar(() => GestorSucesos.Instancia.Vip, 10f);
            var gs = GestorSucesos.Instancia;
            Comprobar(gs.Actual == GestorSucesos.Tipo.Vip && gs.Vip && gs.Vip.Roto, $"ve al cliente VIP del anfitrión ({gs.Titulo})");
            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(salida)), "captura_red_cliente.png"));
            log.AppendLine("LISTO POWER"); Guardar(false);
            var pu = PowerUps.Instancia;
            yield return Esperar(() => pu.Caidos.Count > 0, 15f);
            Comprobar(pu.Caidos.Count == 1 && pu.Caidos[0].tipo == PowerUps.Tipo.Overclock, "ve caer el power-up");
            yield return new WaitForSeconds(1f);
            J.Teletransportar(new Vector3(0, 0.05f, -3.5f));
            yield return Esperar(() => PowerUps.Activo(PowerUps.Tipo.Overclock), 5f);
            Comprobar(PowerUps.Activo(PowerUps.Tipo.Overclock) && pu.Caidos.Count == 0 && J.ConImpulso && Time.unscaledTime - pu.UltimoCuando < 3f, $"lo activa y corre más (cartel: {pu.UltimoQuien})");
            log.AppendLine("LISTO DOBLE"); Guardar(false);
            var ga = GestorAverias.Instancia;
            yield return Esperar(() => ga.Equipos.Any(e => e.Doble), 20f);
            var doble = ga.Equipos.FirstOrDefault(e => e.Doble);
            Comprobar(doble, "le llega que la avería es para dos");
            if (doble)
            {
                yield return Ir(doble);
                float t = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t < 1.5f) { J.MantenerTrabajo(Time.deltaTime); yield return null; }
                Comprobar(doble.Roto && doble.Progreso > 0, $"solo, avanza despacio ({doble.Progreso:P0})");
                J.MarcarAqui();
                yield return Esperar(() => Marcas.Activas.Count == 1, 3f);
                Comprobar(Marcas.Activas.Count == 1, "ve su propia marca");
                log.AppendLine("SOLO DESPACIO"); Guardar(false);
                t = Time.realtimeSinceStartup;
                while (doble.Roto && Time.realtimeSinceStartup - t < 25f) { J.MantenerTrabajo(Time.deltaTime); yield return null; }
                Comprobar(!doble.Roto, "la avería para dos queda arreglada");
            }
            yield return Esperar(() => Marcas.Activas.Count == 2, 8f);
            Comprobar(Marcas.Activas.Count == 2, $"ve también la marca del anfitrión ({Marcas.Activas.Count})");
            log.AppendLine("MARCA VISTA"); Guardar(false);
            yield return Esperar(() => gp.Fase == GestorPartida.Estado.Fin && ga.PorTipo.Count > 0, 10f);
            Comprobar(gp.Fase == GestorPartida.Estado.Fin && ga.PorTipo.Any(p => p.Key.nombre == "RAM dañada") && gp.MejorSeguidas > 0,
                $"le llega el resumen del turno ({string.Join(", ", ga.PorTipo.Select(p => p.Value + " " + p.Key.nombre))}; mejor racha {gp.MejorSeguidas})");
            yield return new WaitForSeconds(0.5f);
            recargada = false;
            log.AppendLine("FASE1");
            Guardar(false);

            // el anfitrión repite el turno: la sala se recarga en los dos
            yield return Esperar(() => recargada, 40f);
            Comprobar(recargada, "se recarga la sala cuando el anfitrión repite el turno");
            yield return Esperar(() => GestorPartida.Instancia && GestorPartida.Instancia.Fase != GestorPartida.Estado.Menu, 10f);
            yield return new WaitForSeconds(1f);
            Comprobar(Red.Conectado, "sigue conectado tras la recarga");
            Comprobar(J && J.red, "conserva su jugador tras la recarga");
            Comprobar(Jugador.Todos.Count == 2, $"sigue viendo 2 jugadores ({Jugador.Todos.Count})");
            var f = GestorPartida.Instancia ? GestorPartida.Instancia.Fase : GestorPartida.Estado.Menu;
            Comprobar(f == GestorPartida.Estado.CuentaAtras || f == GestorPartida.Estado.Jugando, $"el turno vuelve a empezar ({f})");
            Guardar(true);
            yield return new WaitForSeconds(10f);   // que el anfitrión lo vea aún conectado
            Application.Quit();
        }

        Servidor Eq(string n) => GestorAverias.Instancia ? GestorAverias.Instancia.Equipos.FirstOrDefault(e => e.nombreServidor == n) : null;
    }
}
