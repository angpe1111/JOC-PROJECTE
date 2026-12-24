using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// Tutorial paso a paso la primera vez que se juega (y cuando se pide en Controles). Lleva de la mano por dos averías: una de
    /// pieza y otra que hay que preparar. Una columna de luz marca adónde ir. Mientras dura, el reloj del turno no corre y no se
    /// rompe nada más. T lo salta. Solo jugando en un ordenador: en red, la partida no espera.
    /// </summary>
    public class Tutorial : MonoBehaviour
    {
        public static Tutorial Instancia { get; private set; }
        /// <summary>¿Está en marcha? (el turno espera)</summary>
        public static bool Guiando => Instancia && Instancia.paso >= 0 && Instancia.paso < Textos.Length - 1;
        /// <summary>Lo ponen las pruebas automáticas, que necesitan que corra el reloj.</summary>
        public static bool Desactivado;
        int paso = -1;
        float tFinal, desde;

        static readonly string[] Textos =
        {
            "Muévete con WASD (o con la palanca del mando). La rueda del ratón acerca y aleja la cámara.",
            "Un servidor se ha averiado: tiene la RAM dañada. Sigue la columna de luz hasta el almacén y coge una RAM con E.",
            "Llévala al servidor averiado: encima, y en el minimapa, se ve la pieza que pide. Pulsa E para metérsela.",
            "Ahora mantén F (o el clic izquierdo) hasta que se cierre el aro.",
            "¡Reparado! Te has quedado con la pieza rota: tírala con E en una papelera verde de reciclaje.",
            "Otro servidor tiene un virus, y para eso hay que preparar un USB. Coge un USB vacío del almacén.",
            "Déjalo con E en la mesa de Grabar USB y espera a que termine. Luego recógelo.",
            "Con el USB de seguridad en la mano, mantén F en el servidor. Las herramientas no se gastan.",
            "¡Listo! Si algo arde, coge un extintor. Si faltan piezas, pídelas al encargado del muelle. Empieza el turno: suerte.",
        };

        /// <summary>Texto del paso actual o null.</summary>
        public string Texto => paso >= 0 && paso < Textos.Length ? Textos[paso] : null;
        public int Paso => paso;
        public int Pasos => Textos.Length;

        Servidor equipo;
        Transform columna, flecha;
        bool pausaAverias, pausaSucesos;

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Update()
        {
            var gp = GestorPartida.Instancia; var ga = GestorAverias.Instancia;
            var j = Jugador.Local;
            if (!gp || !j || !ga) return;
            if (paso < 0)
            {
                if (gp.Jugando && !Opciones.TutorialHecho && !Desactivado && !Red.Activa) Empezar();
                return;
            }
            if (paso >= Textos.Length) return;
            if (Input.GetKeyDown(KeyCode.T) || gp.Fase == GestorPartida.Estado.Fin || Red.Activa) { Terminar(); return; }
            var antes = paso;
            switch (paso)
            {
                case 0: if (j.StatMetros > 4f && Romper("RAM dañada")) paso++; break;
                case 1: if (Lleva(j, "RAM")) paso++; else if (equipo && equipo.PiezaPuesta && !equipo.Averia) paso++; break;
                case 2: if (!equipo || !equipo.Roto) paso = 4; else if (equipo.PiezaPuesta) paso++; else if (!j.Lleva && Time.time - desde > 1f) paso = 1; break;
                case 3: if (!equipo || !equipo.Roto) paso++; break;
                case 4: if ((!j.Lleva || !j.Lleva.Def.esRoto) && Time.time - desde > 0.6f && Romper("Virus")) paso++; break;
                case 5: if (Lleva(j, "USB vacío")) paso++; else if (Lleva(j, "USB de seguridad")) paso = 7; break;
                case 6: if (Lleva(j, "USB de seguridad")) paso++; break;
                case 7: if (!equipo || !equipo.Roto) { paso++; tFinal = 8f; Soltar(); } break;
                case 8: if ((tFinal -= Time.deltaTime) <= 0) Terminar(); break;
            }
            if (paso != antes) { desde = Time.time; if (paso > antes) GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Pitido); }
            if (equipo && equipo.Estado == Servidor.EstadoServidor.Averiado) equipo.ForzarRestante(equipo.Averia.tiempoLimite);   // aprendiendo no se cae
            Senalar(Destino(j));
        }

        void Empezar()
        {
            paso = 0; desde = Time.time;
            var ga = GestorAverias.Instancia; var gs = GestorSucesos.Instancia;
            pausaAverias = ga.pausado; ga.pausado = true;
            if (gs) { pausaSucesos = gs.pausado; gs.pausado = true; }
        }

        /// <summary>Fin de las lecciones: vuelven las averías y los sucesos.</summary>
        void Soltar()
        {
            if (GestorAverias.Instancia) GestorAverias.Instancia.pausado = pausaAverias;
            if (GestorSucesos.Instancia) GestorSucesos.Instancia.pausado = pausaSucesos;
            Senalar(null);
        }

        bool Romper(string averia)
        {
            var ga = GestorAverias.Instancia; var a = ga.averias.Find(x => x && x.nombre == averia);
            equipo = a ? ga.Romper(null, a, true) : null;
            return equipo || !a;
        }

        static bool Lleva(Jugador j, string que) => j.Lleva && j.Lleva.Def.nombre == que;

        Vector3? Destino(Jugador j)
        {
            switch (paso)
            {
                case 1: return Cerca<Dispensador>(j, d => d.objeto && d.objeto.nombre == "RAM");
                case 2: case 3: case 7: return equipo ? equipo.transform.position - equipo.transform.forward * 0.9f : (Vector3?)null;
                case 4: return Cerca<Papelera>(j, p => true);
                case 5: return Cerca<Dispensador>(j, d => d.objeto && d.objeto.nombre == "USB vacío");
                case 6: return Cerca<EstacionProceso>(j, e => e.tipo == TipoEstacion.GrabarUSB && (j.Lleva || e.Contenido));
            }
            return null;
        }

        float buscarOtraVez; int pasoBuscado = -1; Vector3? ultimo;
        Vector3? Cerca<T>(Jugador j, System.Func<T, bool> vale) where T : Estacion
        {
            if (pasoBuscado == paso && Time.time < buscarOtraVez) return ultimo;
            pasoBuscado = paso; buscarOtraVez = Time.time + 1f; ultimo = null;
            float mejor = float.MaxValue;
            foreach (var e in FindObjectsByType<T>())
            {
                if (!vale(e)) continue;
                float d = (e.transform.position - j.transform.position).sqrMagnitude;
                if (d < mejor) { mejor = d; ultimo = e.transform.position; }
            }
            return ultimo;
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

        void Terminar()
        {
            Soltar();
            if (columna) Destroy(columna.gameObject);
            paso = Textos.Length;
            Opciones.TutorialHecho = true;
            PlayerPrefs.Save();
        }
    }
}
