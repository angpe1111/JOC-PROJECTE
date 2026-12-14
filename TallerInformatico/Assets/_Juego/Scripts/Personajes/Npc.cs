using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Personaje que camina por una ruta de puntos (sin física: atraviesa a los demás, así no se atasca).
    /// El cuerpo se monta con formas simples; se puede cambiar por un modelo.
    /// </summary>
    public class Npc : MonoBehaviour
    {
        public List<Vector3> ruta = new List<Vector3>();
        public bool enBucle = true;
        public float velocidad = 1.6f;
        [Tooltip("Segundos parado en cada punto")]
        public float pausa = 1.5f;
        public Color colorCuerpo = new Color(0.3f, 0.3f, 0.35f);
        public string nombreVisible = "";

        protected int indice;
        protected float esperando;
        /// <summary>Segundos de más que se queda en el punto al que acaba de llegar (lo pone AlLlegar).</summary>
        protected float pausaExtra;
        public bool Llego { get; protected set; }
        Transform cuerpo;

        protected virtual void Start()
        {
            ConstruirCuerpo();
            if (ruta.Count > 0) transform.position = ruta[0];
        }

        protected virtual void ConstruirCuerpo()
        {
            cuerpo = new GameObject("Cuerpo").transform;
            cuerpo.SetParent(transform, false);
            Paleta.Forma(PrimitiveType.Capsule, cuerpo, new Vector3(0, 0.75f, 0), new Vector3(0.5f, 0.6f, 0.4f), colorCuerpo);
            Paleta.Forma(PrimitiveType.Sphere, cuerpo, new Vector3(0, 1.55f, 0), Vector3.one * 0.38f, new Color(0.9f, 0.72f, 0.6f));
            Paleta.Forma(PrimitiveType.Cube, cuerpo, new Vector3(-0.08f, 1.6f, 0.17f), new Vector3(0.05f, 0.05f, 0.02f), Color.black);
            Paleta.Forma(PrimitiveType.Cube, cuerpo, new Vector3(0.08f, 1.6f, 0.17f), new Vector3(0.05f, 0.05f, 0.02f), Color.black);
            if (!string.IsNullOrEmpty(nombreVisible)) Paleta.Etiqueta(transform, nombreVisible, new Vector3(0, 2.05f, 0), 0.045f, Color.white);
        }

        protected virtual void Update()
        {
            if (!Red.Simula)
            {
                // en los demás ordenadores lo mueve la red (SeguirRed); aquí solo el balanceo
                if (cuerpo) cuerpo.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.04f, 0);
                return;
            }
            if (GestorPartida.Instancia && !GestorPartida.Instancia.Jugando) return;
            if (ruta.Count == 0) return;
            if (esperando > 0) { esperando -= Time.deltaTime; return; }
            var objetivo = ruta[indice];
            var d = objetivo - transform.position; d.y = 0;
            if (d.magnitude < 0.05f)
            {
                AlLlegar(indice);
                esperando = pausa + pausaExtra;
                pausaExtra = 0;
                if (indice + 1 < ruta.Count) indice++;
                else if (enBucle) indice = 0;
                else { Llego = true; return; }
                return;
            }
            var paso = d.normalized * Mathf.Min(d.magnitude, velocidad * Time.deltaTime);
            transform.position += paso;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 8f);
            // balanceo al andar
            if (cuerpo) cuerpo.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.04f, 0);
        }

        protected virtual void AlLlegar(int punto) { }

        /// <summary>Distancia al jugador más cercano.</summary>
        protected float DistanciaJugador
        {
            get
            {
                float d = 999f;
                foreach (var j in Jugador.Todos) if (j) d = Mathf.Min(d, Vector3.Distance(j.transform.position, transform.position));
                return d;
            }
        }
    }
}
