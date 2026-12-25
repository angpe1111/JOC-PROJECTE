using Unity.Netcode;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Base de todo lo que hay en el taller con lo que se interactúa: encimeras, cajas de piezas,
    /// mesas de montaje, estaciones, entrega, papelera...
    /// Comportamiento por defecto = encimera: deja o coge un objeto.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Estacion : MonoBehaviour
    {
        [Tooltip("Punto donde se coloca el objeto. Si está vacío se crea encima de la mesa.")]
        [SerializeField] protected Transform ancla;
        [SerializeField] protected float altoMesa = 0.9f;
        [Tooltip("Lado por el que se usa (en el mundo). Si es cero, se calcula según la pared más cercana.")]
        public Vector3 frente;

        public Objeto Contenido { get; protected set; }
        GameObject resalte;

        protected virtual void Awake()
        {
            if (!ancla)
            {
                ancla = new GameObject("Ancla").transform;
                ancla.SetParent(transform, false);
                ancla.localPosition = new Vector3(0, altoMesa, 0);
            }
            // marco amarillo que aparece cuando un jugador la está mirando
            var col = GetComponent<BoxCollider>();
            centroMarco = new Vector3(col.center.x, altoMesa + 0.015f, col.center.z);
            tamMarco = col.size;
            mueble = MuebleMesa.Vestir(this);
            if (MarcoCenido) CenirMarco();
            // el rótulo con letras de la escena se cambia por un cartel con un dibujo
            var rotulo = transform.Find("Etiqueta");
            if (rotulo && rotulo.GetComponent<TextMesh>()) { rotulo.gameObject.SetActive(false); Destroy(rotulo.gameObject); }
            if (IconoCartel != null) PonerCartel(IconoCartel);
        }

        /// <summary>Dibujo del cartel que se ve encima al acercarse (null = sin cartel, o lo pone cada clase).</summary>
        protected virtual string IconoCartel => null;
        protected CartelIcono cartel;

        protected void PonerCartel(string icono, float alto = 0.85f)
        {
            if (!cartel) cartel = CartelIcono.Crear(transform, new Vector3(0, altoMesa + alto, 0), 0.5f, true);
            cartel.Poner(CartelIcono.Dibujo(icono, Tema.Linea));
        }

        /// <summary>¿Su mueble es más pequeño que la caja de choque? (teléfono, papelera, patito): el marco se ajusta a lo que se ve.</summary>
        protected virtual bool MarcoCenido => false;

        void CenirMarco()
        {
            float mayor = 0; var b = new Bounds();   // la pieza que más planta ocupa es el mueble; lo que lleva encima no cuenta
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                if (r.GetComponent<TextMesh>()) continue;
                var l = Objeto.LimitesLocales(transform, r.gameObject);
                if (l.size.x * l.size.z > mayor) { mayor = l.size.x * l.size.z; b = l; }
            }
            if (mayor <= 0) return;
            // en un mueble, a ras del tablero; en algo pequeño (el patito), alrededor de donde se apoya
            centroMarco = new Vector3(b.center.x, b.size.y > 0.5f ? b.max.y + 0.015f : b.min.y + 0.035f, b.center.z);
            tamMarco = b.size;
        }

        /// <summary>La mesa que se ve (su -Z mira al jugador), o null si esta estación tiene otro mueble.</summary>
        protected Transform mueble;

        Vector3 centroMarco, tamMarco;
        public void Resaltar(bool si)
        {
            if (si && !resalte)
            {
                resalte = new GameObject("Esquinas de selección");
                resalte.transform.SetParent(transform, false);
                var oro = new Color(1f,0.62f,0.045f);
                for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                for (int eje = 0; eje < 2; eje++)
                {
                    float dx = eje == 0 ? Mathf.Min(0.34f,tamMarco.x*0.32f) : 0.055f;
                    float dz = eje == 1 ? Mathf.Min(0.34f,tamMarco.z*0.32f) : 0.055f;
                    Vector3 p = new Vector3(x*(tamMarco.x+0.12f-dx),0,z*(tamMarco.z+0.12f-dz))*0.5f;
                    var barra = Paleta.Forma(PrimitiveType.Cube,resalte.transform,p,new Vector3(dx,0.065f,dz),oro);
                    barra.GetComponent<Renderer>().sharedMaterial = Paleta.Luz(oro,1.35f);
                }
                resalte.transform.localPosition = centroMarco;
            }
            if (resalte && resalte.activeSelf != si) resalte.SetActive(si);
        }

        public void AnimarMarco()
        {
            if (resalte) resalte.transform.localPosition = centroMarco + Vector3.up*(0.022f*Mathf.Sin(Time.time*5f));
        }

        /// <summary>Botón de acción (coger / dejar).</summary>
        public virtual void Pulsar(Jugador j)
        {
            if (j.Lleva != null && Contenido == null && Acepta(j.Lleva.Def)) Poner(j.Soltar());
            else if (j.PuedeCoger && Contenido != null) j.Coger(Quitar());
        }

        /// <summary>Botón de trabajar, mientras se mantiene pulsado.</summary>
        public virtual void Trabajar(Jugador j, float dt) { }

        public virtual bool Acepta(ObjetoDef def) => true;

        /// <summary>Estado para la foto de red (el anfitrión lo escribe, los demás lo copian).
        /// Las clases hijas añaden lo suyo después de llamar a la base.</summary>
        public virtual void EscribirRed(FastBufferWriter w) { w.WriteValueSafe(Red.IdObjeto(Contenido)); }
        public virtual void LeerRed(FastBufferReader r) { r.ReadValueSafe(out int id); Contenido = Red.ObjetoPorId(id); }

        public void Poner(Objeto o)
        {
            Contenido = o;
            o.Colocar(ancla);
            AlPoner(o);
        }

        public Objeto Quitar()
        {
            var o = Contenido;
            Contenido = null;
            AlQuitar(o);
            return o;
        }

        /// <summary>Cambia lo que hay encima por otro objeto (al terminar un proceso, al quemarse...).</summary>
        protected void Reemplazar(ObjetoDef nuevo)
        {
            if (Contenido) Destroy(Contenido.gameObject);
            Contenido = null;
            Poner(Objeto.Crear(nuevo, ancla.position));
        }

        protected virtual void AlPoner(Objeto o) { }
        protected virtual void AlQuitar(Objeto o) { }

        static float paredXCache = -1, paredZCache;
        /// <summary>Hasta dónde llega la sala (antes estaba escrito a mano: 14 y 9). Se calcula una vez con las
        /// paredes del mapa (objetos llamados "Pared"), dejando 1,2 m de margen.</summary>
        static (float, float) Paredes()
        {
            if (paredXCache < 0)
            {
                float x = 0, z = 0;
                foreach (var c in FindObjectsByType<Collider>(FindObjectsInactive.Exclude))
                    if (c.name == "Pared") { x = Mathf.Max(x, Mathf.Abs(c.bounds.center.x)); z = Mathf.Max(z, Mathf.Abs(c.bounds.center.z)); }
                paredXCache = x > 2f ? x - 1.2f : 14f;
                paredZCache = z > 2f ? z - 1.2f : 9f;
            }
            return (paredXCache, paredZCache);
        }

        /// <summary>Punto donde se coloca un jugador para usarla: delante de la cara libre
        /// (la que no da a la pared más cercana; en el centro, la que mira al centro).</summary>
        public virtual Vector3 PuntoDeUso
        {
            get
            {
                var p = transform.position;
                if (frente.sqrMagnitude > 0.01f) return p + new Vector3(frente.x, 0, frente.z).normalized * 1.0f;
                var (paredX, paredZ) = Paredes();
                float dx = paredX - Mathf.Abs(p.x), dz = paredZ - Mathf.Abs(p.z);
                Vector3 dir;
                if (Mathf.Min(dx, dz) < 2f)
                    dir = dz < dx ? new Vector3(0, 0, -Mathf.Sign(p.z)) : new Vector3(-Mathf.Sign(p.x), 0, 0);
                else { dir = -p; dir.y = 0; if (dir.sqrMagnitude < 0.01f) dir = Vector3.back; dir.Normalize(); }
                return p + dir * 1.0f;
            }
        }
    }
}
