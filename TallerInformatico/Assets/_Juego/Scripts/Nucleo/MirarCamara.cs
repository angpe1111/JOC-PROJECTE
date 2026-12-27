using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Hace que un texto o barra mire siempre a la cámara.
    /// Desde arriba: tamaño casi constante en pantalla (se lee igual cerca o lejos).
    /// En primera persona: se encoge al acercarse (para no tapar la vista) y se oculta si está muy lejos.
    /// </summary>
    public class MirarCamara : MonoBehaviour
    {
        public float distanciaVisible = 16f;
        [Tooltip("Desde arriba, solo se ve si hay un jugador de este ordenador cerca (nombres de mesas, racks y piezas). " +
                 "Los textos de estado (averías, avisos) lo dejan en false y se ven siempre.")]
        public bool soloCerca;
        public float radioCerca = 5f;
        Vector3 escalaBase;
        Renderer[] rs;
        int hijos = -1;

        void Awake()
        {
            escalaBase = transform.localScale;
            rs = GetComponentsInChildren<Renderer>(true);
        }

        /// <summary>Se le ha añadido algo dentro: vuelve a buscar qué tiene que enseñar u ocultar.</summary>
        public void Refrescar() { rs = null; }

        static Camera camCache;
        static int frameCache = -1;

        void LateUpdate()
        {
            if (frameCache != Time.frameCount || !camCache)
            {
                camCache = Camera.main;
                frameCache = Time.frameCount;
            }
            var cam = camCache;
            if (!cam) return;
            transform.rotation = cam.transform.rotation;
            float d = Vector3.Distance(cam.transform.position, transform.position);
            var j = Jugador.Local;
            bool cenital = j && j.vistaCenital;
            CartelIcono.Vista(cenital);
            transform.localScale = cenital ? escalaBase * Mathf.Clamp(d / 13f, 0.7f, 2.0f)
                                           : escalaBase * Mathf.Clamp(d / 6f, 0.25f, 1.1f);
            bool ver = cenital ? (!soloCerca || HayJugadorCerca()) : d < distanciaVisible;
            if (j && j.VistaDeCelebracion && soloCerca) ver = false;
            if (PropHunt.Activo && DeEstacion) ver = false;   // el cartel delataría cuál es el mueble de verdad
            if (rs == null || rs.Length == 0 || hijos != transform.childCount) { rs = GetComponentsInChildren<Renderer>(true); hijos = transform.childCount; }   // (el contorno se añade después)
            foreach (var r in rs) if (r && r.enabled != ver) r.enabled = ver;
        }

        bool? deEstacion;
        bool DeEstacion => deEstacion ??= GetComponentInParent<Estacion>(true);

        bool cerca;
        bool HayJugadorCerca()
        {
            // con un poco de margen al salir, para que no parpadee justo en el borde
            float r = cerca ? radioCerca + Mathf.Min(0.8f, radioCerca * 0.12f) : radioCerca, r2 = r * r;
            cerca = false;
            foreach (var j in Jugador.Todos)
            {
                if (!j || !j.EsPropio) continue;
                var d = j.transform.position - transform.position; d.y = 0;
                if (d.sqrMagnitude < r2) { cerca = true; break; }
            }
            return cerca;
        }
    }
}
