using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Pasa a las paredes recortables dónde están los jugadores de este ordenador (hasta 4).</summary>
    public class RecortePared : MonoBehaviour
    {
        public float radio = 2.2f;
        static readonly int[] ids =
        {
            Shader.PropertyToID("_Recorte0"), Shader.PropertyToID("_Recorte1"), Shader.PropertyToID("_Recorte2"), Shader.PropertyToID("_Recorte3"),
        };
        static readonly int idRadio = Shader.PropertyToID("_RadioRecorte");

        void LateUpdate()
        {
            Shader.SetGlobalFloat(idRadio, radio);
            int n = 0;
            foreach (var j in Jugador.Todos)
            {
                if (n >= ids.Length) break;
                // solo con la vista de arriba; en primera persona las paredes son paredes
                if (!j || !j.EsPropio || !j.vistaCenital) continue;
                var p = j.transform.position;
                Shader.SetGlobalVector(ids[n++], new Vector4(p.x, p.y, p.z, 1));
            }
            for (; n < ids.Length; n++) Shader.SetGlobalVector(ids[n], Vector4.zero);
        }
    }
}
