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
                if (!t || t.name == "Contorno" || t.name == "Placa") continue;   // la placa de los equipos ya viene con su letra
                bool enSuelo = Vector3.Dot(t.transform.forward, Vector3.down) > 0.9f;   // rótulos pintados en el suelo
                if (enSuelo)
                {
                    var c = t.color; c.a = Mathf.Max(c.a, 0.6f); t.color = c;
                    if (Tema.Fuente) { t.font = Tema.Fuente; t.GetComponent<MeshRenderer>().sharedMaterial = Tema.Fuente.material; }
                    if (!t.GetComponent<TextoTraducido>()) t.gameObject.AddComponent<TextoTraducido>();
                    continue;
                }
                var mc = t.GetComponent<MirarCamara>();
                if (!mc) mc = t.gameObject.AddComponent<MirarCamara>();
                // los que ya traen texto al empezar son nombres fijos (mesas, racks, cajas): solo cerca del jugador.
                // Los de estado empiezan vacíos ("" en Servidor, Teléfono, Cuadro) y se ven siempre.
                if (!string.IsNullOrEmpty(t.text) && !t.GetComponentInParent<Npc>())
                {
                    mc.soloCerca = true;
                    mc.radioCerca = 3f;
                    if (t.GetComponentInParent<Dispensador>()) mc.radioCerca = 1.1f;   // mesas de piezas, pegadas: solo la de delante
                    // los racks van de 0,95 en 0,95 m: con 5 m se veían 6 nombres encima unos de otros; solo el de al lado
                    if (t.GetComponentInParent<Servidor>()) mc.radioCerca = 1.8f;
                }
                TextoLegible.Aplicar(t);
            }
        }
    }
}
