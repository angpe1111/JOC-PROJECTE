using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Pantalla del puesto de control: dibuja el uptime en el tiempo y las averías activas.</summary>
    [RequireComponent(typeof(Renderer))]
    public class PantallaGrafica : MonoBehaviour
    {
        public enum Dato { Uptime, Averias, Temperatura }
        public Dato dato = Dato.Uptime;

        const int An = 96, Al = 48;
        Texture2D tex;
        readonly Queue<float> historia = new Queue<float>();
        float t;

        void Start()
        {
            tex = new Texture2D(An, Al, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var r = GetComponent<Renderer>();
            var m = new Material(r.sharedMaterial) { mainTexture = tex, color = Color.white };
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", tex);
            m.SetColor("_EmissionColor", Color.white * 0.8f);
            r.sharedMaterial = m;
            Dibujar();
        }

        void Update()
        {
            t -= Time.deltaTime;
            if (t > 0) return;
            t = 0.5f;
            float v = 0;
            var gp = GestorPartida.Instancia; var ga = GestorAverias.Instancia;
            switch (dato)
            {
                case Dato.Uptime: v = gp ? gp.Uptime / 100f : 1; break;
                case Dato.Averias: v = ga ? Mathf.Clamp01(System.Linq.Enumerable.Count(ga.Rotos) / 10f) : 0; break;
                case Dato.Temperatura: v = ga ? Mathf.InverseLerp(18f, 45f, ga.Temperatura) : 0.2f; break;
            }
            historia.Enqueue(v);
            while (historia.Count > An) historia.Dequeue();
            Dibujar();
        }

        void Dibujar()
        {
            var fondo = new Color(0.02f, 0.06f, 0.1f);
            var px = new Color[An * Al];
            for (int i = 0; i < px.Length; i++) px[i] = (i / An) % 12 == 0 || (i % An) % 16 == 0 ? new Color(0.05f, 0.12f, 0.18f) : fondo;
            Color linea = dato == Dato.Uptime ? new Color(0.2f, 1f, 0.5f) : dato == Dato.Averias ? new Color(1f, 0.6f, 0.1f) : new Color(1f, 0.3f, 0.3f);
            int x = An - historia.Count;
            foreach (var v in historia)
            {
                int y = Mathf.Clamp(Mathf.RoundToInt(v * (Al - 3)) + 1, 0, Al - 1);
                for (int yy = 0; yy <= y; yy++) px[yy * An + x] = yy == y ? linea : Color.Lerp(fondo, linea, 0.18f);
                x++;
            }
            tex.SetPixels(px);
            tex.Apply();
        }
    }
}
