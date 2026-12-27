using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// El modo Prop Hunt, en el taller de siempre: unos se disfrazan de mueble y se esconden, y los cazadores tienen que dar con ellos
    /// antes de que se acabe el tiempo. A quien pillan se pasa a cazar. Señalar un mueble de verdad quita segundos.
    /// Jugando solo, se cazan muñecos escondidos por la sala.
    ///
    /// Lo lleva el anfitrión. Es una estación más (sin caja de choque ni mueble) para que su estado viaje en la foto de la partida.
    /// </summary>
    public class PropHunt : Estacion
    {
        public static PropHunt Instancia { get; private set; }

        public const float Esconderse = 30f, Buscar = 180f, Fallo = 5f, CadaSilbido = 20f, EsperaSilbido = 8f, EsperaCaza = 0.7f, AlcanceCaza = 7f;
        public const int Munecos = 5;
        public const int PagaJugar = 50, PagaAguantar = 150, PagaPillar = 60, PagaSilbar = 10, SilbidosPagados = 5;

        /// <summary>De qué se puede ir: cosas que ya hay por la sala, de un tamaño con el que se cabe por los pasillos.</summary>
        public static readonly string[] Disfraces =
        {
            "Prop_CajaCarton", "Prop_Planta", "Prop_SillaOficina", "Prop_TorrePC", "Prop_Reciclaje", "Prop_CajaArchivo",
            "Prop_FuenteAgua", "Prop_ArmarioBajo", "Prop_Bobina", "Prop_CajaServidor",
        };

        /// <summary>Alguien de la ronda. Los muñecos llevan un id negativo y su sitio.</summary>
        public class Quien
        {
            public int id;
            public bool cazador, pillado, quieto;
            public byte disfraz, pillados, silbidos;
            public short giro;
            public Vector3 sitio;
            public bool Muneco => id < 0;
            public bool Escondido => !cazador && !pillado;
            // solo en el anfitrión
            internal float silbaEn, cazaEn;
        }
        public readonly List<Quien> Todos = new List<Quien>();
        public enum Final : byte { Nada, Escondidos, Cazadores }
        /// <summary>Quién ha ganado (Nada mientras se juega).</summary>
        public Final Resultado { get; private set; }

        /// <summary>¿Se está jugando una ronda? (también en la cuenta atrás y en pausa)</summary>
        public static bool Activo
        {
            get { var gp = GestorPartida.Instancia; return Instancia && gp && gp.EsPropHunt && gp.Fase != GestorPartida.Estado.Menu && gp.Fase != GestorPartida.Estado.Fin; }
        }
        /// <summary>Todavía se están escondiendo: los cazadores no ven ni se mueven.</summary>
        public static bool Escondiendose { get { var gp = GestorPartida.Instancia; return Activo && gp.Aguantado < Esconderse; } }
        public float QuedaEsconderse => Mathf.Max(0, Esconderse - GestorPartida.Instancia.Aguantado);
        public int Quedan => Todos.Count(q => q.Escondido);

        public Quien De(int id) { foreach (var q in Todos) if (q.id == id) return q; return null; }
        public Quien De(Jugador j) => j ? De(j.IdPartida) : null;
        public Quien Yo => De(Jugador.Local);

        /// <summary>Cuántos cazan al empezar.</summary>
        public static int Cazadores(int jugadores) => jugadores >= 5 ? 2 : 1;
        /// <summary>¿Va con los que han ganado?</summary>
        public bool Gana(Jugador j) { var q = De(j); return q != null && (Resultado == Final.Cazadores ? q.cazador && !q.pillado : Resultado == Final.Escondidos && q.Escondido); }
        /// <summary>Va de mueble: la cámara de detrás mira hacia abajo, al mueble.</summary>
        public static bool Disfrazado(Jugador j) { var q = Activo ? Instancia.De(j) : null; return q != null && q.Escondido; }
        /// <summary>Lo que se lleva cada uno al acabar.</summary>
        public int Paga(Quien q) => q == null ? 0 : PagaJugar + (q.Escondido ? PagaAguantar : 0) + q.pillados * (Todos.Any(x => x.Muneco) ? PagaPillar / 3 : PagaPillar)
            + Mathf.Min(q.silbidos, SilbidosPagados) * PagaSilbar;

        // quién ha cazado ya: así se turnan de una ronda a otra (dura lo que dure el juego abierto)
        static readonly Dictionary<int, int> vecesCazador = new Dictionary<int, int>();

        /// <summary>Se crea al cargar la sala, igual en todos los ordenadores.</summary>
        public static void Crear()
        {
            if (FindAnyObjectByType<PropHunt>(FindObjectsInactive.Include)) return;
            var go = new GameObject("Prop Hunt");
            go.transform.position = new Vector3(0, -40f, 0);   // fuera de la vista: no es un mueble
            go.AddComponent<PropHunt>();
        }

        protected override void Awake()   // sin la base: ni mesa, ni marco, ni cartel
        {
            Instancia = this;
            GetComponent<BoxCollider>().enabled = false;
        }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        // ------------------------------------------------------------------ la ronda (anfitrión)
        float silbidoEn;
        bool cobrado;

        /// <summary>Reparte los papeles y esconde a los muñecos si se juega solo.</summary>
        public void Configurar()
        {
            Todos.Clear(); Resultado = Final.Nada; cobrado = false; silbidoEn = Esconderse + CadaSilbido;
            var js = Jugador.Todos.Where(j => j && j.isActiveAndEnabled && j.numeroLocal == 0).ToList();
            var orden = js.OrderBy(j => vecesCazador.TryGetValue(j.IdPartida, out int v) ? v : 0).ThenBy(_ => Random.value).Select(j => j.IdPartida).ToList();
            int cazan = Cazadores(js.Count);
            for (int i = 0; i < orden.Count; i++)
            {
                bool caza = i < cazan;
                if (caza) vecesCazador[orden[i]] = (vecesCazador.TryGetValue(orden[i], out int v) ? v : 0) + 1;
                Todos.Add(new Quien { id = orden[i], cazador = caza, disfraz = (byte)Random.Range(0, Disfraces.Length) });
            }
            if (js.Count == 1) EsconderMunecos(js[0].transform.position);
        }

        /// <summary>Muñecos al lado de algo, en sitios a los que se llega andando y repartidos por la sala.</summary>
        void EsconderMunecos(Vector3 desde)
        {
            const float paso = 0.6f;
            Physics.SyncTransforms();
            bool Libre(Vector3 p) => !Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.3f, 0.34f, ~0, QueryTriggerInteraction.Ignore)
                                     && Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, 0.7f, ~0, QueryTriggerInteraction.Ignore);
            Vector3 Sitio((int x, int z) c) => new Vector3(desde.x + c.x * paso, 0.02f, desde.z + c.z * paso);
            var vistos = new HashSet<(int, int)> { (0, 0) }; var cola = new Queue<(int x, int z)>(); cola.Enqueue((0, 0));
            var rincones = new List<Vector3>();
            while (cola.Count > 0 && vistos.Count < 12000)
            {
                var c = cola.Dequeue(); int tapados = 0;
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var n = (c.x + dx, c.z + dz);
                    if (vistos.Contains(n)) continue;
                    if (!Libre(Sitio(n))) { tapados++; continue; }
                    vistos.Add(n); cola.Enqueue(n);
                }
                if (tapados > 0) rincones.Add(Sitio(c));
            }
            for (int i = 0; i < rincones.Count; i++) { int k = Random.Range(i, rincones.Count); (rincones[i], rincones[k]) = (rincones[k], rincones[i]); }
            int puestos = 0;
            for (float lejos = 5f; lejos > 0.5f && puestos < Munecos; lejos -= 1f)   // si no caben tan separados, un poco más juntos
                foreach (var p in rincones)
                {
                    if (puestos >= Munecos) break;
                    if ((p - desde).sqrMagnitude < 16f || Todos.Any(q => q.Muneco && (q.sitio - p).sqrMagnitude < lejos * lejos)) continue;
                    Todos.Add(new Quien { id = -1 - puestos++, sitio = p, quieto = true, giro = (short)(Random.Range(0, 24) * 15), disfraz = (byte)Random.Range(0, Disfraces.Length) });
                }
        }

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (!gp || !gp.EsPropHunt) { if (Todos.Count > 0) Todos.Clear(); return; }
            if (gp.Fase == GestorPartida.Estado.Fin)
            {
                // cada ordenador se paga lo suyo, cuando ya sabe cómo ha quedado
                if (!cobrado && Resultado != Final.Nada && Yo != null) { cobrado = true; Progreso.Dinero += Paga(Yo); PlayerPrefs.Save(); }
                return;
            }
            if (Red.Simula && gp.Jugando) Llevar(gp);
        }

        void Llevar(GestorPartida gp)
        {
            bool escondiendose = gp.Aguantado < Esconderse;
            // los que entran y los que se van
            for (int i = Todos.Count - 1; i >= 0; i--) if (!Todos[i].Muneco && !DeId(Todos[i].id)) Todos.RemoveAt(i);
            foreach (var j in Jugador.Todos) if (j && j.numeroLocal == 0 && (!j.red || j.red.IsSpawned) && De(j) == null) Todos.Add(new Quien { id = j.IdPartida, cazador = !escondiendose });
            if (!Todos.Any(q => q.cazador) && Todos.Count > 1 && escondiendose) Todos[0].cazador = true;   // se ha ido el único que cazaba

            if (!escondiendose && gp.Aguantado > silbidoEn)
            {   // cada poco silban todos: que nadie se quede en un rincón imposible
                silbidoEn += CadaSilbido;
                foreach (var q in Todos) if (q.Escondido) Sonar(q);
            }
            if (Quedan == 0) Acabar(Final.Cazadores);
            else if (!Todos.Any(q => q.cazador || q.pillado)) Acabar(Final.Escondidos);
        }

        /// <summary>Fin de la ronda. Lo llama GestorPartida al acabarse el tiempo: ganan los que sigan escondidos.</summary>
        public void Cerrar() { if (Resultado == Final.Nada) Resultado = Quedan > 0 ? Final.Escondidos : Final.Cazadores; }
        void Acabar(Final f) { Resultado = f; GestorPartida.Instancia.AcabarPropHunt(); }

        static Jugador DeId(int id) { foreach (var j in Jugador.Todos) if (j && j.numeroLocal == 0 && j.IdPartida == id) return j; return null; }
        public static Vector3 Donde(Quien q) { var j = q.Muneco ? null : DeId(q.id); return j ? j.transform.position : q.sitio; }
        void Sonar(Quien q) => GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Cuac, Donde(q) + Vector3.up * 0.6f);

        /// <summary>Lo que pide un jugador, ya en el anfitrión.</summary>
        public void Ejecutar(Jugador j, Red.Accion a, int valor)
        {
            var gp = GestorPartida.Instancia; var q = De(j);
            if (q == null || !gp || !gp.EsPropHunt || !gp.Jugando) return;
            switch (a)
            {
                case Red.Accion.Disfraz: if (q.Escondido) q.disfraz = (byte)((valor % Disfraces.Length + Disfraces.Length) % Disfraces.Length); break;
                case Red.Accion.Quieto: if (q.Escondido) { q.quieto = valor >= 0; if (q.quieto) q.giro = (short)(valor % 360); } break;
                case Red.Accion.Silbar:
                    if (!q.Escondido || Time.time < q.silbaEn) break;
                    q.silbaEn = Time.time + EsperaSilbido - 0.3f;
                    if (gp.Aguantado >= Esconderse && q.silbidos < 255) q.silbidos++;   // antes no hay a quién provocar
                    Sonar(q); break;
                case Red.Accion.Cazar: Cazar(gp, j, q, valor); break;
            }
        }

        void Cazar(GestorPartida gp, Jugador j, Quien q, int valor)
        {
            if (!q.cazador || gp.Aguantado < Esconderse || Time.time < q.cazaEn) return;
            q.cazaEn = Time.time + EsperaCaza - 0.15f;
            // 0 = ha dado en un mueble; si no, el id: los jugadores en positivo (más uno) y los muñecos en negativo
            var a = valor == 0 ? null : De(valor > 0 ? valor - 1 : valor);
            if (a != null && a.Escondido && Vector3.Distance(Donde(a), j.transform.position) < AlcanceCaza + 2f)
            {
                a.pillado = true; a.quieto = false; q.pillados++;
                var p = Donde(a);
                if (!a.Muneco) a.cazador = true;   // ahora caza también
                TextoFlotante.Crear(p + Vector3.up * 1.5f, "¡Pillado!", Tema.Ok);
                GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Reparado, p);
                Red.AvisarATodos(a.Muneco ? $"Quedan {Quedan} por encontrar" : $"¡{j.NombrePartida} ha pillado a {DeId(a.id).NombrePartida}!");
            }
            else
            {
                gp.QuitarTiempo(Fallo);
                GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Error, j.transform.position);
            }
        }

        // ------------------------------------------------------------------ el jugador de este ordenador
        float cazaLocal, silbaLocal;
        public float SilbarEn => Mathf.Max(0, silbaLocal - Time.time);
        public float CazarEn => Mathf.Max(0, cazaLocal - Time.time);
        void Pedir(Jugador j, Red.Accion a, int valor)
        {
            if (Red.EsCliente) { if (j.red) j.red.Pedir(a, valor); }
            else Ejecutar(j, a, valor);
        }

        /// <summary>Lo que pulsa: sustituye a coger, reparar y demás. Lo llama Jugador.</summary>
        public void Teclas(Jugador j, bool siguiente, bool anterior, bool principal, bool silbar)
        {
            var q = De(j); var gp = GestorPartida.Instancia;
            if (q == null || !gp.Jugando) return;
            if (q.cazador) { if (principal) IntentarCazar(j); return; }
            if (siguiente) Pedir(j, Red.Accion.Disfraz, q.disfraz + 1);
            else if (anterior) Pedir(j, Red.Accion.Disfraz, q.disfraz + Disfraces.Length - 1);
            if (principal) Pedir(j, Red.Accion.Quieto, q.quieto ? -1 : Mathf.RoundToInt(Mathf.Repeat(j.transform.eulerAngles.y, 360f)) % 360);
            if (silbar && SilbarEn <= 0) { silbaLocal = Time.time + EsperaSilbido; Pedir(j, Red.Accion.Silbar, 0); }
        }

        /// <summary>¿Se queda clavado? Los quietos y los cazadores mientras los demás se esconden.</summary>
        public bool Parado(Jugador j) { var q = De(j); return q != null && (q.cazador ? Escondiendose : q.quieto); }

        static readonly RaycastHit[] rayo = new RaycastHit[32];
        /// <summary>A quién apunta la mirada: devuelve si hay algo a tiro y, si es un disfraz, de quién.</summary>
        public bool Apunta(Jugador j, out Quien quien)
        {
            quien = null;
            int n = Physics.SphereCastNonAlloc(j.ojos.position, 0.06f, j.ojos.forward, rayo, AlcanceCaza, ~0, QueryTriggerInteraction.Collide);
            float cerca = float.MaxValue; bool algo = false;
            for (int i = 0; i < n; i++)
            {
                var c = rayo[i].collider;
                if (!c || c.transform.IsChildOf(j.transform) || rayo[i].distance >= cerca) continue;
                var d = c.GetComponent<Disfraz>();
                if (!d && c.isTrigger) continue;
                if (!d) { var otro = c.GetComponentInParent<Jugador>(); if (otro) { var o = De(otro); if (o == null || !o.Escondido) continue; quien = o; cerca = rayo[i].distance; algo = true; continue; } }   // su caja de choque, por si el disfraz es más pequeño
                cerca = rayo[i].distance; algo = true; quien = d ? De(d.id) : null;
            }
            return algo;
        }

        public void IntentarCazar(Jugador j)
        {
            if (Escondiendose || CazarEn > 0 || !Apunta(j, out var q)) return;   // al aire no cuenta
            cazaLocal = Time.time + EsperaCaza;
            Pedir(j, Red.Accion.Cazar, q == null || !q.Escondido ? 0 : q.id >= 0 ? q.id + 1 : q.id);
        }

        // ------------------------------------------------------------------ lo que se ve
        /// <summary>El mueble que lleva puesto alguien. La caja sirve para apuntarle.</summary>
        public class Disfraz : MonoBehaviour { public int id, cual = -1; }
        readonly Dictionary<int, Disfraz> puestos = new Dictionary<int, Disfraz>();
        readonly HashSet<Renderer> tapados = new HashSet<Renderer>();
        static readonly List<Renderer> buf = new List<Renderer>();
        bool vistaGuardada, eraCenital, eraPrimera;

        void LateUpdate()
        {
            bool activo = Activo;
            Vista(activo);
            // quitar los que sobran
            foreach (var k in puestos.Keys.ToList()) { var q = activo ? De(k) : null; if (q == null || !q.Escondido || !puestos[k]) { if (puestos[k]) Destroy(puestos[k].gameObject); puestos.Remove(k); } }
            if (activo) foreach (var q in Todos) if (q.Escondido) Vestir(q);
            foreach (var j in Jugador.Todos)
            {
                if (!j) continue;
                var q = activo ? De(j) : null;
                if (q != null && q.Escondido) Tapar(j, puestos.TryGetValue(q.id, out var d) ? d : null);
            }
            Destapar(activo);
        }

        void Vestir(Quien q)
        {
            var j = q.Muneco ? null : DeId(q.id);
            if (!q.Muneco && !j) return;
            if (!puestos.TryGetValue(q.id, out var d) || !d)
            {
                var go = new GameObject("Disfraz"); d = go.AddComponent<Disfraz>(); d.id = q.id;
                go.transform.SetParent(j ? j.transform : transform, false);
                go.AddComponent<BoxCollider>().isTrigger = true;
                puestos[q.id] = d;
            }
            if (d.cual != q.disfraz)
            {
                d.cual = q.disfraz;
                for (int i = d.transform.childCount - 1; i >= 0; i--) { var h = d.transform.GetChild(i).gameObject; h.SetActive(false); h.transform.SetParent(null); Destroy(h); }
                d.transform.rotation = Quaternion.identity;
                Paleta.Prop(Disfraces[q.disfraz], d.transform, Vector3.zero);
                var b = new Bounds(d.transform.position + Vector3.up * 0.3f, Vector3.one * 0.3f); bool primero = true;
                foreach (var r in d.GetComponentsInChildren<Renderer>()) { if (primero) b = r.bounds; else b.Encapsulate(r.bounds); primero = false; }
                var caja = d.GetComponent<BoxCollider>(); caja.center = d.transform.InverseTransformPoint(b.center); caja.size = b.size;
            }
            var pos = j ? j.transform.position : q.sitio;
            float giro = q.quieto ? q.giro : j ? j.transform.eulerAngles.y : 0;
            d.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, giro, 0));
        }

        /// <summary>El personaje, su nombre, su aro y su estela no se ven mientras va de mueble (se mira en cada fotograma: puede cambiarse de ropa).</summary>
        void Tapar(Jugador j, Disfraz d)
        {
            j.GetComponentsInChildren(true, buf);
            foreach (var r in buf)
            {
                if (!r || d && r.transform.IsChildOf(d.transform)) continue;
                if (!r.forceRenderingOff) { r.forceRenderingOff = true; tapados.Add(r); }
            }
        }
        void Destapar(bool activo)
        {
            if (tapados.Count == 0) return;
            tapados.RemoveWhere(r =>
            {
                if (!r) return true;
                var j = r.GetComponentInParent<Jugador>(true); var q = activo ? De(j) : null;
                if (q != null && q.Escondido) return false;
                r.forceRenderingOff = false; return true;
            });
        }

        /// <summary>Los cazadores van en primera persona y los escondidos no: desde dentro de una caja no se ve nada. Al acabar vuelve la vista que tuviera.</summary>
        void Vista(bool activo)
        {
            var j = Jugador.Local;
            if (!j || !j.camara) return;
            var q = activo ? De(j) : null;
            if (q == null)
            {
                if (vistaGuardada && !activo) { vistaGuardada = false; j.CambiarVista(eraPrimera); if (eraCenital) j.PonerCenital(); }
                return;
            }
            if (!vistaGuardada) { vistaGuardada = true; eraCenital = j.vistaCenital; eraPrimera = j.primeraPersona; if (!q.cazador) j.CambiarVista(false); }
            if (q.cazador ? j.vistaCenital || !j.primeraPersona : !j.vistaCenital && j.primeraPersona) j.CambiarVista(q.cazador);
        }

        // ------------------------------------------------------------------ red
        public override void EscribirRed(FastBufferWriter w)
        {
            w.WriteValueSafe((byte)Resultado); w.WriteValueSafe((byte)Todos.Count);
            foreach (var q in Todos)
            {
                w.WriteValueSafe(q.id); w.WriteValueSafe((byte)((q.cazador ? 1 : 0) | (q.pillado ? 2 : 0) | (q.quieto ? 4 : 0)));
                w.WriteValueSafe(q.disfraz); w.WriteValueSafe(q.giro); w.WriteValueSafe(q.pillados); w.WriteValueSafe(q.silbidos);
                if (q.Muneco) w.WriteValueSafe(q.sitio);
            }
        }

        public override void LeerRed(FastBufferReader r)
        {
            r.ReadValueSafe(out byte res); r.ReadValueSafe(out byte n);
            Resultado = (Final)res; Todos.Clear();
            if (Resultado == Final.Nada) cobrado = false;
            for (int i = 0; i < n; i++)
            {
                var q = new Quien();
                r.ReadValueSafe(out q.id); r.ReadValueSafe(out byte f); q.cazador = (f & 1) != 0; q.pillado = (f & 2) != 0; q.quieto = (f & 4) != 0;
                r.ReadValueSafe(out q.disfraz); r.ReadValueSafe(out q.giro); r.ReadValueSafe(out q.pillados); r.ReadValueSafe(out q.silbidos);
                if (q.disfraz >= Disfraces.Length) q.disfraz = 0;
                if (q.Muneco) r.ReadValueSafe(out q.sitio);
                Todos.Add(q);
            }
        }
    }
}
