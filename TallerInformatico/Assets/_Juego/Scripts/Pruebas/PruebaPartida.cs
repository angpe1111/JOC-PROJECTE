using System.Collections;
using System.Linq;
using System.Text;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Prueba automática: juega sola usando las mismas funciones que los jugadores (ponerse delante de una
    /// estación, pulsar acción, mantener reparar) y comprueba que todo responde: averías, herramientas,
    /// estaciones, misiones, instalación de servidores, incendios y climatización.
    /// La lanza el menú Taller > Prueba automática. Resultado en Temp/resultado_prueba_taller.txt.
    /// </summary>
    public class PruebaPartida : MonoBehaviour
    {
        public const string Resultado = "Temp/resultado_prueba_taller.txt";
        public const string Captura = "Temp/captura_prueba_taller.png";

        readonly StringBuilder log = new StringBuilder();
        int fallos, aciertos;
        GestorPartida gp; GestorAverias ga; GestorMisiones gm; Jugador j;

        public const string Progreso = "Temp/progreso_prueba_taller.txt";
        float inicio;
        bool terminada;

        void Comprobar(bool ok, string que)
        {
            if (ok) aciertos++; else fallos++;
            string linea = (ok ? "OK    " : "FALLO ") + que;
            log.AppendLine(linea);
            System.IO.File.WriteAllText(Progreso, log.ToString());
            if (ok) Debug.Log("[Prueba] " + linea); else Debug.LogError("[Prueba] " + linea);
        }

        void OnEnable() { Application.logMessageReceived += AlLog; }
        void OnDisable() { Application.logMessageReceived -= AlLog; }

        // cualquier error o excepción del juego durante la prueba cuenta como fallo
        void AlLog(string msg, string pila, LogType tipo)
        {
            if (terminada || msg.StartsWith("[Prueba]")) return;
            if (tipo == LogType.Exception || tipo == LogType.Error || tipo == LogType.Assert)
            {
                fallos++;
                log.AppendLine("ERROR " + msg + "\n      " + (pila ?? "").Split('\n')[0]);
                System.IO.File.WriteAllText(Progreso, log.ToString());
            }
        }

        void Update()
        {
            if (!terminada && Time.realtimeSinceStartup - inicio > 240f)
            {
                fallos++;
                log.AppendLine("FALLO la prueba no ha terminado en 4 minutos (se ha quedado atascada)");
                Terminar();
            }
        }

        string Lleva => j.Lleva ? j.Lleva.Def.nombre : "nada";
        string NombreMirando => j.Mirando ? j.Mirando.name + " " + j.Mirando.transform.position : "nada";
        Servidor Eq(string n) => ga.Equipos.First(e => e.nombreServidor == n);
        AveriaDef Av(string n) => ga.averias.Concat(new[] { ga.averiaIncendio }).First(a => a && a.nombre == n);
        Dispensador Disp(string n) => FindObjectsByType<Dispensador>().First(d => d.objeto && d.objeto.nombre == n);
        EstacionProceso Est(TipoEstacion t) => FindObjectsByType<EstacionProceso>().First(e => e.tipo == t);
        MisionDef Mis(TipoMision t) => gm.posibles.First(m => m.tipo == t);
        // ¿sigue esto en el juego? (en c4e0e02/b07fc8a se quitaron el salto, la fibra, la escalera, la fregona, el filtro,
        // el diagnóstico, el destornillador y los racks nuevos: esas partes de la prueba se saltan si no están)
        bool HayDisp(string n) => FindObjectsByType<Dispensador>().Any(d => d.objeto && d.objeto.nombre == n);
        bool HayAveria(string n) => ga.averias.Any(a => a && a.nombre == n);
        bool HayEquipo(string n) => ga.Equipos.Any(e => e.nombreServidor == n);
        void Omitir(string que) => log.AppendLine($"(omitido: {que}: no está en esta versión del juego)");

        IEnumerator Start()
        {
            inicio = Time.realtimeSinceStartup;
            Tutorial.Desactivado = true;
            Application.runInBackground = true;
            yield return null;
            gp = GestorPartida.Instancia; ga = GestorAverias.Instancia; gm = GestorMisiones.Instancia;
            Comprobar(gp && ga && gm, "hay gestores de partida, averías y misiones");
            if (!gp || !ga || !gm) { Terminar(); yield break; }
            ga.pausado = true; gm.pausado = true;
            GestorSucesos.Instancia.pausado = true;
            PowerUps.Instancia.pausado = true;
            gp.EmpezarYa();
            GestorEventos.Instancia?.Configurar(ScriptableObject.CreateInstance<NivelDef>());
            GestorTickets.Instancia?.Configurar(0);
            GestorEnergia.Instancia?.Configurar(0);
            foreach (var jf in FindObjectsByType<Jefe>()) jf.gameObject.SetActive(false);
            Comprobar(gp.NivelActual && gp.niveles.Count == 4, $"hay 4 turnos y empieza '{(gp.NivelActual ? gp.NivelActual.nombre : "ninguno")}'");
            Comprobar(gp.Jugando, "la partida empieza");
            int srv = ga.Equipos.Count(e => e.tipo == TipoDispositivo.Servidor && !e.empiezaVacio && !e.escondido);   // sin el del armario secreto
            int vac = ga.Equipos.Count(e => e.empiezaVacio);
            int sw = ga.Equipos.Count(e => e.tipo == TipoDispositivo.Switch);
            int cl = ga.Equipos.Count(e => e.tipo == TipoDispositivo.Climatizacion);
            Comprobar(srv == 24 && sw == 4 && cl == 2, $"equipos: {srv} servidores, {vac} racks vacíos, {sw} switches, {cl} climatización");
            j = FindAnyObjectByType<Jugador>();
            var reciclaje = FindAnyObjectByType<Papelera>();

            // --- movimiento ---
            Vector3 antes = j.transform.position;
            for (int i = 0; i < 20; i++) { j.Mover(Vector3.right, Time.deltaTime); yield return null; }
            Comprobar((j.transform.position - antes).x > 0.2f, "el jugador se mueve");

            // --- salto: se quitó en b07fc8a ---
            Omitir("el salto (se quitó)");

            // --- primera y tercera persona ---
            Comprobar(j.camara && j.camara.CompareTag("MainCamera") && Camera.main == j.camara, "la cámara es la del jugador");
            // --- personajes: cada uno con esqueleto humanoide, sus animaciones y mirando al frente ---
            var mj = j.GetComponent<ModelosJugador>();
            Comprobar(mj && mj.modelos != null && mj.modelos.Length == Personajes.Cantidad, $"el jugador lleva los {Personajes.Cantidad} personajes");
            int personajeAntes = mj ? mj.Actual : 0;
            for (int pi = 0; mj && pi < mj.modelos.Length; pi++)
            {
                mj.Poner(pi);
                yield return null; yield return null;
                string nom = Personajes.Nombres[pi];
                Comprobar(j.animator == mj.modelos[pi] && j.animator.gameObject.activeInHierarchy, $"{nom}: se ve al elegirlo");
                var cj = j.animator.GetComponent<CuerpoJugador>();
                var manoIzq = cj ? cj.Hueso("LeftHand") : null;
                Comprobar(j.animator.avatar && j.animator.runtimeAnimatorController && manoIzq, $"{nom} tiene esqueleto, avatar y controlador de animaciones");
                // si mira hacia delante, su mano izquierda queda a la izquierda del jugador
                float ladoIzq = manoIzq ? j.transform.InverseTransformPoint(manoIzq.position).x : 0;
                Comprobar(ladoIzq < -0.05f, $"{nom} mira hacia delante (mano izquierda en x {ladoIzq:0.00})");
                int otros = 0; foreach (var m in mj.modelos) if (m && m != mj.modelos[pi] && m.gameObject.activeInHierarchy) otros++;
                Comprobar(otros == 0, $"{nom}: los demás modelos están ocultos");
                Comprobar(Personajes.Retrato(pi), $"{nom} tiene foto para el menú");
                Comprobar(j.animator.HasState(0, Animator.StringToHash("Saltar")) && j.animator.HasState(0, Animator.StringToHash("Tropezar")) && j.animator.HasState(0, Animator.StringToHash("Celebrar")),
                    $"{nom} tiene animaciones de saltar, tropezar y celebrar");
                int bailesOk = 0; for (int b = 1; b <= Bailes.Cantidad; b++) if (j.animator.HasState(0, Animator.StringToHash(Bailes.Estado(b)))) bailesOk++;
                Comprobar(bailesOk == Bailes.Cantidad, $"{nom} tiene los {Bailes.Cantidad} bailes de la ruleta ({bailesOk})");
                var cuerpo = j.animator.GetComponent<CuerpoJugador>();
                Comprobar(cuerpo, $"{nom} sujeta las cosas con las manos (IK)");
                if (pi == 1) Comprobar(cuerpo && cuerpo.golpes.Length == 4, "Albert da 4 golpes con efectos al reparar");
                // en primera persona se ve el cuerpo pero no la cabeza
                j.CambiarVista(true); yield return null; yield return null;
                var cab = cj ? cj.Hueso("Head") : null;
                bool cuerpoVisible = false; foreach (var rr in j.animator.GetComponentsInChildren<Renderer>()) if (rr.enabled && rr.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On) cuerpoVisible = true;
                Comprobar(cuerpoVisible && cab && cab.lossyScale.y > 0.5f, $"{nom}: en primera persona se ve el cuerpo y la cabeza no se deforma");
            }
            if (mj) mj.Poner(Mathf.Max(0, personajeAntes));
            j.MirarA(j.transform.position + j.transform.forward * 4f + Vector3.up * 1.2f);
            yield return new WaitForSeconds(0.3f);
            ScreenCapture.CaptureScreenshot("Temp/captura_1persona.png");
            yield return new WaitForSeconds(0.3f);
            j.CambiarVista(false);
            for (int i = 0; i < 40; i++) { j.Mover(j.transform.forward, Time.deltaTime); yield return null; }
            ScreenCapture.CaptureScreenshot("Temp/captura_3persona.png");
            yield return new WaitForSeconds(0.3f);
            // el resto de la prueba, con la vista desde arriba (la del juego)
            j.vistaCenital = true; j.RefrescarVista();
            for (int i = 0; i < 30; i++) { j.Mover(Vector3.right, Time.deltaTime); yield return null; }
            Comprobar(j.camara.transform.position.y > 6f && j.camara.transform.forward.y < -0.6f, $"cámara desde arriba (altura {j.camara.transform.position.y:0.0})");
            ScreenCapture.CaptureScreenshot("Temp/captura_cenital.png");
            yield return new WaitForSeconds(0.3f);

            // --- misión de reciclaje activa durante la prueba ---
            var mRec = gm.Forzar(Mis(TipoMision.Reciclar));
            Comprobar(mRec != null && gm.HayActiva(TipoMision.Reciclar), "aparece la misión de reciclar");

            // --- RAM dañada ---
            var a1 = Eq("SRV-A1");
            ga.Romper(a1, Av("RAM dañada"));
            Comprobar(a1.Estado == Servidor.EstadoServidor.Averiado, "SRV-A1 se avería");
            yield return Ir(Disp("RAM")); j.PulsarAccion();
            Comprobar(Lleva == "RAM", "coge una RAM del almacén");
            yield return Ir(a1);
            Comprobar(j.Mirando == a1, "ve SRV-A1 delante");
            j.PulsarAccion();
            Comprobar(a1.PiezaPuesta && j.Lleva == null, "mete la RAM");
            int pts = gp.Puntos;
            yield return Reparar(a1);
            Comprobar(!a1.Roto && gp.Puntos > pts && Lleva == "RAM rota", "repara, suma puntos y le queda la RAM rota");
            yield return Ir(reciclaje); j.PulsarAccion();
            Comprobar(j.Lleva == null && mRec.progreso == 1, "recicla la RAM rota y cuenta para la misión");

            // --- pieza equivocada ---
            var a2 = Eq("SRV-A2");
            ga.Romper(a2, Av("Fuente quemada"));
            yield return Ir(Disp("Ventilador")); j.PulsarAccion();
            yield return Ir(a2); j.PulsarAccion();
            Comprobar(!a2.PiezaPuesta && Lleva == "Ventilador", "no acepta una pieza equivocada");
            yield return Ir(Disp("Ventilador")); j.PulsarAccion();
            Comprobar(j.Lleva == null, "devuelve la pieza a su caja");

            // --- virus: herramienta que no se gasta (USB grabado) ---
            var a3 = Eq("SRV-A3");
            ga.Romper(a3, Av("Virus"));
            yield return Ir(Disp("USB vacío")); j.PulsarAccion();
            var grab = Est(TipoEstacion.GrabarUSB);
            yield return Ir(grab); j.PulsarAccion();
            yield return Esperar(() => grab.Contenido && grab.Contenido.Def.nombre == "USB de seguridad", 10f);
            j.PulsarAccion();
            Comprobar(Lleva == "USB de seguridad", $"graba el USB de seguridad (lleva {Lleva}, grabadora con {(grab.Contenido ? grab.Contenido.Def.nombre : "nada")})");
            yield return Ir(a3);
            yield return Reparar(a3);
            Comprobar(!a3.Roto && Lleva == "USB de seguridad", "quita el virus y conserva el USB (herramienta)");
            yield return Ir(reciclaje); j.PulsarAccion();

            // --- switch: cable crimpado a mano ---
            var sw1 = Eq("SW-1");
            ga.Romper(sw1, Av("Puerto caído"));
            Comprobar(sw1.Roto, "SW-1 se avería (avería de red)");
            yield return Ir(Disp("Bobina de cable")); j.PulsarAccion();
            var crimp = Est(TipoEstacion.Crimpar);
            yield return Ir(crimp); j.PulsarAccion();
            yield return new WaitForSeconds(1f);
            Comprobar(crimp.Contenido && crimp.Contenido.Def.nombre == "Bobina de cable", "la crimpadora no trabaja sola");
            float lim = Time.time + 6f;
            while (Time.time < lim && crimp.Contenido && crimp.Contenido.Def.nombre != "Cable RJ45") { j.MantenerTrabajo(Time.deltaTime); yield return null; }
            j.PulsarAccion();
            Comprobar(Lleva == "Cable RJ45", "crimpa el cable manteniendo reparar");
            yield return Ir(sw1); j.PulsarAccion();
            yield return Reparar(sw1);
            Comprobar(!sw1.Roto && Lleva == "Cable roto", "repara el switch");
            yield return Ir(reciclaje); j.PulsarAccion();
            Comprobar(mRec.progreso == 2, "el cable roto también cuenta para reciclar");

            // --- llamada del jefe ---
            var mTel = gm.Forzar(Mis(TipoMision.AtenderLlamada));
            var tel = FindAnyObjectByType<Telefono>();
            Comprobar(tel.Sonando, "suena el teléfono");
            yield return Ir(tel);
            lim = Time.time + 6f;
            while (Time.time < lim && gm.activas.Contains(mTel)) { j.MantenerTrabajo(Time.deltaTime); yield return null; }
            Comprobar(!gm.activas.Contains(mTel) && gm.Completadas >= 1, "atiende la llamada y completa la misión");

            // --- instalar un servidor nuevo ---
            if (gm.posibles.Any(m => m.tipo == TipoMision.InstalarServidores) && HayEquipo("NUEVO-1") && HayDisp("Servidor nuevo"))
            {
                var mIns = gm.Forzar(Mis(TipoMision.InstalarServidores));
                var nuevo = Eq("NUEVO-1");
                Comprobar(nuevo.Estado == Servidor.EstadoServidor.Vacio, "NUEVO-1 empieza vacío");
                yield return Ir(Disp("SSD vacío")); j.PulsarAccion();
                Comprobar(Lleva == "SSD vacío", $"coge un SSD vacío (lleva {Lleva}, mira a {NombreMirando})");
                var clon = Est(TipoEstacion.Clonar);
                yield return Ir(clon);
                Comprobar(j.Mirando == clon, $"ve la clonadora delante (mira a {NombreMirando}, en {j.transform.position})");
                j.PulsarAccion();
                Comprobar(clon.Contenido && j.Lleva == null, $"deja el SSD en la clonadora (lleva {Lleva}, contenido {(clon.Contenido ? clon.Contenido.Def.nombre : "nada")})");
                Time.timeScale = 4f;
                yield return Esperar(() => clon.Contenido && clon.Contenido.Def.nombre == "SSD con SO", 12f);
                Time.timeScale = 1f;
                j.PulsarAccion();
                Comprobar(Lleva == "SSD con SO", "clona el SSD");
                yield return Ir(nuevo); j.PulsarAccion();
                yield return Ir(Disp("Servidor nuevo")); j.PulsarAccion();
                Comprobar(Lleva == "Servidor nuevo", "coge un servidor nuevo del muelle");
                yield return Ir(nuevo); j.PulsarAccion();
                yield return Ir(Disp("RAM")); j.PulsarAccion();
                yield return Ir(nuevo); j.PulsarAccion();
                Comprobar(!nuevo.FaltanParaInstalar.Any(), "mete las tres piezas en el rack vacío");
                lim = Time.time + 8f;
                while (Time.time < lim && nuevo.Estado == Servidor.EstadoServidor.Vacio) { j.MantenerTrabajo(Time.deltaTime); yield return null; }
                Comprobar(nuevo.Estado == Servidor.EstadoServidor.Funcionando && mIns.progreso == 1, "instala el servidor y cuenta para la misión");
            }
            else Omitir("instalar un servidor nuevo");

            // --- captura con la sala movida ---
            ga.Romper(Eq("SRV-B2"), Av("Sobrecalentamiento"));
            ga.Romper(Eq("SRV-C5"), Av("Cable suelto"));
            ga.Romper(Eq("SW-3"), Av("Switch colgado"));
            gm.Forzar(Mis(TipoMision.MantenerUptime));

            // --- caída, incendio y extintor ---
            var b1 = Eq("SRV-B1");
            ga.Romper(b1, Av("Cable suelto"));
            b1.ForzarRestante(0.05f);
            yield return Esperar(() => b1.Estado == Servidor.EstadoServidor.Caido, 2f);
            Comprobar(b1.Estado == Servidor.EstadoServidor.Caido, "SRV-B1 se cae si no se arregla");
            float up = gp.Uptime;
            yield return new WaitForSeconds(1f);
            Comprobar(gp.Uptime < up, $"el uptime baja con un equipo caído ({up:0.0} -> {gp.Uptime:0.0})");
            b1.ForzarTiempoCaido(999f);
            yield return Esperar(() => b1.EnLlamas, 2f);
            Comprobar(b1.EnLlamas, "si sigue caído, se incendia");
            yield return Ir(b1);   // posición para la captura
            yield return new WaitForSeconds(0.4f);
            ScreenCapture.CaptureScreenshot(Captura);
            yield return new WaitForSeconds(0.3f);
            yield return Reparar(b1, 1.5f);
            Comprobar(b1.EnLlamas, "sin extintor no se puede apagar");
            yield return Ir(Disp("Extintor")); j.PulsarAccion();
            yield return Ir(b1);
            yield return Reparar(b1, 6f, () => !b1.EnLlamas);
            Comprobar(!b1.EnLlamas && b1.Estado == Servidor.EstadoServidor.Averiado && Lleva == "Extintor", "apaga el fuego con el extintor y vuelve la avería");
            yield return Ir(Disp("Extintor")); j.PulsarAccion();
            yield return Reparar(b1, 1f);   // ya no está delante; no pasa nada
            yield return Ir(b1);
            yield return Reparar(b1);
            Comprobar(!b1.Roto, "termina de reparar SRV-B1");

            // --- climatización ---
            float t0 = ga.Temperatura;
            ga.Romper(Eq("CLIMA-1"), ga.averias.First(a => a && a.dispositivo == TipoDispositivo.Climatizacion));
            Comprobar(ga.Temperatura > t0 && ga.ClimatizacionRota == 1, $"con el clima roto sube la temperatura ({t0:0} -> {ga.Temperatura:0} °C)");

            // --- averías y misiones al azar ---
            int rotos = ga.Rotos.Count();
            ga.Romper(null, null, true);
            Comprobar(ga.Rotos.Count() == rotos + 1, "el gestor rompe equipos al azar");
            int act = gm.activas.Count;
            gm.Nueva();
            Comprobar(gm.activas.Count == act + 1 || act >= gm.maxActivas, "el gestor saca misiones nuevas");

            yield return Novedades();
            Terminar();
        }

        // ================================================================ cosas nuevas
        IEnumerator Novedades()
        {
            var ge = GestorEnergia.Instancia; var gev = GestorEventos.Instancia; var gt = GestorTickets.Instancia;
            ga.pausado = true;
            foreach (var s in ga.Equipos) if (s.Roto) s.Resetear();
            yield return null;

            // --- soltar al suelo y recoger ---
            yield return Ir(Disp("RAM")); j.PulsarAccion();
            j.SoltarAlSuelo();
            yield return null;
            var suelo = FindAnyObjectByType<EnSuelo>();
            Comprobar(suelo && j.Lleva == null, "suelta la RAM al suelo (Q)");
            if (suelo) { yield return Ir(suelo); j.PulsarAccion(); }
            Comprobar(Lleva == "RAM", "la recoge del suelo");
            ManosLibres();   // devolverla al dispensador fallaba: el montón del suelo tarda un frame en borrarse y se veía ese

            // --- carrito ---
            var carro = FindAnyObjectByType<Carrito>();
            Comprobar(carro, "hay carritos en la sala");
            if (carro)
            {
                yield return Ir(carro); j.PulsarAccion();
                Comprobar(j.ConCarrito, "empuja el carrito");
                foreach (var n in new[] { "RAM", "Fuente", "Ventilador" }) { yield return Ir(Disp(n)); j.PulsarAccion(); }
                Comprobar(j.Carga.Count == 3 && !j.PuedeCoger, $"lleva 3 piezas en el carrito ({j.Carga.Count})");
                j.Saltar(); yield return null;
                j.DejarCarrito(); yield return null;
                Comprobar(!j.ConCarrito && FindObjectsByType<Carrito>().Length >= 1, "aparca el carrito con las piezas");
            }

            // --- fuga, resbalar y fregona ---
            ManosLibres();   // si falló lo del carrito, se quedaba con la RAM y no podía coger la fregona
            // el mapa del aula cambió de sitio las mesas: se busca un pasillo libre en vez de usar coordenadas fijas
            var libre = PasilloLibre();
            log.AppendLine($"(pasillo libre para charco y cable: {libre})");
            var charco = gev.CrearFuga(libre + new Vector3(0, 0, 1.2f));
            yield return new WaitForFixedUpdate();   // que la física ya conozca el charco nuevo
            yield return null;
            var cc = j.GetComponent<CharacterController>();
            cc.enabled = false; j.transform.position = libre + new Vector3(0, 0, 1.2f); cc.enabled = true;
            for (int i = 0; i < 5; i++) { j.Mover(Vector3.forward, Time.deltaTime); yield return null; }
            Comprobar(j.Resbalando, "en el charco resbala");
            float lim;
            if (!HayDisp("Fregona")) { Omitir("fregar con la fregona"); if (charco) Destroy(charco.gameObject); charco = null; }
            else
            {
            yield return Ir(Disp("Fregona")); j.PulsarAccion();
            Comprobar(Lleva == "Fregona", "coge la fregona");
            yield return Ir(charco);
            lim = Time.time + 6f;
            while (charco && Time.time < lim) { j.MantenerTrabajo(Time.deltaTime); yield return null; }
            Comprobar(!charco, "friega el charco");
            yield return Ir(Disp("Fregona")); j.PulsarAccion();
            }

            // --- cable por el suelo: tropezar ---
            ManosLibres();
            // con una pieza ligera: con la fuente (pesada) vas a 3 m/s y no llegas a la velocidad de tropiezo (4,3), es a propósito
            yield return Ir(Disp("RAM")); j.PulsarAccion();
            string llevaba = Lleva;
            if (charco) Destroy(charco.gameObject);
            var cable = gev.CrearCable(libre + new Vector3(0, 0, 1.8f), 0);
            cc.enabled = false; j.transform.position = libre; j.transform.rotation = Quaternion.identity; cc.enabled = true;
            yield return null;
            lim = Time.time + 2f; float velMax = 0;
            while (j.Aturdido <= 0 && Time.time < lim) { j.Mover(Vector3.forward * (j.velocidadCorrer / j.velocidad), Time.deltaTime); velMax = Mathf.Max(velMax, j.VelocidadActual); yield return null; }
            Comprobar(j.Aturdido > 0 && j.Lleva == null, $"corriendo con algo encima, tropieza con el cable y se le cae (llevaba {llevaba}, vel {velMax:0.0}, acaba en {j.transform.position})");
            yield return new WaitForSeconds(0.9f);
            if (cable) { yield return Ir(cable); j.PulsarAccion(); yield return null; }
            Comprobar(!cable, "recoge el cable");
            foreach (var s in FindObjectsByType<EnSuelo>()) Destroy(s.gameObject);
            ManosLibres();

            // --- apagón, SAI y cuadro ---
            ge.EmpezarApagon();
            float carga0 = ge.CargaSAI;
            yield return new WaitForSeconds(1f);
            Comprobar(ge.Apagon && ge.CargaSAI < carga0, $"apagón: los SAI pierden carga ({carga0:0} -> {ge.CargaSAI:0})");
            yield return new WaitForSeconds(0.3f);
            ScreenCapture.CaptureScreenshot("Temp/captura_apagon.png");
            yield return new WaitForSeconds(0.3f);
            var cuadro = FindAnyObjectByType<CuadroElectrico>();
            yield return Ir(cuadro);
            lim = Time.time + 6f;
            while (ge.Apagon && Time.time < lim) { j.MantenerTrabajo(Time.deltaTime); yield return null; }
            Comprobar(!ge.Apagon, "rearma el cuadro eléctrico");

            // --- hackeo que se contagia ---
            var c1 = Eq("SRV-C1");
            ga.Romper(c1, Av("Hackeo"));
            c1.ForzarTiempoAveriado(999);
            yield return null; yield return null;
            var contagiado = ga.Equipos.FirstOrDefault(e => e != c1 && e.Averia && e.Averia.nombre == "Hackeo");
            Comprobar(contagiado, $"el hackeo pasa al vecino ({(contagiado ? contagiado.nombreServidor : "ninguno")})");

            // --- fuego que se propaga ---
            var b5 = Eq("SRV-B5");
            ga.Romper(b5, Av("Cable suelto")); b5.ForzarRestante(0.01f);
            yield return null; yield return null;
            b5.ForzarTiempoCaido(999);
            yield return null; yield return null;
            Comprobar(b5.EnLlamas, "SRV-B5 arde");
            b5.ForzarTiempoEnLlamas(999);
            yield return null; yield return null;
            var ardeVecino = ga.Equipos.FirstOrDefault(e => e != b5 && e.EnLlamas);
            Comprobar(ardeVecino, $"el fuego pasa al de al lado ({(ardeVecino ? ardeVecino.nombreServidor : "ninguno")})");

            // --- diagnóstico ---
            if (HayDisp("Portátil de diagnóstico") && HayAveria("Fallo desconocido"))
            {
                ManosLibres();
                var c5 = Eq("SRV-C5");
                ga.Romper(c5, Av("Fallo desconocido"));
                yield return Ir(Disp("Portátil de diagnóstico")); j.PulsarAccion();
                yield return Ir(c5);
                yield return Reparar(c5, 5f, () => !c5.Averia || !c5.Averia.diagnostico);
                Comprobar(c5.Roto && !c5.Averia.diagnostico, $"el diagnóstico descubre la avería ({(c5.Averia ? c5.Averia.nombre : "-")}, lleva {Lleva}, mira a {NombreMirando})");
                yield return Ir(Disp("Portátil de diagnóstico")); j.PulsarAccion();
            }
            else Omitir("diagnóstico");

            // --- destornillador ---
            if (HayDisp("Destornillador"))
            {
                ManosLibres();
                var c6 = Eq("SRV-C6");
                ga.Romper(c6, Av("Cable suelto"));
                yield return Ir(Disp("Destornillador")); j.PulsarAccion();
                int usos = j.Lleva ? j.Lleva.Usos : -9;
                yield return Ir(c6);
                float t0 = Time.time;
                yield return Reparar(c6);
                float tard = Time.time - t0;
                Comprobar(!c6.Roto && j.Lleva && j.Lleva.Usos == usos - 1, $"repara con el destornillador y gasta batería ({usos} -> {(j.Lleva ? j.Lleva.Usos : -1)})");
                Comprobar(tard < Av("Cable suelto").tiempoReparacion * 0.75f, $"el destornillador repara más rápido ({tard:0.0} s)");
                yield return Ir(Disp("Destornillador")); j.PulsarAccion();
            }
            else Omitir("destornillador");

            // --- fibra con escalera ---
            if (HayEquipo("FIBRA-1") && HayDisp("Escalera") && HayDisp("Empalmadora"))
            {
                ManosLibres();
                var fibra = Eq("FIBRA-1");
                ga.Romper(fibra, Av("Fibra cortada"));
                yield return Ir(Disp("Empalmadora")); j.PulsarAccion();
                yield return Ir(fibra);
                yield return Reparar(fibra, 1f);
                Comprobar(fibra.Roto && fibra.Progreso == 0, "sin escalera no llega a la fibra");
                yield return Ir(Disp("Empalmadora")); j.PulsarAccion();
                yield return Ir(Disp("Escalera")); j.PulsarAccion();
                Comprobar(Lleva == "Escalera", $"coge la escalera (lleva {Lleva})");
                // debajo de la fibra, en el lado que tenga sitio (en el aula la fibra pasa por encima de los racks)
                var bajo = fibra.transform.position; bajo.y = 0; var haciaFibra = Vector3.forward;
                foreach (var d in new[] { Vector3.back, Vector3.forward, Vector3.left, Vector3.right })
                {
                    var cand = new Vector3(fibra.transform.position.x, 0, fibra.transform.position.z) + d * 0.9f;
                    bool libreE = true;
                    foreach (var h in Physics.OverlapBox(cand + d * 0.45f + Vector3.up * 1.0f, new Vector3(0.45f, 0.85f, 0.9f), Quaternion.LookRotation(d), ~0, QueryTriggerInteraction.Ignore))
                        if (!h.GetComponentInParent<Jugador>()) { libreE = false; break; }
                    if (libreE) { bajo = cand; haciaFibra = -d; break; }
                }
                log.AppendLine($"(escalera bajo la fibra en {bajo})");
                cc.enabled = false; j.transform.position = bajo - haciaFibra * 0.9f; j.transform.rotation = Quaternion.LookRotation(haciaFibra); cc.enabled = true;
                yield return null;
                j.SoltarAlSuelo();
                yield return new WaitForFixedUpdate();
                yield return null;
                var esc = FindObjectsByType<EnSuelo>().FirstOrDefault(e => e.Contenido && e.Contenido.Def.nombre == "Escalera");
                Comprobar(esc, "pone la escalera en el suelo");
                yield return Ir(Disp("Empalmadora")); j.PulsarAccion();
                if (esc)
                {
                    cc.enabled = false; j.transform.position = esc.transform.position + Vector3.up * 0.8f; cc.enabled = true;
                    for (int i = 0; i < 10; i++) { j.Mover(Vector3.zero, Time.deltaTime); yield return null; }
                    Comprobar(j.PuntoDeAlcance.y > 2.0f, $"subido a la escalera (ojos a {j.ojos.position.y:0.00} m, escalera en {esc.transform.position}, jugador en {j.transform.position}, fibra en {fibra.transform.position})");
                    var bf = fibra.GetComponent<Collider>().bounds;
                    j.MirarA(bf.center);
                    yield return null; j.BuscarEstacion();
                    yield return Reparar(fibra, 6f);
                }
                Comprobar(!fibra.Roto, $"empalma la fibra subido a la escalera (lleva {Lleva}, mira a {NombreMirando}, progreso {fibra.Progreso:0.00})");
                cc.enabled = false; j.transform.position = new Vector3(-9f, 0, 1f); cc.enabled = true;
                yield return null;
                yield return Ir(Disp("Empalmadora")); j.PulsarAccion();
            }
            else Omitir("fibra con escalera");

            // --- ticket de usuario ---
            gt.AbrirTicket(gt.averiasTicket.First(a => a.nombre == "Portátil lento"));
            Comprobar(gt.TicketActivo && gt.portatil.Roto, "llega un ticket al mostrador");
            yield return Ir(Disp("RAM")); j.PulsarAccion();
            yield return Ir(gt.portatil);
            Comprobar(j.Mirando == gt.portatil, $"ve el portátil del mostrador (mira a {NombreMirando})");
            j.PulsarAccion();
            yield return Reparar(gt.portatil);
            yield return null;
            Comprobar(!gt.TicketActivo && gt.Atendidos == 1, "repara el portátil y cierra el ticket");
            if (j.Lleva) { yield return Ir(reciclajeCerca()); j.PulsarAccion(); }

            // --- jefe y becario ---
            var jefe = FindObjectsByType<Jefe>(FindObjectsInactive.Include).FirstOrDefault();
            if (jefe) { jefe.gameObject.SetActive(true); yield return null; gp.Sumar(100); /* con 0 puntos no puede quitar */ int p0 = gp.Puntos, b0 = jefe.Broncas; jefe.Bronca("SRV-X"); Comprobar(jefe.Broncas > b0 && gp.Puntos < p0, $"el jefe echa la bronca y quita puntos ({p0} -> {gp.Puntos})"); }
            else Comprobar(false, "hay jefe");
            var bec = FindObjectsByType<Becario>(FindObjectsInactive.Include).FirstOrDefault();
            if (bec) { bec.gameObject.SetActive(true); yield return null; bec.Travesura(); Comprobar(bec.Travesuras == 1, "el becario hace de las suyas"); }
            else Comprobar(false, "hay becario");

            // --- pizarra de tareas: se cuelga el PC y hay que buscar el pendrive en la caja ---
            ManosLibres();
            var gpz = GestorPizarra.Instancia;
            Comprobar(gpz && gpz.Ordenador && gpz.Caja, "hay pizarra con su ordenador y la caja de material");
            if (gpz && gpz.Ordenador && gpz.Caja)
            {
                gpz.Ordenador.Colgar();
                Comprobar(gpz.Colgada && gpz.Caja.TienePendrive && gpz.Caja.Cantidad >= 5, $"se cuelga y la caja se llena con el pendrive dentro ({gpz.Caja.Cantidad} cosas)");
                int sacadas = 0;
                while (Lleva != GestorPizarra.Pendrive.nombre && gpz.Caja.Cantidad > 0 && sacadas < 10)
                {
                    if (j.Lleva) { j.SoltarAlSuelo(); foreach (var e in FindObjectsByType<EnSuelo>()) Destroy(e.gameObject); }
                    yield return Ir(gpz.Caja); j.PulsarAccion(); sacadas++;
                    yield return null;
                }
                Comprobar(Lleva == GestorPizarra.Pendrive.nombre && sacadas >= 2, $"rebusca en la caja hasta dar con el pendrive ({sacadas} intentos)");
                yield return Ir(gpz.Ordenador); j.PulsarAccion();
                Comprobar(gpz.Ordenador.TienePendrive && !j.Lleva, $"mete el pendrive en el PC (mira a {NombreMirando})");
                int pAntes = gp.Puntos;
                float lp = Time.time + 6f;
                while (gpz.Colgada && Time.time < lp) { j.MantenerTrabajo(Time.deltaTime); yield return null; }
                Comprobar(!gpz.Colgada && gp.Puntos > pAntes, "restaura la copia y la pizarra vuelve");
            }

            // --- tienda, sonido y pantallas ---
            Comprobar(TallerInformatico.Progreso.Precio(TallerInformatico.Progreso.Mejora.Zapatillas) > 0, "la tienda tiene precios");
            Comprobar(GestorSonido.Instancia && GestorSonido.Instancia.Clip(GestorSonido.Sonido.Alarma), "hay sonidos generados");
            Comprobar(FindObjectsByType<PantallaGrafica>().Length == 3, "las 3 pantallas del puesto de control dibujan gráficas");
            yield return new WaitForSeconds(0.5f);
            cc.enabled = false; j.transform.position = new Vector3(4.8f, 0, 4.4f); cc.enabled = true;
            j.MirarA(new Vector3(9f, 1.2f, 4.4f));
            yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot("Temp/captura_novedades.png");
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>Busca en el suelo una franja libre de 3,5 m hacia +z (para el charco y el cable).</summary>
        Vector3 PasilloLibre()
        {
            var cc = j.GetComponent<Collider>();
            for (float z = -6f; z <= 6f; z += 0.5f)
                for (float x = -12f; x <= 12f; x += 0.5f)
                {
                    var c = new Vector3(x, 1.0f, z + 1.6f);
                    bool ok = true;
                    foreach (var h in Physics.OverlapBox(c, new Vector3(0.7f, 0.85f, 2.0f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                        if (h != cc && !h.GetComponentInParent<Jugador>()) { ok = false; break; }
                    // y además, mirando desde arriba en toda la franja, que lo primero que se toque sea el suelo (no una mesa)
                    for (float dx = -0.6f; ok && dx <= 0.61f; dx += 0.3f)
                        for (float dz = -0.4f; ok && dz <= 3.6f; dz += 0.25f)
                            if (!Physics.Raycast(new Vector3(x + dx, 3f, z + dz), Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore) || hit.point.y > 0.15f) ok = false;
                    if (ok) return new Vector3(x, 0, z);
                }
            return new Vector3(2.4f, 0, -0.6f);
        }

        Estacion reciclajeCerca()
        {
            Papelera mejor = null; float d = float.MaxValue;
            foreach (var p in FindObjectsByType<Papelera>()) { float x = Vector3.Distance(p.transform.position, j.transform.position); if (x < d) { d = x; mejor = p; } }
            return mejor;
        }

        /// <summary>Coloca al jugador delante de la estación mirándola (como si hubiera ido andando).</summary>
        IEnumerator Ir(Estacion e)
        {
            var cc = j.GetComponent<CharacterController>();
            cc.enabled = false;
            var p = e.PuntoDeUso; p.y = j.transform.position.y;
            j.transform.position = p;
            cc.enabled = true;
            var b = e.GetComponent<Collider>().bounds;
            float yMira = b.min.y > 1.6f ? b.center.y : Mathf.Min(b.max.y - 0.05f, 1.3f);
            j.MirarA(new Vector3(b.center.x, yMira, b.center.z));
            yield return new WaitForFixedUpdate();
            yield return null;
            j.BuscarEstacion();
            if (j.Mirando != e) log.AppendLine($"AVISO al ir a {e.name} {e.transform.position}: esta en {j.transform.position} y ve {NombreMirando}");
        }

        /// <summary>Quita lo que lleve en la mano para que un fallo no arrastre a las pruebas siguientes.</summary>
        void ManosLibres()
        {
            if (!j.Lleva) return;
            log.AppendLine($"(suelta {Lleva} antes de seguir)");
            j.SoltarAlSuelo();
            foreach (var s in FindObjectsByType<EnSuelo>()) Destroy(s.gameObject);
        }

        IEnumerator Reparar(Servidor s, float maxSeg = 8f, System.Func<bool> hasta = null)
        {
            float limite = Time.time + maxSeg;
            hasta ??= () => !s.Roto;
            while (!hasta() && Time.time < limite) { j.MantenerTrabajo(Time.deltaTime); yield return null; }
        }

        IEnumerator Esperar(System.Func<bool> cond, float maxSeg)
        {
            float limite = Time.time + maxSeg;
            while (!cond() && Time.time < limite) yield return null;
            if (cond() && maxSeg > 0) yield return null;
        }

        void Terminar()
        {
            if (terminada) return;
            terminada = true;
            Time.timeScale = 1f;
            log.Insert(0, $"RESULTADO: {aciertos} bien, {fallos} fallos\n");
            System.IO.File.WriteAllText(Resultado, log.ToString());
            Debug.Log($"[Prueba] Terminada: {aciertos} bien, {fallos} fallos");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
