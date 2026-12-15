using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Al empezar, hace legibles todos los textos 3D de la sala (y los que se creen después con Paleta.Etiqueta).</summary>
    public class EtiquetasLegibles : MonoBehaviour
    {
        void Start()
        {
            foreach (var t in FindObjectsByType<TextMesh>(FindObjectsInactive.Include))
            {
                if (!t || t.name == "Contorno") continue;
                bool enSuelo = Vector3.Dot(t.transform.forward, Vector3.down) > 0.9f;   // rótulos pintados en el suelo
                if (enSuelo)
                {
                    var c = t.color; c.a = Mathf.Max(c.a, 0.6f); t.color = c;
                    continue;
                }
                if (!t.GetComponent<MirarCamara>()) t.gameObject.AddComponent<MirarCamara>();
                TextoLegible.Aplicar(t);
            }
        }
    }
}
