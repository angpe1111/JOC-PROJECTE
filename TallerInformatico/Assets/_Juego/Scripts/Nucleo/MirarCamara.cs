using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Hace que un texto o barra mire siempre a la cámara. En primera persona se encoge al acercarse
    /// (para no tapar la vista) y se oculta si está muy lejos.
    /// </summary>
    public class MirarCamara : MonoBehaviour
    {
        public float distanciaVisible = 16f;
        Vector3 escalaBase;
        Renderer[] rs;

        void Awake()
        {
            escalaBase = transform.localScale;
            rs = GetComponentsInChildren<Renderer>();
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam) return;
            transform.rotation = cam.transform.rotation;
            float d = Vector3.Distance(cam.transform.position, transform.position);
            transform.localScale = escalaBase * Mathf.Clamp(d / 6f, 0.25f, 1.1f);
            bool ver = d < distanciaVisible;
            if (rs == null || rs.Length == 0) rs = GetComponentsInChildren<Renderer>();
            foreach (var r in rs) if (r && r.enabled != ver) r.enabled = ver;
        }
    }
}
