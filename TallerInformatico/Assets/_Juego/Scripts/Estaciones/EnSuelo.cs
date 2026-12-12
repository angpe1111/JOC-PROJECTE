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
            var go = new GameObject("En el suelo: " + o.Def.nombre);
            go.transform.position = pos;
            go.transform.rotation = rot ?? Quaternion.identity;
            var col = go.AddComponent<BoxCollider>();
            if (o.Def.solidoEnSuelo)
            {
                col.size = new Vector3(o.Def.escala.x + 0.05f, o.Def.escala.y, o.Def.escala.z + 0.05f);
                col.center = new Vector3(0, o.Def.escala.y / 2, 0);
            }
            else
            {
                // bajo y pequeño: se puede pasar por encima
                col.size = new Vector3(Mathf.Max(0.35f, o.Def.escala.x), 0.12f, Mathf.Max(0.35f, o.Def.escala.z));
                col.center = new Vector3(0, 0.06f, 0);
            }
            var e = go.AddComponent<EnSuelo>();
            e.Poner(o);
            return e;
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
