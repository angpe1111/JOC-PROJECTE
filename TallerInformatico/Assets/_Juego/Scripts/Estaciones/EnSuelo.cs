using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Un objeto tirado en el suelo (soltado con Q, o que se te ha caído al tropezar). Se recoge con E.
    /// Si el objeto es sólido (escalera), se puede subir encima.
    /// </summary>
    public class EnSuelo : Estacion
    {
        public static EnSuelo Crear(Objeto o, Vector3 pos, Quaternion? rot = null)
        {
            var e = CrearVacio(o.Def, pos, rot ?? Quaternion.identity);
            e.Poner(o);
            return e;
        }

        /// <summary>El hueco en el suelo, sin el objeto (en red, el objeto llega aparte).</summary>
        public static EnSuelo CrearVacio(ObjetoDef def, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("En el suelo: " + def.nombre);
            go.transform.SetPositionAndRotation(pos, rot);
            var col = go.AddComponent<BoxCollider>();
            if (def.solidoEnSuelo)
            {
                col.size = new Vector3(def.escala.x + 0.05f, def.escala.y, def.escala.z + 0.05f);
                col.center = new Vector3(0, def.escala.y / 2, 0);
            }
            else
            {
                // bajo y pequeño: se puede pasar por encima
                col.size = new Vector3(Mathf.Max(0.35f, def.escala.x), 0.12f, Mathf.Max(0.35f, def.escala.z));
                col.center = new Vector3(0, 0.06f, 0);
            }
            return go.AddComponent<EnSuelo>();
        }

        protected override void Awake()
        {
            altoMesa = 0.02f;
            ancla = new GameObject("Ancla").transform;
            ancla.SetParent(transform, false);
            base.Awake();
        }

        public override void Pulsar(Jugador j)
        {
            if (Contenido == null || !j.PuedeCoger) return;
            j.Coger(Quitar());
            Destroy(gameObject);
        }

        public override bool Acepta(ObjetoDef def) => false;
        public override Vector3 PuntoDeUso => transform.position - transform.forward * 1.1f;
    }
}
