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
        protected Transform cuerpo;
        protected readonly Transform[] brazos = new Transform[2], piernas = new Transform[2];
        Vector3 anterior;
        float fase, ritmo;

        protected virtual void LateUpdate()
        {
            if (!cuerpo || !piernas[0] || Time.deltaTime <= 0) return;
            float avance = Vector3.Distance(transform.position, anterior);
            anterior = transform.position;
            if (avance > 0.4f) avance = 0;
            fase += avance * 5.6f;
            ritmo = Mathf.MoveTowards(ritmo, Mathf.Clamp01(avance / Time.deltaTime), Time.deltaTime*6f);
            float paso = Mathf.Sin(fase)*ritmo;
            cuerpo.localPosition = Vector3.up * (0.034f*Mathf.Abs(paso));
            for (int i=0;i<2;i++)
            {
                float lado = i==0 ? -1 : 1;
                brazos[i].localRotation = Quaternion.Euler(22*paso*lado,0,6*lado);
                piernas[i].localRotation = Quaternion.Euler(-28*paso*lado,0,0);
            }
        }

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
            var oscuro = new Color(0.085f,0.10f,0.16f);
            var piel = new Color(0.9f,0.72f,0.6f);
            for (int i=0;i<2;i++)
            {
                float s = i==0 ? -1 : 1;
                Transform Pivote(string nombre, float x, float y)
                {
                    var t = new GameObject(nombre).transform;
                    t.SetParent(cuerpo,false);
                    t.localPosition = new Vector3(s*x,y,0);
                    return t;
                }
                brazos[i] = Pivote("Hombro",0.24f,1.15f);
                piernas[i] = Pivote("Cadera",0.118f,0.52f);
                Paleta.Forma(PrimitiveType.Capsule,brazos[i],Vector3.down*0.19f,new Vector3(.155f,.255f,.16f),colorCuerpo);
                Paleta.Forma(PrimitiveType.Sphere,brazos[i],Vector3.down*.47f,Vector3.one*.153f,piel);
                Paleta.Forma(PrimitiveType.Capsule,piernas[i],Vector3.down*.19f,new Vector3(.19f,.24f,.2f),oscuro);
                Paleta.Forma(PrimitiveType.Sphere,piernas[i],new Vector3(0,-.435f,.045f),new Vector3(.21f,.17f,.32f),oscuro*.65f);
                Paleta.Forma(PrimitiveType.Sphere,cuerpo,new Vector3(s*.183f,1.55f,0),new Vector3(.065f,.095f,.07f),piel);
                Paleta.Forma(PrimitiveType.Cube,cuerpo,new Vector3(s*.08f,1.647f,.153f),new Vector3(.074f,.014f,.02f),oscuro);
            }
            Paleta.Forma(PrimitiveType.Cylinder,cuerpo,Vector3.up*1.335f,new Vector3(.25f,.065f,.25f),Color.white);
            Paleta.Forma(PrimitiveType.Cube,cuerpo,new Vector3(.116f,1.06f,.162f),new Vector3(.105f,.072f,.025f),Color.white);
            Paleta.Forma(PrimitiveType.Cube,cuerpo,new Vector3(.116f,1.08f,.177f),new Vector3(.104f,.021f,.01f),Color.cyan);
            if (!string.IsNullOrEmpty(nombreVisible)) Paleta.Etiqueta(transform, nombreVisible, new Vector3(0, 2.05f, 0), 0.045f, Color.white);
        }

        protected virtual void Update()
        {
            if (!Red.Simula)
            {
                // en los demás ordenadores lo mueve la red (SeguirRed); aquí solo el balanceo
                // LateUpdate anima a partir del desplazamiento real.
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
            // LateUpdate anima a partir del desplazamiento real.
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
