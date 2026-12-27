using System.Collections;
using System.Linq;
using System.Text;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Prueba sin ventana de lo nuevo: TallerInformatico.exe -batchmode -nographics -prueba-novedades resultado.txt
    /// Pone todas las cinemáticas, tira a alguien al suelo de un piezazo y cierra el juego.
    /// </summary>
    public class PruebaNovedades : MonoBehaviour
    {
        readonly StringBuilder log = new StringBuilder();
        string salida; int fallos;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Arrancar()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-prueba-novedades");
            if (i < 0 || i + 1 >= a.Length) return;
            new GameObject("Prueba de novedades").AddComponent<PruebaNovedades>().salida = a[i + 1];
        }

        void OnEnable() => Application.logMessageReceived += AlLog;
        void OnDisable() => Application.logMessageReceived -= AlLog;
        void AlLog(string m, string pila, LogType t)
        {
            if (t == LogType.Log || t == LogType.Warning) return;
            fallos++; log.AppendLine("ERROR " + m + "\n   " + string.Join(" | ", (pila ?? "").Split('\n').Take(3)));
        }
        void Mira(bool ok, string que) { if (!ok) fallos++; log.AppendLine((ok ? "OK    " : "FALLO ") + que); System.IO.File.WriteAllText(salida, log.ToString()); }

        IEnumerator Start()
        {
            AudioListener.volume = 0; Application.runInBackground = true; Application.targetFrameRate = 60;
            yield return null; yield return null;
            var gp = GestorPartida.Instancia; var j = Jugador.Local;
            var args = System.Environment.GetCommandLineArgs(); int ip = System.Array.IndexOf(args, "-prueba-parte"); string parte = ip >= 0 && ip + 1 < args.Length ? args[ip + 1] : null;
            if (parte == "anfitrion" || parte == "cliente")
            {
                DontDestroyOnLoad(gameObject);
                yield return parte == "cliente" ? RedCliente() : RedAnfitrion();
                log.AppendLine($"--- {fallos} fallos"); System.IO.File.WriteAllText(salida, log.ToString());
                Application.Quit(fallos == 0 ? 0 : 1); yield break;
            }
            if (parte == "reparto" || parte == "repartoA" || parte == "repartoC")
            {
                DontDestroyOnLoad(gameObject); yield return Reparte(parte);
                log.AppendLine($"--- {fallos} fallos"); System.IO.File.WriteAllText(salida, log.ToString());
                Application.Quit(fallos == 0 ? 0 : 1); yield break;
            }
            int personaje = j.GetComponent<ModelosJugador>().Actual, mascara = j.camara.cullingMask;
            Time.timeScale = 2.5f;
            // «-prueba-parte cine|golpe|turnos» hace solo esa parte, para poder lanzarlas a la vez
            foreach (var c in ModoCine.Cartelera)
            {
                if (parte != null && parte != "cine") break;
                if (c.peli == ModoCine.Peli.Intro) continue;   // solo es dibujo y sonido
                int antes = fallos; float ini = Time.realtimeSinceStartup;
                ModoCine.Ver(c.peli);
                yield return null;
                bool empieza = ModoCine.EnMarcha;
                while (ModoCine.EnMarcha && Time.realtimeSinceStartup - ini < 40) yield return null;
                yield return null;
                Mira(empieza && !ModoCine.EnMarcha && fallos == antes, $"cine: {c.titulo} empieza y acaba sin errores ({Time.realtimeSinceStartup - ini:0.0} s)");
            }
            Time.timeScale = 1;
            Mira(j.GetComponent<ModelosJugador>().Actual == personaje && j.camara.cullingMask == mascara && !GameObject.Find("Doble"), "después del cine todo queda como estaba");

            if (parte == null || parte == "golpe") yield return Golpe(gp, j);
            if (parte == null || parte == "turnos") yield return Turnos(gp);
            log.AppendLine($"--- {fallos} fallos"); System.IO.File.WriteAllText(salida, log.ToString());
            Application.Quit(fallos == 0 ? 0 : 1);
        }

        // ------------------------------------------------------------------ dos copias del juego en este ordenador
        IEnumerator Hasta(System.Func<bool> listo, float seg) { float t0 = Time.realtimeSinceStartup; while (!listo() && Time.realtimeSinceStartup - t0 < seg) yield return null; }
        static Jugador Otro => Jugador.Todos.FirstOrDefault(x => x && x != Jugador.Local && x.red);

        /// <summary>Una ronda de «Reparto loco» conducida por un robot: solo o entre dos copias del juego.</summary>
        IEnumerator Reparte(string parte)
        {
            bool red = parte != "reparto";
            if (parte == "repartoA") { Mira(Red.CrearPartida(true), "crea la partida"); yield return Hasta(() => Otro && Otro.red.IsSpawned, 40); Mira(Otro, "entra el segundo jugador"); if (!Otro) yield break; yield return new WaitForSecondsRealtime(2); }
            if (parte == "repartoC") { yield return new WaitForSecondsRealtime(4); Red.Unirse("127.0.0.1"); yield return Hasta(() => Red.Conectado && Jugador.Local && Jugador.Local.red && Jugador.Local.red.IsSpawned, 30); Mira(Red.Conectado, "conectado"); if (!Red.Conectado) yield break; }
            var gp = GestorPartida.Instancia; int record = Reparto.Record;
            if (parte != "repartoC") gp.ElegirNivel(GestorPartida.IndiceReparto);
            yield return Hasta(() => (gp = GestorPartida.Instancia) && gp.EsReparto && Reparto.Activo, 25); Mira(Reparto.Activo && Mapas.EnCiudad && Ciudad.Instancia && Ciudad.Dentro, "empieza en la ciudad"); if (!Reparto.Activo) yield break;
            var re = Reparto.Instancia; var j = Jugador.Local; yield return Hasta(() => RepartoIntro.EnMarcha, 5); Mira(RepartoIntro.EnMarcha, "sale la intro"); yield return new WaitForSecondsRealtime(1.5f);
            if (!red) { gp.SaltarIntro(); yield return null; yield return null; Mira(!RepartoIntro.EnMarcha && gp.CuentaAtrasRestante <= 3.2f, "se puede saltar"); }
            yield return Hasta(() => gp.Jugando, 25); Mira(gp.Jugando, "se da la salida"); var f = Furgo.De(j); Mira(f, "tiene su furgoneta"); if (!f) yield break;
            Mira(Furgo.Todas.Count(x => x && !x.DeCine) == (red ? 2 : 1), $"furgonetas: {Furgo.Todas.Count(x => x && !x.DeCine)}"); Mira(re.Todos.Count >= 4, $"encargos al empezar: {re.Todos.Count}");
            if (!red) Time.timeScale = 3; var robot = PilotoReparto.Pon(); int dinero = Progreso.Dinero, antes = fallos; bool caido = false, escena = false, levantado = false; float ini = Time.time, tope = red ? 150 : 500; var otro = red && Otro ? Otro.transform.position : Vector3.zero; float movido = 0;
            while (gp.Jugando && Time.time - ini < tope)
            {
                caido |= re.CentroCaido; if (caido && !re.CentroCaido) levantado = true; escena |= CentroPatasArriba.EscenaDe(f); if (red && Otro) { movido += Mathf.Min(5, Vector3.Distance(otro, Otro.transform.position)); otro = Otro.transform.position; }
                if (Time.time - ini > tope - 1 && Red.Simula) gp.DarTiempo(-999); yield return null;
            }
            Time.timeScale = 1; yield return Hasta(() => gp.Fase == GestorPartida.Estado.Fin, 15); yield return new WaitForSecondsRealtime(1.5f); Jugador.Piloto = null;
            Mira(gp.Fase == GestorPartida.Estado.Fin, "acaba solo"); Mira(fallos == antes, "sin errores mientras se juega"); Mira(re.Entregas > 0 && re.Euros > 0, $"entregas {re.Entregas}, perdidas {re.Perdidas}, {re.Euros} € (carné {Reparto.Letras[Reparto.Nota(re.Euros)]}) en {gp.Aguantado:0} s"); log.AppendLine("      robot: " + robot); log.AppendLine("      golpes:" + robot.Donde);
            Mira(caido, "se cae el centro de datos"); log.AppendLine($"      levantado {levantado}, con escena propia {escena}"); if (red) { Mira(re.Cuentas.Count == 2, $"cuentas: {string.Join(", ", re.Cuentas.Select(c => $"{c.id}: {c.euros} € y {c.entregas} entregas"))}"); Mira(movido > 40, $"la furgoneta del otro se mueve ({movido:0} m)"); Mira(re.Cuentas.Sum(c => c.euros) == re.Euros, "las cuentas suman el total"); }
            log.AppendLine($"      dinero {dinero} -> {Progreso.Dinero}, paga {re.Paga()}"); Mira(Progreso.Dinero == dinero + re.Paga() || red && Progreso.Dinero > dinero, $"cobra {re.Paga()} €");   // las dos copias comparten el dinero guardado
            if (parte == "repartoA") yield return Hasta(() => !Otro, 15); else if (parte == "repartoC") yield return new WaitForSecondsRealtime(3);
            Progreso.Dinero = dinero; if (Reparto.Record != record) { if (record > 0) PlayerPrefs.SetInt("Taller.reparto.mejor", record); else PlayerPrefs.DeleteKey("Taller.reparto.mejor"); } PlayerPrefs.Save();
        }

        IEnumerator RedAnfitrion()
        {
            Mira(Red.CrearPartida(true), "crea la partida");
            yield return Hasta(() => Otro && Otro.red.IsSpawned, 40); Mira(Otro, "entra el segundo jugador"); if (!Otro) yield break;
            yield return Hasta(() => Otro.red.listo.Value, 15); Mira(Otro.red.listo.Value, "le llega su «estoy listo»");
            yield return Hasta(() => Red.Retardo(Otro) >= 0, 3); Mira(Red.Retardo(Otro) >= 0, $"se sabe su retardo ({Red.Retardo(Otro)} ms)");
            var gp = GestorPartida.Instancia; gp.ElegirNivel(GestorPartida.IndiceReto); gp.EmpezarYa();
            GestorAverias.Instancia.pausado = true; GestorSucesos.Instancia.pausado = true; PowerUps.Instancia.pausado = true;
            foreach (var x in FindObjectsByType<Jefe>()) x.gameObject.SetActive(false);
            System.IO.File.WriteAllText(salida + ".reglas", $"{(int)Modificadores.Activos}");
            yield return new WaitForSeconds(3);
            Mira(Otro.Tumbar(Jugador.Local, Vector3.forward, null), "tumba al otro jugador");
            yield return new WaitForSeconds(4);
            var def = FindObjectsByType<Dispensador>().First(d => d.objeto && !d.objeto.solidoEnSuelo).objeto;
            Otro.Coger(Objeto.Crear(def, Otro.transform.position)); Mira(Otro.Lleva, "el otro jugador tiene una pieza");
            yield return Hasta(() => !Otro.Lleva, 12); Mira(!Otro.Lleva, "y la lanza él desde su ordenador");
            yield return Hasta(() => !FindAnyObjectByType<PiezaVoladora>() && FindObjectsByType<EnSuelo>().Any(s => s.Contenido && s.Contenido.Def == def), 8);
            Mira(FindObjectsByType<EnSuelo>().Any(s => s.Contenido && s.Contenido.Def == def), "la pieza lanzada acaba en el suelo");
            yield return Hasta(() => !Otro, 20); Mira(!Otro, "el otro jugador sale sin problemas");
        }

        IEnumerator RedCliente()
        {
            yield return new WaitForSecondsRealtime(4);
            Mira(Red.Unirse("127.0.0.1"), "se une");
            yield return Hasta(() => Red.Conectado && Jugador.Local && Jugador.Local.red && Jugador.Local.red.IsSpawned, 30); Mira(Red.Conectado, "conectado");
            if (!Red.Conectado) yield break;
            Jugador.Local.red.listo.Value = true;
            GestorPartida gp = null; yield return Hasta(() => (gp = GestorPartida.Instancia) && gp.Jugando, 25);
            Mira(gp && gp.Jugando && gp.EsReto, "le llega el reto del día");
            var reglas = GestorPartida.ReglasDelDia(GestorPartida.Hoy); Mira(Modificadores.Activos == reglas, $"con las mismas reglas ({Modificadores.Activos})");
            var j = Jugador.Local; yield return Hasta(() => j.Tumbado, 10); Mira(j.Tumbado, "lo tumban desde el otro ordenador");
            yield return Hasta(() => !j.Tumbado, 6); Mira(!j.Tumbado, "se levanta");
            yield return Hasta(() => j.Lleva, 8); Mira(j.Lleva, "ve la pieza en su mano");
            yield return new WaitForSeconds(0.5f); j.Lanzar();
            yield return Hasta(() => !j.Lleva, 5); Mira(!j.Lleva, "la lanza");
            yield return new WaitForSeconds(5); Mira(Red.Conectado, "sigue conectado al acabar");
        }

        IEnumerator Golpe(GestorPartida gp, Jugador j)
        {
            GestorAverias.Instancia.pausado = true; GestorSucesos.Instancia.pausado = true; PowerUps.Instancia.pausado = true;
            gp.EmpezarYa(); yield return null;
            foreach (var x in FindObjectsByType<Jefe>()) x.gameObject.SetActive(false);
            var def = FindObjectsByType<Dispensador>().First(d => d.objeto && !d.objeto.solidoEnSuelo).objeto;
            var go = Instantiate(j.gameObject, j.transform.position, Quaternion.identity); var otro = go.GetComponent<Jugador>();
            foreach (var c in go.GetComponentsInChildren<Camera>()) c.enabled = false;
            foreach (var l in go.GetComponentsInChildren<AudioListener>()) l.enabled = false;
            otro.numeroLocal = 1; yield return null; yield return null;
            // un hueco despejado de 4 m
            Vector3 a = j.transform.position, dir = Vector3.forward; bool sitio = false;
            for (int n = 0; n < 24 && !sitio; n++)
            {
                dir = Quaternion.Euler(0, n * 15, 0) * Vector3.forward;
                sitio = !Physics.SphereCast(a + Vector3.up * 1.2f + dir * 0.5f, 0.35f, dir, out _, 4f, ~0, QueryTriggerInteraction.Ignore);
            }
            Mira(sitio, "hay sitio para la prueba del piezazo");
            void Colocar()
            {
                var cc = otro.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
                otro.transform.SetPositionAndRotation(a + dir * 3.2f, Quaternion.LookRotation(-dir)); if (cc) cc.enabled = true;
                j.transform.rotation = Quaternion.LookRotation(dir); Physics.SyncTransforms();
            }
            Colocar();
            var modelo = otro.animator.transform; var pose = modelo.localRotation;
            j.Coger(Objeto.Crear(def, a)); otro.Coger(Objeto.Crear(def, a));
            Mira(j.Lleva && otro.Lleva && j.PuedeLanzar, "los dos llevan una pieza");
            j.vistaCenital = true; j.Lanzar();
            Mira(!j.Lleva && FindAnyObjectByType<PiezaVoladora>(), "la pieza sale volando");
            float t0 = Time.time; while (!otro.Tumbado && Time.time - t0 < 2) yield return null;
            Mira(otro.Tumbado, $"el piezazo en la cabeza lo tira al suelo ({Time.time - t0:0.00} s)");
            Mira(j.StatPiezazos == 1 && !otro.Lleva, "cuenta para el que lo tira y al otro se le cae lo que llevaba");
            yield return new WaitForSeconds(0.9f);
            Mira(Quaternion.Angle(pose, modelo.localRotation) > 60 && !otro.Tumbar(j, dir, null), "está tumbado y en el suelo no se le puede volver a tirar");
            t0 = Time.time; while (otro.Tumbado && Time.time - t0 < 4) yield return null;
            yield return null;
            Mira(!otro.Tumbado && Quaternion.Angle(pose, modelo.localRotation) < 1, "se levanta y queda derecho");
            yield return new WaitForSeconds(1.5f);
            t0 = Time.time; while (FindAnyObjectByType<PiezaVoladora>() && Time.time - t0 < 4) yield return null;
            var caidas = FindObjectsByType<EnSuelo>(); var vuela = FindAnyObjectByType<PiezaVoladora>();
            Mira(!vuela && caidas.Count(s => s.transform.position.y < 1f) >= 2, "las dos piezas acaban en el suelo o en una mesa baja, para recogerlas" + $" (en el aire: {(vuela ? vuela.transform.position.ToString() : "ninguna")}; en el suelo: {string.Join(" ", caidas.Select(s => s.name + " " + s.transform.position))}; tirador {a}; en la mano: {(bool)j.Lleva} {(bool)otro.Lleva})");
            Destroy(go); yield return null;
        }

        IEnumerator Turnos(GestorPartida gp)
        {
            // cada turno, el de la lista y los especiales: empieza, pasan averías y no da errores
            var turnos = Enumerable.Range(0, gp.niveles.Count).Concat(new[] { GestorPartida.IndiceContrarreloj, GestorPartida.IndiceInfinito, GestorPartida.IndiceReto, GestorPartida.IndiceRelajado });
            foreach (int k in turnos)
            {
                int antes = fallos; GestorAverias.Instancia.pausado = false;
                foreach (var s in GestorAverias.Instancia.Equipos) if (s.Roto) s.Resetear();   // en el juego la sala se carga de nuevo; aquí no
                gp.CambiarUptime(100);
                gp.ElegirNivel(k); gp.EmpezarYa(); int averias = 0; Time.timeScale = 6;
                void Cuenta(Servidor s, AveriaDef d) => averias++;
                GestorAverias.Instancia.AlAveriar += Cuenta;
                float r0 = gp.Restante, t1 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t1 < 5) yield return null;
                GestorAverias.Instancia.AlAveriar -= Cuenta; Time.timeScale = 1;
                Mira(gp.Jugando && gp.NivelActual && averias > 0 && gp.Restante != r0 && fallos == antes, $"turno {k} «{gp.NivelActual.nombre}»: {averias} averías, uptime {gp.Uptime:0}, reglas {Modificadores.Activos}");
                if (k == GestorPartida.IndiceRelajado) { gp.CambiarUptime(-500); Mira(gp.Jugando, "en el tranquilo la sala no se cae"); }
            }
            Mira(Retos.DeLaSemana.Count == 3 && GestorPartida.NivelReto(5).novedades == GestorPartida.NivelReto(5).novedades && GestorPartida.ReglasDelDia(5) != 0, "misiones de la semana y reglas del día");
        }
    }
}
