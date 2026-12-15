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
        Vector3 escalaBase;
        Renderer[] rs;
        int hijos = -1;

        void Awake()
        {
            escalaBase = transform.localScale;
            rs = GetComponentsInChildren<Renderer>();
        }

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
            transform.localScale = cenital ? escalaBase * Mathf.Clamp(d / 13f, 0.7f, 2.0f)
                                           : escalaBase * Mathf.Clamp(d / 6f, 0.25f, 1.1f);
            bool ver = cenital || d < distanciaVisible;
            if (rs == null || rs.Length == 0 || hijos != transform.childCount) { rs = GetComponentsInChildren<Renderer>(); hijos = transform.childCount; }   // (el contorno se añade después)
            foreach (var r in rs) if (r && r.enabled != ver) r.enabled = ver;
        }
    }
}
