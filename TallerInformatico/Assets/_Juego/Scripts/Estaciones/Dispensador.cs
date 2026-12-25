using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Mostrador de piezas: tiene un número limitado (se ven encima, ordenadas, las que quedan).
    /// Coger gasta una; devolver una igual la guarda si cabe; vaciar encima una caja del pedido suma sus piezas.
    /// Los extintores de pared no se gastan.
    /// </summary>
    public class Dispensador : Estacion
    {
        public ObjetoDef objeto;
        [Tooltip("Piezas al empezar el turno")]
        public int existencias = 4;
        [Tooltip("Lo que cabe en el hueco")]
        public int maximo = 8;
        [Tooltip("No se acaba nunca, aunque se vea lleno como los demás (circuito)")]
        public bool sinFin;

        /// <summary>Los extintores son herramienta, no pieza: no se gastan (ni los de pared ni los de estante).</summary>
        public bool Ilimitado => esDecoradoPared || (objeto && objeto.nombre != null && objeto.nombre.ToLowerInvariant().Contains("extintor"));
        GameObject[] cajitas;
        int mostradas = -1;

        [HideInInspector] public bool esDecoradoPared;

        protected override void Awake()
        {
            base.Awake();
            if (objeto && !esDecoradoPared)
            {
                if (Ilimitado || !mueble)
                {
                    // muestra de la pieza encima
                    var muestra = Objeto.Crear(objeto, ancla.position);
                    muestra.Colocar(ancla);
                    muestra.enabled = false;
                }
                CrearHuecos();

                // Hacer cogibles también los extintores 3D colgados en las paredes del escenario
                if (objeto.nombre != null && objeto.nombre.ToLowerInvariant().Contains("extintor"))
                    ActivarExtintoresDePared(objeto);
            }
        }

        float mirar;
        /// <summary>
        /// La foto de la pieza con un aro de tantos trozos como caben: encendidos, los que quedan. De cerca se ven todos los
        /// mostradores; el de una pieza que hace falta en ese momento se ve desde cualquier sitio.
        /// </summary>
        void Cartel()
        {
            if (!objeto || Time.time < mirar) return;
            mirar = Time.time + 0.2f;
            if (!cartel) cartel = CartelIcono.Crear(transform, new Vector3(0, altoMesa + (esDecoradoPared ? 0.55f : 0.8f), 0), 0.52f, true, 4.5f);
            bool falta = Necesidades.Falta(objeto), vacio = !Ilimitado && existencias <= 0;
            cartel.SoloCerca = !falta;
            cartel.Escala = falta ? 1.25f : 1f;
            var aro = vacio ? Tema.Peligro : falta ? Tema.Acento : !Ilimitado && existencias <= 2 ? Tema.Hex(0xF08A3C) : Tema.Crema;
            var f = Ilimitado ? CartelIcono.Foto(objeto, falta ? Tema.Acento : objeto.color) : CartelIcono.Foto(objeto, aro, vacio ? 1f : existencias / (float)maximo, vacio ? 0 : maximo);
            f.apagada = vacio;
            if (vacio) { f.aviso = "tienda"; f.colorAviso = Tema.Peligro; }   // hay que pedirlo
            cartel.Poner(f);
        }

        /// <summary>Lo usa el creador de la escena: convierte un objeto decorado (el extintor colgado) en dispensador.</summary>
        public void ConfigurarDePared(ObjetoDef def, float alto, Vector3 lado)
        {
            objeto = def; esDecoradoPared = true; altoMesa = alto; frente = lado;
        }

        static void ActivarExtintoresDePared(ObjetoDef defExtintor)
        {
            var existentes = new System.Collections.Generic.List<Vector3>();
            foreach (var d0 in FindObjectsByType<Dispensador>())
                if (d0 && d0.objeto == defExtintor) existentes.Add(d0.transform.position);

            foreach (var col in FindObjectsByType<Collider>())
            {
                if (!col) continue;
                string nom = col.gameObject.name.ToLowerInvariant();
                if (!nom.Contains("extintor") || nom.Contains("cartel")) continue;
                if (col.GetComponentInParent<Dispensador>()) continue;

                var b = col.bounds;
                if (b.size.sqrMagnitude < 0.001f) continue;
                var posBase = new Vector3(b.center.x, 0f, b.center.z);

                bool yaHayUno = false;
                for (int i = 0; i < existentes.Count; i++)
                {
                    var dx = existentes[i].x - posBase.x;
                    var dz = existentes[i].z - posBase.z;
                    if (dx * dx + dz * dz < 1.0f) { yaHayUno = true; break; }
                }
                if (yaHayUno) continue;

                var go = new GameObject("Extintor_Pared");
                go.transform.position = posBase;
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = new Vector3(0f, Mathf.Max(0.6f, b.center.y), 0f);
                box.size = new Vector3(
                    Mathf.Max(0.85f, b.size.x + 0.35f),
                    Mathf.Max(1.2f, b.size.y + 0.3f),
                    Mathf.Max(0.85f, b.size.z + 0.35f));

                var d = go.AddComponent<Dispensador>();
                d.esDecoradoPared = true;
                d.objeto = defExtintor;
                d.altoMesa = Mathf.Max(0.8f, b.center.y);
                if (d.ancla) d.ancla.localPosition = new Vector3(0f, d.altoMesa, 0f);
                existentes.Add(posBase);
            }
        }

        /// <summary>Las piezas que se ven en el mostrador (una por unidad).</summary>
        void CrearHuecos()
        {
            if (Ilimitado) return;
            if (mueble) cajitas = MuebleMesa.Piezas(mueble, objeto, maximo);
            else CrearCajitas();
            Mostrar();
        }

        void CrearCajitas()
        {
            cajitas = new GameObject[maximo];
            var c = Color.Lerp(objeto.color, new Color(0.7f, 0.54f, 0.34f), 0.55f);
            for (int i = 0; i < maximo; i++)
            {
                int col = i % 4, fila = (i / 4) % 2, capa = i / 8;
                var p = new Vector3(-0.3f + col * 0.2f, altoMesa + 0.06f + capa * 0.11f, 0.12f + fila * 0.16f);
                cajitas[i] = Paleta.Forma(PrimitiveType.Cube, transform, p, new Vector3(0.16f, 0.1f, 0.13f), c);
                cajitas[i].name = "Hueco";
                var col0 = cajitas[i].GetComponent<Collider>(); if (col0) Destroy(col0);
            }
        }

        void Mostrar()
        {
            if (cajitas == null || mostradas == existencias) return;
            mostradas = existencias;
            for (int i = 0; i < cajitas.Length; i++) if (cajitas[i]) cajitas[i].SetActive(i < existencias);
        }

        void Update() { Mostrar(); Cartel(); }

        public override void Pulsar(Jugador j)
        {
            if (!objeto) return;
            var gp = GestorPartida.Instancia;
            var lleva = j.Lleva;
            // una caja del pedido: se vacía aquí si es de esta pieza y cabe entera
            if (lleva && lleva.Def.contenidoCaja)
            {
                if (Ilimitado) return;
                if (lleva.Def.contenidoCaja != objeto) { gp?.Aviso($"[caja] [flecha] [p:{lleva.Def.contenidoCaja.nombre}]"); return; }
                int libres = maximo - existencias;
                if (libres <= 0) { gp?.Aviso($"[p:{objeto.nombre}] {existencias}/{maximo}"); return; }
                if (lleva.Def.unidadesCaja > libres) { gp?.Aviso($"[caja] [cruz] [p:{objeto.nombre}] {existencias}/{maximo}"); return; }
                existencias += lleva.Def.unidadesCaja;
                Destroy(j.Soltar().gameObject);
                GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Coger, transform.position);
                return;
            }
            if (!j.ConCarrito && lleva && lleva.Def == objeto)   // devolverla
            {
                if (!Ilimitado && !sinFin && existencias >= maximo) { gp?.Aviso($"[p:{objeto.nombre}] {existencias}/{maximo}"); return; }
                if (!Ilimitado && !sinFin) existencias++;
                Destroy(j.Soltar().gameObject);
                return;
            }
            if (!Ilimitado && existencias <= 0) { gp?.Aviso($"[p:{objeto.nombre}] 0 [flecha] [tienda]"); return; }
            if (j.PuedeCoger)
            {
                if (!Ilimitado && !sinFin) existencias--;
                j.Coger(Objeto.Crear(objeto, ancla.position));
            }
            else gp?.Aviso(j.ConCarrito ? "[carro] [cruz]" : "[mano] [cruz]");
        }

        /// <summary>Mete n piezas (lo que quepa). Devuelve cuántas ha metido. Lo usa el mozo de almacén.</summary>
        public int Rellenar(int n)
        {
            if (Ilimitado || n <= 0) return 0;
            int mete = Mathf.Min(n, maximo - existencias);
            if (mete > 0) existencias += mete;
            return Mathf.Max(0, mete);
        }

        public override bool Acepta(ObjetoDef def) => false;

        public override void EscribirRed(FastBufferWriter w) { base.EscribirRed(w); w.WriteValueSafe((byte)Mathf.Clamp(existencias, 0, 255)); }
        public override void LeerRed(FastBufferReader r) { base.LeerRed(r); r.ReadValueSafe(out byte e); existencias = e; }
    }
}
