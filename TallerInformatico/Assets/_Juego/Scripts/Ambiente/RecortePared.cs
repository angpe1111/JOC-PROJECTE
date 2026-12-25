using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Pasa a las paredes recortables dónde están los jugadores de este ordenador (hasta 4), y también las estaciones
    /// que una pared tapa desde la cámara de arriba (hasta 16): así la papelera, el extintor o el cuadro eléctrico
    /// que están justo detrás de una pared se ven por un hueco, igual que el jugador.
    /// </summary>
    public class RecortePared : MonoBehaviour
    {
        public float radio = 2.2f;
        [Tooltip("Radio del hueco en la pared delante de una estación tapada")]
        public float radioEstacion = 1.3f;
        [Tooltip("Inclinación de la cámara de arriba (la de Jugador.inclinacionCenital)")]
        public float inclinacion = 60f;
        static readonly int idPuntos = Shader.PropertyToID("_PuntosVer"), idNum = Shader.PropertyToID("_NumPuntosVer"), idRadioPunto = Shader.PropertyToID("_RadioPuntoVer");
        readonly Vector4[] puntos = new Vector4[16];
        int numPuntos;
        float revisar;

        /// <summary>
        /// Busca las estaciones que quedan detrás de una pared. La cámara de arriba siempre tiene la misma inclinación,
        /// así que basta con lanzar un rayo desde lo alto de cada estación hacia la cámara y ver si choca con una pared.
        /// </summary>
        public static int BuscarTapadas(float inclinacion, Vector4[] salida)
        {
            var haciaCamara = -(Quaternion.Euler(inclinacion, 0, 0) * Vector3.forward);
            int n = 0;
            foreach (var e in FindObjectsByType<Estacion>(FindObjectsInactive.Exclude))
            {
                if (n >= salida.Length) break;
                var col = e.GetComponent<Collider>();
                if (!col || e is EnSuelo) continue;
                var b = col.bounds;
                var alto = new Vector3(b.center.x, Mathf.Max(b.max.y - 0.1f, 0.3f), b.center.z);
                foreach (var h in Physics.RaycastAll(alto, haciaCamara, 7f, ~0, QueryTriggerInteraction.Ignore))
                {
                    var nom = h.collider.name;
                    if (nom.StartsWith("colision_paredes") || nom == "Pared")
                    {
                        salida[n++] = new Vector4(b.center.x, b.center.y, b.center.z, 1);
                        break;
                    }
                }
            }
            return n;
        }
        static readonly int[] ids =
        {
            Shader.PropertyToID("_Recorte0"), Shader.PropertyToID("_Recorte1"), Shader.PropertyToID("_Recorte2"), Shader.PropertyToID("_Recorte3"),
        };
        static readonly int idRadio = Shader.PropertyToID("_RadioRecorte");

        void Start() => Mapas.DelTaller(RelievePared.Poner(null));

        void LateUpdate()
        {
            Shader.SetGlobalFloat(idRadio, radio);
            int n = 0;
            foreach (var j in Jugador.Todos)
            {
                if (n >= ids.Length) break;
                // solo con la vista de arriba; en primera persona las paredes son paredes
                if (!j || !j.EsPropio || !j.vistaCenital || RecursosRumanos.LlevaCamara) continue;
                var p = j.transform.position;
                Shader.SetGlobalVector(ids[n++], new Vector4(p.x, p.y, p.z, 1));
            }
            bool alguienArriba = n > 0;
            for (; n < ids.Length; n++) Shader.SetGlobalVector(ids[n], Vector4.zero);
            // las estaciones tapadas (se recalcula de vez en cuando, por si aparecen estaciones nuevas)
            if ((revisar -= Time.deltaTime) <= 0) { revisar = 5f; numPuntos = BuscarTapadas(inclinacion, puntos); }
            Shader.SetGlobalVectorArray(idPuntos, puntos);
            Shader.SetGlobalFloat(idNum, alguienArriba ? numPuntos : 0);   // en primera persona las paredes son paredes
            Shader.SetGlobalFloat(idRadioPunto, radioEstacion);
        }
    }
}
