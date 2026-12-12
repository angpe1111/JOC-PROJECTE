using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Barra de progreso flotante encima de una estación. Se crea por código.</summary>
    public class BarraProgreso : MonoBehaviour
    {
        const float Ancho = 0.8f, Alto = 0.1f;
        Transform relleno;
        Renderer rellenoR;
        GameObject raiz;

        public static BarraProgreso Crear(Transform padre, Vector3 posLocal)
        {
            var go = new GameObject("BarraProgreso");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posLocal;
            go.AddComponent<MirarCamara>();
            var b = go.AddComponent<BarraProgreso>();
            b.raiz = go;
            Paleta.Forma(PrimitiveType.Quad, go.transform, Vector3.zero, new Vector3(Ancho + 0.04f, Alto + 0.04f, 1), new Color(0.08f, 0.08f, 0.1f));
            var r = Paleta.Forma(PrimitiveType.Quad, go.transform, new Vector3(0, 0, -0.005f), new Vector3(Ancho, Alto, 1), Color.green);
            b.relleno = r.transform;
            b.rellenoR = r.GetComponent<Renderer>();
            b.Mostrar(false);
            return b;
        }

        public void Mostrar(bool si) { if (raiz.activeSelf != si) raiz.SetActive(si); }

        /// <summary>v de 0 a 1.</summary>
        public void Valor(float v, Color color)
        {
            v = Mathf.Clamp01(v);
            relleno.localScale = new Vector3(Ancho * v, Alto, 1);
            relleno.localPosition = new Vector3(-Ancho * (1 - v) / 2, 0, -0.005f);
            var m = Paleta.De(color);
            if (rellenoR.sharedMaterial != m) rellenoR.sharedMaterial = m;
        }
    }
}
