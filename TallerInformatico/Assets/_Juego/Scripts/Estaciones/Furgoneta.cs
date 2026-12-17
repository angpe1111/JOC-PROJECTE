using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Furgoneta del proveedor. Cuando se paga un pedido, sale; al rato entra marcha atrás por la persiana del muelle
    /// con las cajas dentro. Con E en las puertas de atrás se saca una caja (a mano o al carrito). Cuando queda vacía,
    /// cierra y se va; hasta entonces no se puede pedir otra vez.
    /// El anfitrión decide fase, tiempo y carga; los demás lo copian de la foto y mueven el dibujo igual.
    /// </summary>
    public class Furgoneta : Estacion
    {
        public enum Fase : byte { Fuera, Llegando, Aparcada, Saliendo }

        public static Furgoneta Instancia { get; private set; }

        [Header("Dibujo (lo pone el creador de la escena)")]
        public Transform cuerpo;          // la furgoneta entera; se mueve sola, la estación (las puertas) se queda quieta
        public Transform persiana;        // la persiana del muelle: sube al entrar y baja al irse
        public Transform puertas;         // puertas traseras abiertas: solo con la furgoneta aparcada
        public Transform puertasCerradas; // el portón cerrado, el resto del tiempo
        public Vector3 posAparcada;       // posición local del cuerpo aparcado
        public Vector3 recorrido = new Vector3(0, 0, -14f);   // desde dónde viene (local)

        [Header("Tiempos")]
        public float espera = 12f;        // desde que se paga hasta que asoma
        public float entrada = 5f;        // maniobra de entrada (y de salida)

        public Fase Estado { get; private set; }
        float t;
        readonly List<ObjetoDef> carga = new List<ObjetoDef>();
        public int Cajas => carga.Count;
        public bool Libre => Estado == Fase.Fuera;
        /// <summary>Segundos que faltan para que llegue (0 si ya está).</summary>
        public float FaltaParaLlegar => Estado == Fase.Llegando ? Mathf.Max(0, espera + entrada - t) : 0;

        protected override void Awake()
        {
            altoMesa = 0.75f;
            base.Awake();
            Instancia = this;
            Dibujar();
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        /// <summary>El anfitrión manda la furgoneta con estas cajas.</summary>
        public bool Enviar(List<ObjetoDef> cajas)
        {
            if (!Red.Simula || Estado != Fase.Fuera || cajas == null || cajas.Count == 0) return false;
            carga.Clear(); carga.AddRange(cajas);
            Estado = Fase.Llegando; t = 0;
            return true;
        }

        void Update()
        {
            if (Red.Simula)
            {
                var gp = GestorPartida.Instancia;
                if (!gp || gp.Jugando)
                {
                    t += Time.deltaTime;
                    switch (Estado)
                    {
                        case Fase.Llegando:
                            if (t >= espera + entrada)
                            {
                                Estado = Fase.Aparcada; t = 0;
                                gp?.Aviso("¡Ha llegado la furgoneta! Descargadla y llevad las cajas al almacén");
                                GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Pitido, transform.position);
                            }
                            break;
                        case Fase.Aparcada:
                            if (carga.Count == 0 && t > 1f) { Estado = Fase.Saliendo; t = 0; }
                            break;
                        case Fase.Saliendo:
                            if (t >= entrada) { Estado = Fase.Fuera; t = 0; }
                            break;
                    }
                }
            }
            else t += Time.deltaTime;   // entre fotos, para que el movimiento no vaya a saltos
            Dibujar();
        }

        /// <summary>Coloca cuerpo, puertas y persiana según la fase (igual en todos los ordenadores).</summary>
        void Dibujar()
        {
            float fuera;   // 1 = lejos, 0 = aparcada
            switch (Estado)
            {
                case Fase.Llegando:
                    fuera = t < espera ? 1f : 1f - Suave(Mathf.Clamp01((t - espera) / entrada));
                    break;
                case Fase.Saliendo: fuera = Suave(Mathf.Clamp01(t / entrada)); break;
                case Fase.Aparcada: fuera = 0f; break;
                default: fuera = 1f; break;
            }
            if (cuerpo)
            {
                bool visible = fuera < 0.999f;
                if (cuerpo.gameObject.activeSelf != visible) cuerpo.gameObject.SetActive(visible);
                cuerpo.localPosition = posAparcada + recorrido * fuera;
            }
            if (puertas) puertas.gameObject.SetActive(Estado == Fase.Aparcada);
            if (puertasCerradas) puertasCerradas.gameObject.SetActive(Estado != Fase.Aparcada);
            if (persiana)
            {
                // la persiana sube 2 s antes de que asome y baja al terminar de salir (el pivote está arriba)
                float abierta;
                switch (Estado)
                {
                    case Fase.Llegando: abierta = Mathf.Clamp01((t - (espera - 2f)) / 2f); break;
                    case Fase.Aparcada: abierta = 1f; break;
                    case Fase.Saliendo: abierta = 1f - Mathf.Clamp01((t - entrada * 0.75f) / (entrada * 0.25f)); break;
                    default: abierta = 0f; break;
                }
                persiana.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.1f, abierta), 1f);
            }
        }

        static float Suave(float x) => x * x * (3f - 2f * x);

        public override void Pulsar(Jugador j)
        {
            var gp = GestorPartida.Instancia;
            if (Estado != Fase.Aparcada)
            {
                gp?.Aviso(Estado == Fase.Llegando ? "La furgoneta todavía no ha llegado" : "No hay ninguna furgoneta: haced un pedido al encargado");
                return;
            }
            if (carga.Count == 0) return;
            if (!j.PuedeCoger) { gp?.Aviso(j.ConCarrito ? "El carrito está lleno" : "Ya llevas algo en la mano"); return; }
            var def = carga[carga.Count - 1];
            carga.RemoveAt(carga.Count - 1);
            j.Coger(Objeto.Crear(def, ancla.position));
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Coger, transform.position);
        }

        /// <summary>¿Queda alguna caja que cumpla esto? (lo usa el mozo de almacén)</summary>
        public bool TieneCaja(System.Func<ObjetoDef, bool> sirve)
        {
            if (Estado != Fase.Aparcada) return false;
            foreach (var c in carga) if (c && sirve(c)) return true;
            return false;
        }

        /// <summary>El mozo de almacén saca una caja que cumpla esto (la última que haya). Null si no hay.</summary>
        public ObjetoDef SacarCaja(System.Func<ObjetoDef, bool> sirve)
        {
            if (!Red.Simula || Estado != Fase.Aparcada) return null;
            for (int i = carga.Count - 1; i >= 0; i--)
                if (carga[i] && sirve(carga[i])) { var c = carga[i]; carga.RemoveAt(i); return c; }
            return null;
        }

        public override bool Acepta(ObjetoDef def) => false;

        // ------------------------------------------------------------------ red
        public override void EscribirRed(FastBufferWriter w)
        {
            base.EscribirRed(w);
            w.WriteValueSafe((byte)Estado); w.WriteValueSafe(t);
            var gp = GestorPartida.Instancia;
            w.WriteValueSafe((byte)carga.Count);
            foreach (var d in carga) w.WriteValueSafe((short)(gp ? gp.IndiceObjeto(d) : -1));
        }

        public override void LeerRed(FastBufferReader r)
        {
            base.LeerRed(r);
            r.ReadValueSafe(out byte e); r.ReadValueSafe(out float tt);
            Estado = (Fase)e; t = tt;
            r.ReadValueSafe(out byte n);
            carga.Clear();
            var gp = GestorPartida.Instancia;
            for (int i = 0; i < n; i++) { r.ReadValueSafe(out short id); var d = gp ? gp.ObjetoPorIndice(id) : null; if (d) carga.Add(d); }
        }
    }
}
