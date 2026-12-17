using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Carrito aparcado. E (con las manos vacías) para empujarlo: lleva varias piezas a la vez,
    /// pero vas más lento y no puedes correr ni saltar. G para aparcarlo. Tab elige la pieza a usar.
    /// </summary>
    public class Carrito : Estacion
    {
        readonly List<Objeto> dentro = new List<Objeto>();

        public static Carrito Crear(Vector3 pos, Quaternion rot, List<Objeto> contenido)
        {
            var go = new GameObject("Carrito");
            go.transform.SetPositionAndRotation(pos, rot);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.8f, 0.95f, 0.55f);
            col.center = new Vector3(0, 0.475f, 0);
            ConstruirVisual(go.transform);
            var c = go.AddComponent<Carrito>();
            if (contenido != null)
                for (int i = 0; i < contenido.Count; i++)
                {
                    c.dentro.Add(contenido[i]);
                    contenido[i].Colocar(go.transform, new Vector3(-0.25f + 0.25f * (i % 3), 0.82f + 0.25f * (i / 3), 0));
                }
            return c;
        }

        /// <summary>Dibujo del carrito (lo usan el aparcado y el que empuja el jugador).</summary>
        public static void ConstruirVisual(Transform t)
        {
            // el carrito de piezas del aula; si no está el modelo, el de piezas sueltas
            if (Paleta.Prop("Prop_Carrito", t, Vector3.zero, 270f) != null) return;   // el asa, hacia el jugador (-Z)
            var metal = new Color(0.55f, 0.58f, 0.62f);
            Paleta.Forma(PrimitiveType.Cube, t, new Vector3(0, 0.78f, 0), new Vector3(0.8f, 0.04f, 0.55f), new Color(0.2f, 0.45f, 0.8f));
            Paleta.Forma(PrimitiveType.Cube, t, new Vector3(0, 0.3f, 0), new Vector3(0.78f, 0.03f, 0.5f), new Color(0.2f, 0.45f, 0.8f));
            foreach (var x in new[] { -0.37f, 0.37f })
                foreach (var z in new[] { -0.24f, 0.24f })
                {
                    Paleta.Forma(PrimitiveType.Cube, t, new Vector3(x, 0.45f, z), new Vector3(0.03f, 0.7f, 0.03f), metal);
                    Paleta.Forma(PrimitiveType.Sphere, t, new Vector3(x, 0.05f, z), Vector3.one * 0.1f, new Color(0.1f, 0.1f, 0.1f));
                }
            Paleta.Forma(PrimitiveType.Cube, t, new Vector3(0, 1.0f, -0.3f), new Vector3(0.7f, 0.03f, 0.03f), metal);   // asa
        }

        protected override void Awake()
        {
            altoMesa = 0.82f;
            base.Awake();
        }

        public override void Pulsar(Jugador j)
        {
            if (j.CogerCarrito(dentro)) { dentro.Clear(); Destroy(gameObject); }
        }

        public override bool Acepta(ObjetoDef def) => false;
        public override Vector3 PuntoDeUso => transform.position - transform.forward * 1.0f;
    }
}
