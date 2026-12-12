using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Técnico en primera persona (teclado y ratón).
    /// WASD andar · Mayús correr · Espacio saltar · ratón mirar · E coger/dejar/meter pieza ·
    /// clic izquierdo o F mantener = reparar · Q soltar al suelo · G dejar el carrito · Tab cambiar pieza del carrito ·
    /// V primera/tercera persona.
    /// El modelo (Poxe) va de hijo; en primera persona solo se ve su sombra.
    ///
    /// En red: cada uno mueve a su personaje; las acciones (coger, reparar...) las hace el anfitrión
    /// (ver <see cref="Red"/> y <see cref="JugadorRed"/>).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Jugador : MonoBehaviour
    {
        /// <summary>El jugador de este ordenador.</summary>
        public static Jugador Local;
        /// <summary>Todos los jugadores de la sala (en red hay uno por persona).</summary>
        public static readonly List<Jugador> Todos = new List<Jugador>();

        [Header("Teclas")]
        public KeyCode arriba = KeyCode.W;
        public KeyCode abajo = KeyCode.S;
        public KeyCode izquierda = KeyCode.A;
        public KeyCode derecha = KeyCode.D;
        public KeyCode correr = KeyCode.LeftShift;
        public KeyCode accion = KeyCode.E;
        public KeyCode trabajar = KeyCode.F;
        public KeyCode soltarSuelo = KeyCode.Q;
        public KeyCode dejarCarrito = KeyCode.G;
        public KeyCode cambiarPieza = KeyCode.Tab;
        public KeyCode cambiarVista = KeyCode.V;
        public KeyCode saltar = KeyCode.Space;

        [Header("Movimiento")]
        public float velocidad = 3.6f;
        public float velocidadCorrer = 6f;
        public float sensibilidad = 2.2f;
        [Tooltip("Altura del salto en metros")]
        public float alturaSalto = 1.1f;
        [Tooltip("Distancia máxima para usar una estación")]
        public float alcance = 2.4f;

        [Header("Cámara")]
        [Tooltip("Pivote a la altura de los ojos (la cámara cuelga de aquí)")]
        public Transform ojos;
        public Camera camara;
        public bool primeraPersona = true;
        public Vector3 offsetTerceraPersona = new Vector3(0.5f, 0.35f, -2.6f);

        [Tooltip("Donde se lleva el objeto")]
        public Transform mano;
        [Tooltip("Animator del modelo (parámetros 'Velocidad' float y 'Trabajando' bool)")]
        public Animator animator;

        /// <summary>Parte de red (null jugando solo).</summary>
        [System.NonSerialized] public JugadorRed red;

        // ---- estado ----
        Objeto enMano;
        readonly List<Objeto> carga = new List<Objeto>();
        int seleccion;
        public bool ConCarrito { get; private set; }
        public int CapacidadCarrito => 3 + Progreso.Nivel(Progreso.Mejora.Carrito);
        public IReadOnlyList<Objeto> Carga => carga;
        public int Seleccion => seleccion;
        public Objeto EnMano => enMano;

        /// <summary>Lo que tiene en la mano (o la pieza elegida del carrito).</summary>
        public Objeto Lleva => ConCarrito ? (carga.Count > 0 ? carga[Mathf.Clamp(seleccion, 0, carga.Count - 1)] : null) : enMano;
        /// <summary>¿Le cabe algo más?</summary>
        public bool PuedeCoger => ConCarrito ? carga.Count < CapacidadCarrito : enMano == null;
        public bool Trabajando { get; set; }
        public Estacion Mirando { get; private set; }
        public float Pitch { get; private set; }
        public bool Resbalando { get; private set; }
        public float Aturdido { get; private set; }
        public float VelocidadActual => velActual;

        /// <summary>¿Lo controla este ordenador?</summary>
        public bool EsPropio => !red || red.IsOwner;
        /// <summary>Es el mío pero la partida es de otro: las acciones se le piden al anfitrión.</summary>
        bool PideAlAnfitrion => red && red.IsOwner && Red.EsCliente;

        CharacterController cc;
        Vector3 velVertical, velHorizontal;
        float velActual;
        bool saltoPendiente;
        Transform carro;
        Vector3 posAnterior;
        Estacion trabajoPedido;
        bool trabajandoEspejo;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (!ojos)
            {
                ojos = new GameObject("Ojos").transform;
                ojos.SetParent(transform, false);
                ojos.localPosition = new Vector3(0, 1.42f, 0.14f);
            }
            if (!camara) camara = GetComponentInChildren<Camera>();
            if (!mano)
            {
                mano = new GameObject("Mano").transform;
                mano.SetParent(ojos, false);   // delante de los ojos: vale para primera y tercera persona
                mano.localPosition = new Vector3(0.32f, -0.38f, 0.75f);
            }
            CrearCarroVisual();
            AplicarVista();
            Todos.Add(this);
            if (!GetComponent<JugadorRed>()) Local = this;   // jugando solo
            posAnterior = transform.position;
        }

        void OnDestroy()
        {
            Todos.Remove(this);
            if (Local == this) Local = null;
        }

        void OnDisable() { if (EsPropio) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } }

        float Multiplicador
        {
            get
            {
                float m = 1f + 0.1f * Progreso.Nivel(Progreso.Mejora.Zapatillas);
                if (ConCarrito) m *= 0.75f;
                else if (enMano) m *= enMano.Def.velocidadAlLlevar;
                return m;
            }
        }
        bool Pesado => ConCarrito || (enMano && enMano.Def.velocidadAlLlevar < 0.99f);

        void Update()
        {
            if (red && !red.IsSpawned) return;
            if (!EsPropio) { ActualizarRemoto(); return; }

            var gp = GestorPartida.Instancia;
            bool jugando = !gp || gp.ControlActivo;
            if (camara && Mathf.Abs(camara.fieldOfView - Opciones.CampoVision) > 0.1f) camara.fieldOfView = Opciones.CampoVision;
            Cursor.lockState = jugando ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !jugando;
            if (Aturdido > 0) Aturdido -= Time.deltaTime;

            Vector3 dir = Vector3.zero;
            bool corriendo = false;
            if (jugando)
            {
                float s = sensibilidad * Opciones.Sensibilidad;
                Girar(Input.GetAxis("Mouse X") * s, (Opciones.InvertirY ? 1 : -1) * Input.GetAxis("Mouse Y") * s);
                if (Aturdido <= 0)
                {
                    if (Input.GetKey(arriba)) dir += transform.forward;
                    if (Input.GetKey(abajo)) dir -= transform.forward;
                    if (Input.GetKey(derecha)) dir += transform.right;
                    if (Input.GetKey(izquierda)) dir -= transform.right;
                    corriendo = Input.GetKey(correr) && !Pesado;
                    if (Input.GetKeyDown(saltar)) Saltar();
                }
                if (Input.GetKeyDown(cambiarVista)) CambiarVista(!primeraPersona);
                if (Input.GetKeyDown(soltarSuelo)) SoltarAlSuelo();
                if (Input.GetKeyDown(dejarCarrito)) DejarCarrito();
                if (Input.GetKeyDown(cambiarPieza)) CambiarSeleccion();
            }
            Mover(dir.normalized * (corriendo ? velocidadCorrer / velocidad : 1f), Time.deltaTime);

            BuscarEstacion();
            if (PideAlAnfitrion)
            {
                // lo que se pidió reparar desde el último fotograma (teclado o prueba) se le dice al anfitrión
                int r = Red.Ref(trabajoPedido);
                if (red.trabajandoEn.Value != r) red.trabajandoEn.Value = r;
                Trabajando = trabajoPedido;
                trabajoPedido = null;
            }
            else Trabajando = false;
            if (jugando && Aturdido <= 0)
            {
                if (Input.GetKeyDown(accion)) PulsarAccion();
                if (Input.GetKey(trabajar) || Input.GetMouseButton(0)) MantenerTrabajo(Time.deltaTime);
            }
            Animar();
        }

        /// <summary>Personaje de otro jugador: se mueve solo (le llega por la red). En el anfitrión, además repara lo que pida.</summary>
        void ActualizarRemoto()
        {
            float dt = Time.deltaTime;
            var d = transform.position - posAnterior; d.y = 0;
            posAnterior = transform.position;
            if (dt > 0) velActual = Mathf.Lerp(velActual, d.magnitude / dt, 0.5f);
            if (Aturdido > 0) Aturdido -= dt;
            if (Red.EsServidor)
            {
                Trabajando = false;
                var e = Red.Resolver(red.trabajandoEn.Value);
                if (e && Alcanza(e, 2.5f))
                {
                    ForzarMirando(e);
                    using (Red.Como(this)) e.Trabajar(this, dt);
                }
            }
            else Trabajando = trabajandoEspejo;
            Animar();
        }

        void Animar()
        {
            if (!animator) return;
            animator.SetFloat("Velocidad", velActual, 0.1f, Time.deltaTime);
            animator.SetBool("Trabajando", Trabajando);
        }

        void LateUpdate()
        {
            // en tercera persona, la cámara se acerca si hay algo detrás (no atraviesa racks ni paredes)
            if (primeraPersona || !camara || !EsPropio) return;
            var deseada = ojos.TransformPoint(offsetTerceraPersona);
            var dir = deseada - ojos.position;
            if (Physics.SphereCast(ojos.position, 0.2f, dir.normalized, out var hit, dir.magnitude, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(transform))
                camara.transform.position = ojos.position + dir.normalized * Mathf.Max(0.3f, hit.distance - 0.1f);
            else
                camara.transform.localPosition = offsetTerceraPersona;
        }

        // ------------------------------------------------------------------ red
        /// <summary>Lo llama JugadorRed al aparecer: cámara y oído solo en el mío; los demás se ven enteros.</summary>
        public void PrepararRed(bool propio)
        {
            if (camara)
            {
                camara.enabled = propio;
                camara.tag = propio ? "MainCamera" : "Untagged";
                var oido = camara.GetComponent<AudioListener>();
                if (oido) oido.enabled = propio;
            }
            if (!propio) { primeraPersona = false; AplicarVista(); }
            posAnterior = transform.position;
        }

        public void PonerPitch(float p)
        {
            Pitch = p;
            ojos.localRotation = Quaternion.Euler(Pitch, 0, 0);
        }

        public void ForzarMirando(Estacion e) { Mirando = e; }

        /// <summary>¿Está lo bastante cerca para usarla? (el anfitrión lo comprueba antes de hacer caso)</summary>
        public bool Alcanza(Estacion e, float margen = 1.2f)
        {
            var c = e.GetComponent<Collider>();
            var p = c && c.enabled ? c.ClosestPoint(ojos.position) : e.transform.position;
            return Vector3.Distance(p, ojos.position) <= alcance + margen;
        }

        public void Aturdir(float segundos) { Aturdido = Mathf.Max(Aturdido, segundos); }

        public void Teletransportar(Vector3 p)
        {
            cc.enabled = false;
            transform.position = p;
            cc.enabled = true;
            velVertical = Vector3.zero; velHorizontal = Vector3.zero;
            posAnterior = p;
        }

        /// <summary>Tira lo que lleve (al empezar un turno nuevo).</summary>
        public void Vaciar()
        {
            if (enMano) Destroy(enMano.gameObject);
            enMano = null;
            foreach (var o in carga) if (o) Destroy(o.gameObject);
            carga.Clear();
            ConCarrito = false;
            if (carro) carro.gameObject.SetActive(false);
        }

        /// <summary>En los demás ordenadores: copia lo que lleva según la foto del anfitrión.</summary>
        public void EspejoEstado(bool conCarro, int sel, bool trabajando, Objeto mano, List<Objeto> lista)
        {
            if (ConCarrito != conCarro) { ConCarrito = conCarro; carro.gameObject.SetActive(conCarro); }
            seleccion = sel;
            trabajandoEspejo = trabajando;
            enMano = mano;
            carga.Clear();
            carga.AddRange(lista);
        }

        // ------------------------------------------------------------------ movimiento
        /// <summary>Salta si está en el suelo y no lleva nada pesado.</summary>
        public void Saltar()
        {
            if (Pesado) { GestorPartida.Instancia?.Aviso("Con esto encima no puedes saltar"); return; }
            if (cc.isGrounded || Mathf.Abs(velVertical.y + 0.5f) < 0.01f) saltoPendiente = true;
        }

        public void Girar(float yaw, float pitch)
        {
            transform.Rotate(0, yaw, 0);
            Pitch = Mathf.Clamp(Pitch + pitch, -80f, 80f);
            ojos.localRotation = Quaternion.Euler(Pitch, 0, 0);
        }

        /// <summary>Orienta la vista hacia un punto del mundo.</summary>
        public void MirarA(Vector3 punto)
        {
            var d = punto - ojos.position;
            var plano = new Vector3(d.x, 0, d.z);
            if (plano.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(plano);
            Pitch = Mathf.Clamp(-Mathf.Atan2(d.y, plano.magnitude) * Mathf.Rad2Deg, -80f, 80f);
            ojos.localRotation = Quaternion.Euler(Pitch, 0, 0);
        }

        /// <summary>Mueve en coordenadas del mundo. 'dir' incluye el extra de correr (1 = andar).</summary>
        public void Mover(Vector3 dir, float dt)
        {
            // ¿pisando un charco? Se resbala: cuesta frenar y girar
            Resbalando = Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var suelo, 0.6f, ~0, QueryTriggerInteraction.Collide)
                         && suelo.collider.GetComponentInParent<Charco>();
            var deseada = dir * velocidad * Multiplicador;
            velHorizontal = Resbalando ? Vector3.Lerp(velHorizontal, deseada, dt * 0.9f) : deseada;

            if (saltoPendiente) { velVertical = Vector3.up * Mathf.Sqrt(2f * -Physics.gravity.y * alturaSalto); saltoPendiente = false; }
            else if (cc.isGrounded && velVertical.y <= 0) velVertical = Vector3.down * 0.5f;
            else velVertical += Physics.gravity * dt;

            var antes = transform.position;
            cc.Move((velHorizontal + velVertical) * dt);
            var d = transform.position - antes; d.y = 0;
            velActual = dt > 0 ? d.magnitude / dt : 0;
            posAnterior = transform.position;
        }

        /// <summary>Tropieza (cable por el suelo): se le cae lo que lleva y se queda un momento quieto.
        /// Lo decide quien lleva la partida.</summary>
        public void Tropezar()
        {
            if (Aturdido > 0) return;
            Aturdido = 0.8f;
            using (Red.Como(this))
            {
                if (Lleva) EjecutarSoltarAlSuelo();
                GestorPartida.Instancia?.Aviso("¡Tropiezas con un cable!");
            }
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Error, transform.position);
            if (red && !red.IsOwner) red.AturdirRpc(0.8f);
        }

        // ------------------------------------------------------------------ vista
        public void CambiarVista(bool primera) { primeraPersona = primera; AplicarVista(); }

        void AplicarVista()
        {
            if (animator)
                foreach (var r in animator.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = primeraPersona ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            if (!camara) return;
            camara.transform.localPosition = primeraPersona ? Vector3.zero : offsetTerceraPersona;
            camara.transform.localRotation = Quaternion.identity;
        }

        // ------------------------------------------------------------------ interacción
        /// <summary>Busca la estación a la que apunta el punto de mira.</summary>
        public void BuscarEstacion()
        {
            Estacion e = null;
            var rayo = new Ray(ojos.position, ojos.forward);
            if (Physics.SphereCast(rayo, 0.12f, out var hit, alcance, ~0, QueryTriggerInteraction.Collide) && !hit.collider.transform.IsChildOf(transform))
                e = hit.collider.GetComponentInParent<Estacion>();
            if (Mirando != e)
            {
                if (Mirando) Mirando.Resaltar(false);
                if (e) e.Resaltar(true);
                Mirando = e;
            }
        }

        public void PulsarAccion()
        {
            if (PideAlAnfitrion) { if (Mirando) red.Pedir(Red.Accion.Pulsar, Red.Ref(Mirando)); return; }
            using (Red.Como(this)) EjecutarPulsar();
        }

        public void MantenerTrabajo(float dt)
        {
            if (PideAlAnfitrion) { trabajoPedido = Mirando; return; }
            using (Red.Como(this)) { if (Mirando) Mirando.Trabajar(this, dt); }
        }

        /// <summary>Deja lo que lleva en el suelo, delante.</summary>
        public void SoltarAlSuelo()
        {
            if (PideAlAnfitrion) { red.Pedir(Red.Accion.SoltarSuelo, 0); return; }
            using (Red.Como(this)) EjecutarSoltarAlSuelo();
        }

        /// <summary>Aparca el carrito delante, con lo que lleve.</summary>
        public void DejarCarrito()
        {
            if (PideAlAnfitrion) { red.Pedir(Red.Accion.DejarCarrito, 0); return; }
            using (Red.Como(this)) EjecutarDejarCarrito();
        }

        public void CambiarSeleccion()
        {
            if (PideAlAnfitrion) { red.Pedir(Red.Accion.CambiarSeleccion, 0); return; }
            EjecutarCambiarSeleccion();
        }

        // ---- lo que hace de verdad quien lleva la partida ----
        public void EjecutarPulsar() { if (Mirando) Mirando.Pulsar(this); }

        public void EjecutarSoltarAlSuelo()
        {
            var o = Soltar();
            if (o) EnSuelo.Crear(o, PuntoSuelo(), transform.rotation);
        }

        public void EjecutarCambiarSeleccion()
        {
            if (carga.Count < 2) return;
            seleccion = (seleccion + 1) % carga.Count;
            RecolocarCarga();
        }

        public void EjecutarDejarCarrito()
        {
            if (!ConCarrito) return;
            ConCarrito = false;
            carro.gameObject.SetActive(false);
            var p = PuntoSuelo() + transform.forward * 0.3f;
            Carrito.Crear(p, transform.rotation, new List<Objeto>(carga));
            carga.Clear();
        }

        public void Coger(Objeto o)
        {
            if (o == null) return;
            if (!PuedeCoger) { EnSuelo.Crear(o, PuntoSuelo(), transform.rotation); return; }
            if (ConCarrito)
            {
                carga.Add(o);
                seleccion = carga.Count - 1;
                RecolocarCarga();
            }
            else
            {
                enMano = o;
                o.Colocar(mano);
                var et = o.transform.Find("Etiqueta"); if (et) et.gameObject.SetActive(false);   // el nombre sale en el HUD
            }
            if (EsPropio)
                foreach (var r in o.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Coger, transform.position);
        }

        public Objeto Soltar()
        {
            Objeto o;
            if (ConCarrito)
            {
                if (carga.Count == 0) return null;
                seleccion = Mathf.Clamp(seleccion, 0, carga.Count - 1);
                o = carga[seleccion];
                carga.RemoveAt(seleccion);
                seleccion = Mathf.Clamp(seleccion, 0, Mathf.Max(0, carga.Count - 1));
                RecolocarCarga();
            }
            else { o = enMano; enMano = null; }
            if (o)
            {
                o.transform.localScale = Vector3.one;
                foreach (var r in o.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var et = o.transform.Find("Etiqueta"); if (et) et.gameObject.SetActive(true);
            }
            return o;
        }

        /// <summary>Cambia lo que lleva en la mano por otro objeto (p. ej. el destornillador se queda sin batería).</summary>
        public void Cambiar(ObjetoDef nuevo)
        {
            var viejo = Soltar();
            if (viejo) Destroy(viejo.gameObject);
            Coger(Objeto.Crear(nuevo, transform.position));
        }

        Vector3 PuntoSuelo()
        {
            var p = transform.position + transform.forward * 0.9f;
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 3f, ~0, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
            return p;
        }

        // ------------------------------------------------------------------ carrito
        void CrearCarroVisual()
        {
            carro = new GameObject("Carrito (empujando)").transform;
            carro.SetParent(transform, false);
            carro.localPosition = new Vector3(0, 0, 0.85f);
            Carrito.ConstruirVisual(carro);
            carro.gameObject.SetActive(false);
        }

        /// <summary>Empieza a empujar un carrito (con lo que llevara dentro).</summary>
        public bool CogerCarrito(List<Objeto> contenido)
        {
            if (ConCarrito || enMano) { GestorPartida.Instancia?.Aviso("Suelta lo que llevas para empujar el carrito"); return false; }
            ConCarrito = true;
            carro.gameObject.SetActive(true);
            carga.Clear();
            carga.AddRange(contenido);
            seleccion = 0;
            RecolocarCarga();
            return true;
        }

        void RecolocarCarga()
        {
            for (int i = 0; i < carga.Count; i++)
            {
                var o = carga[i];
                o.Colocar(carro, new Vector3(-0.25f + 0.25f * (i % 3), 0.82f + 0.25f * (i / 3), 0));
                var et = o.transform.Find("Etiqueta"); if (et) et.gameObject.SetActive(true);
                o.transform.localScale = Vector3.one * (i == seleccion ? 1.15f : 0.85f);
            }
        }
    }
}
