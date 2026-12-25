using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Pizarra de tareas (como la fila de comandas de los juegos de cocina, pero en el mapa):
    /// · Las misiones se ven en la pizarra del aula, que está conectada a un ordenador.
    ///   En el HUD solo salen cuando estás cerca de la pizarra (y un rato después de mirarla).
    /// · A veces el ordenador se cuelga y la pizarra se queda en blanco. Para arreglarlo hay que
    ///   encontrar el PENDRIVE con la copia de seguridad, que está en la caja de material,
    ///   mezclado con otras cosas: se van sacando de una en una (E) hasta dar con él.
    ///   Luego se mete en el ordenador (E) y se restaura manteniendo Reparar.
    /// Se crea solo al cargar la sala (lo llama GestorPartida), igual en todos los ordenadores,
    /// así la red lo encuentra en el mismo orden.
    /// </summary>
    public class GestorPizarra : MonoBehaviour
    {
        public static GestorPizarra Instancia { get; private set; }

        /// <summary>Objeto "Pendrive con copia de seguridad" (se crea en código y se añade al catálogo).</summary>
        public static ObjetoDef Pendrive { get; private set; }

        [Tooltip("¿Este turno usa la pizarra? (si no, las misiones salen en el HUD como siempre)")]
        public bool activa;
        [Tooltip("Segundos entre cuelgues del ordenador (0 = nunca)")]
        public float intervaloCaida;
        [Tooltip("Metros a los que se leen las tareas de la pizarra")]
        public float distanciaLectura = 5f;
        [Tooltip("Segundos que se recuerdan las tareas después de alejarte de la pizarra")]
        public float memoria = 12f;

        public OrdenadorPizarra Ordenador { get; private set; }
        public CajaMaterial Caja { get; private set; }
        Transform pizarra;
        readonly List<TextMesh> textos = new List<TextMesh>();
        float tCaida, tTexto, leidaHasta;

        /// <summary>¿Las tareas solo se ven en la pizarra en este turno?</summary>
        public bool SoloEnPizarra => activa;
        /// <summary>¿Puede el jugador de este ordenador ver las tareas ahora (cerca de la pizarra o recién leídas)?</summary>
        public bool PuedeVerTareas => !activa || (Ordenador && !Ordenador.Colgado && Time.time < leidaHasta);
        public bool Colgada => Ordenador && Ordenador.Colgado;
        public Vector3 Posicion => pizarra ? pizarra.position : Vector3.zero;

        void Awake()
        {
            Instancia = this;
            CrearPendrive();
            BuscarPizarra();
            Ordenador = CrearEstacion<OrdenadorPizarra>("Ordenador de la pizarra",
                new[] { pizarra.position + new Vector3(0, 0, 1.25f), pizarra.position + new Vector3(0, 0, -1.25f), pizarra.position + new Vector3(1.4f, 0, 0) },
                new Vector3(0.9f, 0.75f, 0.6f));
            Caja = CrearEstacion<CajaMaterial>("Caja de material",
                new[] { new Vector3(-7.4f, 0, -6.6f), new Vector3(-4.5f, 0, -2.8f), new Vector3(-2.6f, 0, -6.5f), new Vector3(0f, 0, -6f), new Vector3(-6.2f, 0, 3.6f), new Vector3(2.5f, 0, -3f) },
                new Vector3(0.8f, 0.6f, 0.6f));
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        /// <summary>El pendrive no está entre los datos del proyecto: se crea aquí y se añade al final del catálogo
        /// (igual en todos los ordenadores, para que la red sepa qué es).</summary>
        void CrearPendrive()
        {
            if (!Pendrive)
            {
                Pendrive = ScriptableObject.CreateInstance<ObjetoDef>();
                Pendrive.name = "Pieza Pendrive copia";
                Pendrive.nombre = "Pendrive con la copia";
                Pendrive.color = new Color(0.2f, 0.85f, 1f);
                Pendrive.forma = ObjetoDef.Forma.Pieza;
                Pendrive.escala = new Vector3(0.16f, 0.06f, 0.3f);
            }
            var gp = GestorPartida.Instancia;
            if (gp && !gp.catalogoObjetos.Contains(Pendrive)) gp.catalogoObjetos.Add(Pendrive);
        }

        /// <summary>Usa la pizarra del modelo del aula. Si este mapa no tiene, pone una.</summary>
        void BuscarPizarra()
        {
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                if (t.name.Contains("Pizarra") && t.GetComponent<Collider>()) { pizarra = t; break; }
            if (!pizarra)
            {
                var go = new GameObject("Pizarra (creada)");
                go.transform.position = new Vector3(-5f, 0.9f, 7.9f);
                var c = go.AddComponent<BoxCollider>(); c.size = new Vector3(0.1f, 1.8f, 1.4f);
                Paleta.Forma(PrimitiveType.Cube, go.transform, Vector3.zero, new Vector3(0.06f, 1.2f, 1.4f), new Color(0.95f, 0.96f, 0.98f));
                pizarra = go.transform;
            }
            // el texto, en las dos caras (no sabemos hacia dónde mira el modelo)
            var col = pizarra.GetComponent<BoxCollider>();
            float grosor = col ? col.size.x * 0.5f + 0.02f : 0.06f;
            foreach (var lado in new[] { 1f, -1f })
            {
                var t = Paleta.Etiqueta(pizarra, "", new Vector3(lado * grosor, 0.45f, 0), 0.022f, new Color(0.1f, 0.15f, 0.35f));
                t.anchor = TextAnchor.UpperCenter;
                t.alignment = TextAlignment.Left;
                t.transform.localRotation = Quaternion.Euler(0, lado > 0 ? -90 : 90, 0);
                t.GetComponent<Renderer>().sortingOrder = 5;
                textos.Add(t);
            }
            Paleta.Etiqueta(pizarra, "TAREAS", new Vector3(0, 1.25f, 0), 0.06f, new Color(1f, 0.85f, 0.25f));
        }

        /// <summary>Crea una estación en el primer sitio libre de la lista.</summary>
        T CrearEstacion<T>(string nombre, Vector3[] sitios, Vector3 tam) where T : Estacion
        {
            var donde = sitios[0];
            foreach (var s in sitios)
            {
                // ¿cabe? (se mira por encima del suelo, para no chocar con él)
                if (Physics.OverlapBox(s + Vector3.up * (tam.y * 0.5f + 0.1f), tam * 0.5f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Length == 0)
                { donde = s; break; }
            }
            donde.y = 0;
            var go = new GameObject(nombre);
            go.transform.position = donde;
            var c = go.AddComponent<BoxCollider>();
            c.size = tam; c.center = new Vector3(0, tam.y * 0.5f, 0);
            return go.AddComponent<T>();
        }

        /// <summary>Lo que toca en este turno (lo llama GestorPartida al elegir nivel).</summary>
        public void Configurar(NivelDef n)
        {
            activa = n.pizarra;
            intervaloCaida = n.intervaloCaidaPizarra;
            tCaida = intervaloCaida > 0 ? intervaloCaida * 0.8f : float.MaxValue;
        }

        void Update()
        {
            var gp = GestorPartida.Instancia;
            // ¿la estoy leyendo? (el jugador de este ordenador o el 2.º de la pantalla partida)
            foreach (var j in Jugador.Todos)
                if (j && j.EsPropio && Ordenador && !Ordenador.Colgado && Vector3.Distance(j.transform.position, Posicion) < distanciaLectura)
                    leidaHasta = Time.time + memoria;

            if ((tTexto -= Time.deltaTime) <= 0) { tTexto = 0.4f; EscribirPizarra(); }
            CaraVisible();

            if (!gp || !gp.Jugando || !Red.Simula || !activa) return;
            if (intervaloCaida > 0 && Ordenador && !Ordenador.Colgado && (tCaida -= Time.deltaTime) <= 0)
            {
                tCaida = intervaloCaida * Random.Range(0.85f, 1.25f);
                Ordenador.Colgar();
            }
            // si el pendrive se ha perdido (tirado al reciclaje...), vuelve a la caja
            if (Ordenador && Ordenador.Colgado && !Ordenador.TienePendrive && Caja && !Caja.TienePendrive && !PendriveSuelto())
                Caja.Guardar(Pendrive);
        }

        static bool PendriveSuelto()
        {
            foreach (var o in FindObjectsByType<Objeto>()) if (o && o.Def == Pendrive) return true;
            return false;
        }

        /// <summary>El texto está en las dos caras de la pizarra: desde arriba se veían las dos a la vez, una encima de otra.
        /// Solo se enseña la que mira hacia la cámara.</summary>
        void CaraVisible()
        {
            var cam = Camera.main;
            if (!cam) return;
            foreach (var t in textos)
            {
                if (!t) continue;
                var r = t.GetComponent<Renderer>();
                bool ver = Vector3.Dot(t.transform.forward, cam.transform.position - t.transform.position) < 0f;
                if (r.enabled != ver) r.enabled = ver;
            }
        }

        readonly StringBuilder sb = new StringBuilder();
        void EscribirPizarra()
        {
            sb.Clear();
            var gm = GestorMisiones.Instancia;
            if (Ordenador && Ordenador.Colgado)
            {
                sb.Append("  SIN CONEXIÓN  \n\nEl ordenador se ha colgado.\nBusca el PENDRIVE con la\ncopia en la caja de material");
            }
            else if (!activa)
            {
                sb.Append("(hoy no hay tareas\nen la pizarra)");
            }
            else if (gm == null || gm.activas.Count == 0)
            {
                sb.Append("Sin tareas por ahora");
            }
            else
            {
                foreach (var m in gm.activas)
                {
                    int seg = Mathf.CeilToInt(m.restante);
                    sb.Append("• ").Append(m.def.titulo).Append("  ").Append(m.Texto).Append("\n   ")
                      .Append(seg / 60).Append(':').Append((seg % 60).ToString("00")).Append("   +").Append(Mathf.RoundToInt(m.def.recompensa * Dificultad.FactorPuntos)).Append('\n');
                }
            }
            var texto = sb.ToString();
            foreach (var t in textos) if (t && t.text != texto) t.text = texto;
        }
    }

    /// <summary>Ordenador conectado a la pizarra. Si se cuelga, se arregla con el pendrive de la copia de seguridad.</summary>
    public class OrdenadorPizarra : Estacion
    {
        public float tiempoRestaurar = 3f;
        public bool Colgado { get; private set; }
        public bool TienePendrive => Contenido && Contenido.Def == GestorPizarra.Pendrive;
        float progreso;
        /// <summary>Lo que lleva restaurado (0 a 1).</summary>
        public float Hecho => progreso;
        Renderer pantalla;

        protected override void Awake()
        {
            altoMesa = 0.75f;
            base.Awake();
            Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, 0.37f, 0), new Vector3(0.9f, 0.74f, 0.6f), new Color(0.55f, 0.42f, 0.3f));          // mesa
            Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0.25f, 0.95f, 0.1f), new Vector3(0.18f, 0.4f, 0.4f), new Color(0.15f, 0.15f, 0.17f)); // torre
            pantalla = Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(-0.12f, 1.0f, 0.15f), new Vector3(0.5f, 0.32f, 0.04f), Color.black).GetComponent<Renderer>();
            cartel = CartelIcono.Crear(transform, new Vector3(0, 1.65f, 0), 0.5f, true);
            PonerPantalla();
        }

        void PonerPantalla()
        {
            if (pantalla) pantalla.sharedMaterial = Colgado ? Paleta.Luz(new Color(0.1f, 0.25f, 0.9f), 1.5f) : Paleta.Luz(new Color(0.2f, 0.9f, 0.5f), 1.2f);
            if (!cartel) return;
            // colgado, pide el pendrive de la copia; con él puesto, el aro se llena mientras se restaura
            var f = !Colgado ? CartelIcono.Dibujo("sistema", Tema.Linea)
                  : TienePendrive ? CartelIcono.Dibujo("llave", Tema.Info, progreso) : CartelIcono.Foto(GestorPizarra.Pendrive, Tema.Peligro);
            if (Colgado && !TienePendrive) { f.aviso = "sistema"; f.colorAviso = Tema.Peligro; }
            cartel.SoloCerca = !Colgado; cartel.Escala = Colgado ? 1.2f : 1f;
            cartel.Poner(f);
        }

        /// <summary>Se cuelga (pantalla azul): la pizarra se queda sin tareas y la caja se llena de cosas con el pendrive dentro.</summary>
        public void Colgar()
        {
            if (Colgado) return;
            Colgado = true; progreso = 0;
            GestorPizarra.Instancia?.Caja?.Rellenar();
            GestorPartida.Instancia?.Aviso($"[sistema] [aviso] [flecha] [caja] [p:{GestorPizarra.Pendrive.nombre}]");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Error, transform.position);
            PonerPantalla();
        }

        public override bool Acepta(ObjetoDef def) => Colgado && def == GestorPizarra.Pendrive;

        public override void Pulsar(Jugador j)
        {
            if (!Colgado) { GestorPartida.Instancia?.Aviso("[sistema] [hecho]"); return; }
            if (j.Lleva && j.Lleva.Def == GestorPizarra.Pendrive && !Contenido)
            {
                Poner(j.Soltar());
                GestorPartida.Instancia?.Aviso("[t:Reparar] [llave]");
                return;
            }
            if (!Contenido) GestorPartida.Instancia?.Aviso($"[caja] [flecha] [p:{GestorPizarra.Pendrive.nombre}]");
        }

        public override void Trabajar(Jugador j, float dt)
        {
            if (!Colgado) return;
            if (!TienePendrive) { GestorPartida.Instancia?.Aviso($"[t:Coger] [meter] [p:{GestorPizarra.Pendrive.nombre}]"); return; }
            j.Trabajando = true;
            progreso += dt / tiempoRestaurar;
            if (progreso < 1f) { PonerPantalla(); return; }
            // restaurado: el pendrive se queda guardado en su sitio y la pizarra vuelve
            Colgado = false; progreso = 0;
            if (Contenido) Destroy(Quitar().gameObject);
            int pts = GestorPartida.Instancia ? GestorPartida.Instancia.Sumar(20) : 20;
            TextoFlotante.Crear(transform.position + Vector3.up * 1.6f, "+" + pts, Tema.Ok);
            GestorPartida.Instancia?.Aviso($"[sistema] [hecho] +{pts}");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Reparado, transform.position);
            PonerPantalla();
        }

        void Update() { if (Colgado) PonerPantalla(); }

        public override void EscribirRed(FastBufferWriter w) { base.EscribirRed(w); w.WriteValueSafe(Colgado); w.WriteValueSafe(progreso); }
        public override void LeerRed(FastBufferReader r)
        {
            base.LeerRed(r);
            r.ReadValueSafe(out bool colgado); r.ReadValueSafe(out progreso);
            if (colgado != Colgado) { Colgado = colgado; PonerPantalla(); }
        }
    }

    /// <summary>
    /// Caja de material: un montón de trastos con el pendrive de la copia en algún sitio.
    /// E con las manos libres saca lo de arriba (hay que dejarlo en el suelo o reciclarlo para seguir buscando).
    /// </summary>
    public class CajaMaterial : Estacion
    {
        // lo que hay dentro, de arriba (final de la lista) a abajo; son índices del catálogo de objetos
        readonly List<short> dentro = new List<short>();
        public int Cantidad => dentro.Count;
        public bool TienePendrive
        {
            get
            {
                var gp = GestorPartida.Instancia;
                short i = (short)(gp ? gp.IndiceObjeto(GestorPizarra.Pendrive) : -1);
                return dentro.Contains(i);
            }
        }

        protected override void Awake()
        {
            altoMesa = 0.6f;
            base.Awake();
            // la caja de cartón abierta del aula; si no está el modelo, una caja de colores
            if (Paleta.Prop("Prop_Caja", transform, Vector3.zero, 0f, 0.56f) == null)
            {
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, 0.27f, 0), new Vector3(0.8f, 0.54f, 0.6f), new Color(0.72f, 0.55f, 0.32f));
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, 0.55f, -0.29f), new Vector3(0.82f, 0.06f, 0.04f), new Color(0.6f, 0.45f, 0.25f));
            }
            cartel = CartelIcono.Crear(transform, new Vector3(0, 1.25f, 0), 0.5f, true);
            PonerEtiqueta();
        }

        /// <summary>Una caja con tantos trozos encendidos como trastos quedan; con el pendrive dentro, se ve de lejos.</summary>
        void PonerEtiqueta()
        {
            if (!cartel) return;
            bool aqui = TienePendrive;
            var f = CartelIcono.Dibujo("caja", dentro.Count > 0 ? Tema.Acento : Tema.Linea);
            f.trozos = Mathf.Min(8, dentro.Count);
            if (aqui) { f.aviso = "senalar"; f.colorAviso = Tema.Acento; }
            cartel.SoloCerca = !aqui;
            cartel.Poner(f);
        }

        /// <summary>La llena de trastos (de 4 a 6) con el pendrive escondido en medio.</summary>
        public void Rellenar()
        {
            var gp = GestorPartida.Instancia;
            if (!gp) return;
            dentro.Clear();
            var trastos = new List<ObjetoDef>();
            foreach (var d in gp.catalogoObjetos)
                if (d && d != GestorPizarra.Pendrive && !d.solidoEnSuelo && d.velocidadAlLlevar > 0.99f && d.forma != ObjetoDef.Forma.Fregona) trastos.Add(d);
            int n = Random.Range(4, 7);
            for (int i = 0; i < n && trastos.Count > 0; i++) dentro.Add((short)gp.IndiceObjeto(trastos[Random.Range(0, trastos.Count)]));
            // el pendrive nunca está arriba del todo
            dentro.Insert(Random.Range(0, Mathf.Max(1, dentro.Count - 1)), (short)gp.IndiceObjeto(GestorPizarra.Pendrive));
            PonerEtiqueta();
        }

        /// <summary>Vuelve a meter algo en la caja (p. ej. el pendrive si se había perdido).</summary>
        public void Guardar(ObjetoDef d)
        {
            var gp = GestorPartida.Instancia;
            if (gp) dentro.Insert(0, (short)gp.IndiceObjeto(d));
            PonerEtiqueta();
        }

        public override bool Acepta(ObjetoDef def) => false;

        public override void Pulsar(Jugador j)
        {
            var gp = GestorPartida.Instancia;
            if (dentro.Count == 0) { gp?.Aviso("[caja] [cruz]"); return; }
            if (!j.PuedeCoger) { gp?.Aviso("[t:Soltar] [soltar]"); return; }
            var def = gp ? gp.ObjetoPorIndice(dentro[dentro.Count - 1]) : null;
            dentro.RemoveAt(dentro.Count - 1);
            PonerEtiqueta();
            if (!def) return;
            j.Coger(Objeto.Crear(def, transform.position + Vector3.up * altoMesa));
            if (def == GestorPizarra.Pendrive) gp?.Aviso($"[p:{def.nombre}] [flecha] [sistema]");
            else gp?.Aviso($"[p:{def.nombre}] [cruz] [t:Soltar] [soltar]");
        }

        public override void EscribirRed(FastBufferWriter w)
        {
            base.EscribirRed(w);
            w.WriteValueSafe((byte)dentro.Count);
            foreach (var d in dentro) w.WriteValueSafe(d);
        }

        public override void LeerRed(FastBufferReader r)
        {
            base.LeerRed(r);
            r.ReadValueSafe(out byte n);
            dentro.Clear();
            for (int i = 0; i < n; i++) { r.ReadValueSafe(out short d); dentro.Add(d); }
            PonerEtiqueta();
        }
    }
}
