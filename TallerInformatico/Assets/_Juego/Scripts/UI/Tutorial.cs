using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// El nivel del tutorial (<see cref="GestorPartida.NivelTutorial"/>). Es opcional: se elige como un turno más, no lleva reloj ni da estrellas.
    /// Cada jugador hace sus pasos con sus propios equipos, así que en el multijugador nadie espera a nadie. El anfitrión rompe el que le toca a
    /// cada uno; los demás ordenadores siguen los pasos mirando lo que ya les llega de la partida (qué está roto y quién lleva qué).
    /// Una columna de luz marca adónde ir y T da un paso por hecho.
    /// </summary>
    public class Tutorial : MonoBehaviour
    {
        public static Tutorial Instancia { get; private set; }

        public enum Paso { Moverse, Ver, Coger, Reparar, Tirar, Preparar, Limpiar, Fuego, Bailar, Listo }
        public const int Pasos = (int)Paso.Listo;
        public const KeyCode TeclaSaltar = KeyCode.T;

        /// <summary>Por dónde va cada uno. Los dos de una misma pantalla van juntos: vale lo que haga cualquiera.</summary>
        public class Alumno
        {
            public readonly List<Jugador> quienes = new List<Jugador>(2);
            public ulong id;
            public Paso paso;
            /// <summary>Cuándo empezó este paso.</summary>
            public float desde;
            internal float andado, sano, bailado;
            internal bool grabando;
        }
        public readonly List<Alumno> Alumnos = new List<Alumno>();
        /// <summary>El de este ordenador (null fuera del tutorial).</summary>
        public Alumno Yo { get; private set; }

        /// <summary>El equipo que le toca ahora al de este ordenador, o null.</summary>
        public Servidor Equipo => Yo == null ? null
            : Yo.paso >= Paso.Ver && Yo.paso <= Paso.Reparar ? EquipoDe(Yo, 0)
            : Yo.paso == Paso.Preparar || Yo.paso == Paso.Limpiar ? EquipoDe(Yo, 1)
            : Yo.paso == Paso.Fuego ? EquipoDe(Yo, 2) : null;

        const string AveriaPieza = "RAM dañada", AveriaVirus = "Virus", AveriaTrasFuego = "Cable suelto";
        const string Pieza = "RAM", UsbVacio = "USB vacío", UsbListo = "USB de seguridad";
        const float Andar = 4f, Mirar = 4.5f, Baile = 5f, BaileMaximo = 45f, TiempoMinimo = 0.35f;

        Transform columna, flecha;
        float reponer, acabados;

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (!gp || !gp.EsTutorial || !gp.Jugando || !GestorAverias.Instancia)
            {
                Senalar(null);
                if (!gp || !gp.EsTutorial) { Alumnos.Clear(); Yo = null; }
                return;
            }
            Apuntar();
            foreach (var a in Alumnos) Seguir(a, Time.deltaTime);
            if (Red.Simula) Cuidar(gp);
            if (Yo == null) { Senalar(null); return; }
            if (gp.ControlActivo && Input.GetKeyDown(TeclaSaltar)) PedirSaltar();
            Senalar(Destino(Yo));
        }

        /// <summary>Uno por ordenador: entran al aparecer y salen al irse.</summary>
        void Apuntar()
        {
            for (int i = Alumnos.Count - 1; i >= 0; i--)
            {
                var a = Alumnos[i];
                a.quienes.RemoveAll(j => !j);
                if (a.quienes.Count > 0) continue;
                if (Red.Simula) for (int v = 0; v < 3; v++) { var e = EquipoDe(a, v); if (e && e.Roto) e.Resetear(); }   // lo que dejó a medias
                Alumnos.RemoveAt(i);
                if (a == Yo) Yo = null;
            }
            foreach (var j in Jugador.Todos)
            {
                if (!j || (j.red && !j.red.IsSpawned)) continue;
                ulong id = j.red ? j.red.OwnerClientId : 0;
                var a = Alumnos.Find(x => x.id == id);
                if (a == null) Alumnos.Add(a = new Alumno { id = id, desde = Time.time, andado = float.MaxValue });
                if (!a.quienes.Contains(j)) a.quienes.Add(j);
                if (j.EsPropio) Yo = a;
            }
        }

        // ------------------------------------------------------------------ los pasos
        /// <summary>
        /// Los cambios de avería los decide el anfitrión (al romper el equipo siguiente); el resto son condiciones que duran, para que
        /// todos los ordenadores lleguen a lo mismo aunque vean las cosas con algo de retraso.
        /// </summary>
        void Seguir(Alumno a, float dt)
        {
            var antes = a.paso;
            float t = Time.time - a.desde;
            Servidor ram = EquipoDe(a, 0), virus = EquipoDe(a, 1), fuego = EquipoDe(a, 2);
            if (!ram || !virus || !fuego) { a.paso = Paso.Listo; return; }
            switch (a.paso)
            {
                case Paso.Moverse:
                    float m = 0; foreach (var j in a.quienes) m += j.MetrosTotal;
                    a.andado = Mathf.Min(a.andado, m);   // en red, los metros vienen de antes
                    if (m - a.andado > Andar) Romper(a, ram, AveriaPieza, Paso.Tirar);
                    break;
                case Paso.Ver:
                case Paso.Coger:
                case Paso.Reparar:
                    if (!ram.Roto) a.paso = Paso.Tirar;
                    else if (ram.PiezaPuesta || Lleva(a, Pieza)) a.paso = Paso.Reparar;
                    else if (a.paso == Paso.Ver) { if (t > 1.5f && Distancia(a, ram) < Mirar) a.paso = Paso.Coger; }
                    else if (t > 1f) a.paso = Paso.Coger;   // la ha soltado por ahí
                    break;
                case Paso.Tirar:
                    if (t > 0.8f && !LlevaRota(a)) Romper(a, virus, AveriaVirus, Paso.Bailar);
                    break;
                case Paso.Preparar:
                case Paso.Limpiar:
                    if (Lleva(a, UsbVacio)) a.grabando = true;
                    if (!virus.Roto) { if ((a.sano += dt) > 1.2f) Quemar(a, fuego); }
                    else if (Lleva(a, UsbListo)) a.paso = Paso.Limpiar;
                    break;
                case Paso.Fuego:
                    if (!fuego.Roto) a.paso = Paso.Bailar;
                    break;
                case Paso.Bailar:
                    foreach (var j in a.quienes) if (j.Baile > 0) { a.bailado += dt; break; }
                    if (a.bailado > Baile || t > BaileMaximo) a.paso = Paso.Listo;
                    break;
            }
            // lo que ya se ve roto manda: así avanzan los ordenadores que no son el del anfitrión
            if (a.paso < Paso.Ver && ram.Roto) a.paso = Paso.Ver;
            if (a.paso < Paso.Preparar && virus.Roto) a.paso = Paso.Preparar;
            if (a.paso < Paso.Fuego && fuego.Roto) a.paso = Paso.Fuego;
            if (a.paso != antes) Cambiado(a, antes);
        }

        void Cambiado(Alumno a, Paso antes)
        {
            a.desde = Time.time; a.sano = 0;
            if (a != Yo) return;
            if (a.paso > antes) GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Pitido);
            if (a.paso == Paso.Listo) { Opciones.TutorialHecho = true; PlayerPrefs.Save(); }
        }

        /// <summary>Lo que hace el anfitrión por todos: que nada se caiga, que no falten piezas y acabar cuando acaban todos.</summary>
        void Cuidar(GestorPartida gp)
        {
            bool todos = Alumnos.Count > 0;
            foreach (var a in Alumnos)
            {
                if (a.paso != Paso.Listo) todos = false;
                for (int v = 0; v < 3; v++)
                {
                    // el aro baja, para que se vea, pero no llega al final
                    var e = EquipoDe(a, v);
                    if (e && e.Estado == Servidor.EstadoServidor.Averiado && e.FraccionRestante < TiempoMinimo) e.ForzarRestante(e.Averia.tiempoLimite * TiempoMinimo);
                }
            }
            acabados = todos ? acabados + Time.deltaTime : 0;
            if (acabados > 1.2f) { gp.AcabarTutorial(); return; }
            if (Time.time < reponer) return;
            reponer = Time.time + 1f;
            foreach (var d in FindObjectsByType<Dispensador>()) if (d.existencias < 2) d.Rellenar(2);
        }

        /// <summary>T: este paso, por hecho. En la partida de otro lo hace el anfitrión.</summary>
        void PedirSaltar()
        {
            if (!Red.EsCliente) { Saltar(Yo); return; }
            Yo.quienes[0].red.Pedir(Red.Accion.SaltarPaso, 0);
            if (Yo.paso == Paso.Bailar) { Yo.paso = Paso.Listo; Cambiado(Yo, Paso.Bailar); }   // en este paso no se rompe nada que lo cuente
        }

        /// <summary>Lo ha pedido un jugador desde su ordenador.</summary>
        public void Saltar(Jugador j)
        {
            var a = Alumnos.Find(x => x.quienes.Contains(j));
            if (a != null && a.paso != Paso.Listo) Saltar(a);
        }

        void Saltar(Alumno a)
        {
            var antes = a.paso;
            Servidor ram = EquipoDe(a, 0), virus = EquipoDe(a, 1), fuego = EquipoDe(a, 2);
            switch (a.paso)
            {
                case Paso.Moverse: Romper(a, ram, AveriaPieza, Paso.Tirar); break;
                case Paso.Ver: case Paso.Coger: case Paso.Reparar: ram.Resetear(); a.paso = Paso.Tirar; break;
                case Paso.Tirar: Romper(a, virus, AveriaVirus, Paso.Bailar); break;
                case Paso.Preparar: case Paso.Limpiar: virus.Resetear(); Quemar(a, fuego); break;
                case Paso.Fuego: fuego.Resetear(); a.paso = Paso.Bailar; break;
                case Paso.Bailar: a.paso = Paso.Listo; break;
                case Paso.Listo: GestorPartida.Instancia.AcabarTutorial(); return;   // el anfitrión no quiere esperar a los demás
            }
            if (a.paso != antes) Cambiado(a, antes);
        }

        // ------------------------------------------------------------------ equipos y averías
        readonly List<Servidor> equipos = new List<Servidor>();
        /// <summary>
        /// El equipo de un alumno: tres seguidos para cada uno (pieza, virus y fuego). Sale del número de jugador y del nombre del
        /// equipo, así que en todos los ordenadores es el mismo.
        /// </summary>
        Servidor EquipoDe(Alumno a, int cual)
        {
            if (equipos.Count == 0)
            {
                foreach (var e in GestorAverias.Instancia.Equipos)
                    if (e && e.tipo == TipoDispositivo.Servidor && !e.escondido && !e.empiezaVacio) equipos.Add(e);
                equipos.Sort((x, y) => string.CompareOrdinal(x.nombreServidor, y.nombreServidor));
            }
            int grupos = equipos.Count / 3;
            return grupos == 0 ? null : equipos[(int)(a.id % (ulong)grupos) * 3 + cual];
        }

        /// <summary>Solo el anfitrión; a los demás les llega. Si esa avería ya no existe en el juego, se pasa al paso siguiente.</summary>
        void Romper(Alumno a, Servidor e, string averia, Paso siNoEsta)
        {
            if (!Red.Simula || e.Roto) return;
            var ga = GestorAverias.Instancia; var d = ga.averias.Find(x => x && x.nombre == averia);
            if (!d || !ga.Romper(e, d, true)) a.paso = siNoEsta;
        }

        void Quemar(Alumno a, Servidor e)
        {
            if (!Red.Simula || e.Roto) return;
            var ga = GestorAverias.Instancia;
            e.Incendiar(ga.averiaIncendio, ga.averias.Find(x => x && x.nombre == AveriaTrasFuego));
            if (!e.Roto) a.paso = Paso.Bailar;
        }

        static bool Lleva(Alumno a, string que)
        {
            foreach (var j in a.quienes)
            {
                if (j.Lleva && j.Lleva.Def.nombre == que) return true;
                if (j.ConCarrito) foreach (var o in j.Carga) if (o && o.Def.nombre == que) return true;
            }
            return false;
        }

        static bool LlevaRota(Alumno a)
        {
            foreach (var j in a.quienes) if (j.Lleva && j.Lleva.Def.esRoto) return true;
            return false;
        }

        static float Distancia(Alumno a, Component e)
        {
            float mejor = float.MaxValue;
            foreach (var j in a.quienes) { var d = j.transform.position - e.transform.position; d.y = 0; mejor = Mathf.Min(mejor, d.magnitude); }
            return mejor;
        }

        // ------------------------------------------------------------------ adónde ir
        Vector3? Destino(Alumno a)
        {
            switch (a.paso)
            {
                case Paso.Ver:
                case Paso.Reparar: return Delante(EquipoDe(a, 0));
                case Paso.Coger: return Cerca<Dispensador>(a, 0, d => Da(d, Pieza));
                case Paso.Tirar: return LlevaRota(a) ? Cerca<Papelera>(a, 0, p => true) : null;
                case Paso.Preparar:
                    if (Lleva(a, UsbVacio)) return Cerca<EstacionProceso>(a, 0, e => e.tipo == TipoEstacion.GrabarUSB && !e.Contenido) ?? Cerca<EstacionProceso>(a, 1, e => e.tipo == TipoEstacion.GrabarUSB);
                    return (a.grabando ? Cerca<EstacionProceso>(a, 2, e => e.tipo == TipoEstacion.GrabarUSB && e.Contenido) : null) ?? Cerca<Dispensador>(a, 3, d => Da(d, UsbVacio));
                case Paso.Limpiar:
                    // se le ha caído: primero, a por él
                    return Lleva(a, UsbListo) ? Delante(EquipoDe(a, 1)) : Cerca<EnSuelo>(a, 0, e => e.Contenido && e.Contenido.Def.nombre == UsbListo) ?? Delante(EquipoDe(a, 1));
                case Paso.Fuego:
                    var f = EquipoDe(a, 2); var extintor = GestorAverias.Instancia.averiaIncendio.pieza;
                    return !f.EnLlamas || Lleva(a, extintor.nombre) ? Delante(f) : Cerca<Dispensador>(a, 0, d => d.objeto == extintor);
            }
            return null;
        }

        static bool Da(Dispensador d, string que) => d.objeto && d.objeto.nombre == que;
        static Vector3 Delante(Servidor e) => e.transform.position - e.transform.forward * 0.9f;

        // buscar por toda la sala es lento: se guarda medio segundo
        readonly Dictionary<int, (float hasta, Vector3? donde)> buscado = new Dictionary<int, (float, Vector3?)>();
        Vector3? Cerca<T>(Alumno a, int cual, Func<T, bool> vale) where T : Estacion
        {
            int clave = (int)a.paso * 8 + cual;
            if (buscado.TryGetValue(clave, out var b) && Time.time < b.hasta) return b.donde;
            Vector3? donde = null; float mejor = float.MaxValue;
            foreach (var e in FindObjectsByType<T>())
            {
                if (!vale(e)) continue;
                float d = Distancia(a, e);
                if (d < mejor) { mejor = d; donde = e.transform.position; }
            }
            buscado[clave] = (Time.time + 0.5f, donde);
            return donde;
        }

        // ------------------------------------------------------------------ columna de luz y flecha
        void Senalar(Vector3? donde)
        {
            if (donde == null) { if (columna) columna.gameObject.SetActive(false); return; }
            if (!columna)
            {
                columna = new GameObject("Aquí (tutorial)").transform;
                var oro = Tema.Acento;
                var haz = Paleta.Forma(PrimitiveType.Cylinder, columna, new Vector3(0, 2.5f, 0), new Vector3(0.9f, 2.5f, 0.9f), oro).GetComponent<Renderer>();
                haz.shadowCastingMode = ShadowCastingMode.Off;
                var sh = Shader.Find("Sprites/Default");   // transparente y sin luces; ya va en el juego
                if (sh) haz.sharedMaterial = new Material(sh) { color = new Color(oro.r, oro.g, oro.b, 0.16f) }; else haz.enabled = false;
                var aro = Paleta.Forma(PrimitiveType.Cylinder, columna, new Vector3(0, 0.015f, 0), new Vector3(1.15f, 0.008f, 1.15f), oro).GetComponent<Renderer>();
                aro.sharedMaterial = Paleta.Luz(oro, 0.8f); aro.shadowCastingMode = ShadowCastingMode.Off;
                flecha = new GameObject("Flecha").transform; flecha.SetParent(columna, false);
                Paleta.Forma(PrimitiveType.Cube, flecha, new Vector3(0, 0.34f, 0), new Vector3(0.13f, 0.4f, 0.13f), oro).GetComponent<Renderer>().sharedMaterial = Paleta.Luz(oro, 0.8f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var p = Paleta.Forma(PrimitiveType.Cube, flecha, new Vector3(s * 0.12f, 0.12f, 0), new Vector3(0.13f, 0.4f, 0.13f), oro);
                    p.transform.localRotation = Quaternion.Euler(0, 0, s * -45); p.GetComponent<Renderer>().sharedMaterial = Paleta.Luz(oro, 0.8f);
                }
            }
            columna.gameObject.SetActive(true);
            columna.position = donde.Value;
            flecha.localPosition = new Vector3(0, 2.35f + 0.16f * Mathf.Sin(Time.time * 4f), 0); flecha.localRotation = Quaternion.Euler(0, Time.time * 80f, 0);
        }
    }
}
