using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>El navegador: el camino más corto por las calles entre dos puntos. Lo dibuja el minimapa y lo sigue el robot de las pruebas.</summary>
    public partial class Ciudad
    {
        static Vector2 Cruce(int i) => new Vector2(CallesX[i / 4], CallesZ[i % 4]);
        /// <summary>El punto de calle más cercano y los dos cruces entre los que está.</summary>
        static Vector2 ACalle(Vector2 p, out int a, out int b)
        {
            float mejor = 1e9f; var r = p; a = b = 0;
            for (int i = 0; i < 5; i++) { float z = Mathf.Clamp(p.y, -63, 63), d = Mathf.Abs(p.x - CallesX[i]) + Mathf.Abs(p.y - z); if (d < mejor) { mejor = d; r = new Vector2(CallesX[i], z); int k = Mathf.Clamp((int)((z + 63) / Paso), 0, 2); a = i * 4 + k; b = a + 1; } }
            for (int i = 0; i < 4; i++) { float x = Mathf.Clamp(p.x, -84, 84), d = Mathf.Abs(p.y - CallesZ[i]) + Mathf.Abs(p.x - x); if (d < mejor) { mejor = d; r = new Vector2(x, CallesZ[i]); int k = Mathf.Clamp((int)((x + 84) / Paso), 0, 3); a = k * 4 + i; b = a + 4; } }
            return r;
        }
        static readonly float[] costes = new float[20]; static readonly int[] viene = new int[20]; static readonly bool[] visto = new bool[20];
        /// <summary>Puntos por los que hay que pasar, del primero al último. 'entra' es por dónde se llega al destino desde la calle, si no es por el sitio más cercano.</summary>
        public static List<Vector2> Ruta(Vector2 desde, Vector2 hasta, Vector2? entra = null, List<Vector2> l = null)
        {
            l ??= new List<Vector2>(); l.Clear(); l.Add(desde); var p = ACalle(desde, out int a, out int b); var q = ACalle(entra ?? hasta, out int c, out int d); if ((p - q).sqrMagnitude < 81 && (hasta - desde).sqrMagnitude < 26 * 26) { l.Add(hasta); return l; }   // ya está delante: derecho
            if ((p - desde).sqrMagnitude > 4) l.Add(p);
            if (!(a == c && b == d))
            {
                for (int i = 0; i < 20; i++) { costes[i] = 1e9f; viene[i] = -1; visto[i] = false; } costes[a] = (Cruce(a) - p).magnitude; costes[b] = (Cruce(b) - p).magnitude;
                for (int v = 0; v < 20; v++)
                {
                    int k = -1; for (int i = 0; i < 20; i++) if (!visto[i] && (k < 0 || costes[i] < costes[k])) k = i; visto[k] = true;
                    void Mira(int o) { float t = costes[k] + (Cruce(o) - Cruce(k)).magnitude; if (t < costes[o]) { costes[o] = t; viene[o] = k; } }
                    if (k % 4 > 0) Mira(k - 1); if (k % 4 < 3) Mira(k + 1); if (k >= 4) Mira(k - 4); if (k < 16) Mira(k + 4);
                }
                int fin = costes[c] + (Cruce(c) - q).magnitude < costes[d] + (Cruce(d) - q).magnitude ? c : d; int en = l.Count; for (int i = fin; i >= 0; i = viene[i]) l.Insert(en, Cruce(i));
            }
            l.Add(q); if ((hasta - q).sqrMagnitude > 1) l.Add(hasta);
            for (int i = l.Count - 2; i > 0; i--) if (Vector2.Dot((l[i] - l[i - 1]).normalized, (l[i + 1] - l[i]).normalized) > 0.995f || (l[i] - l[i - 1]).sqrMagnitude < 0.5f) l.RemoveAt(i);   // los del medio de una recta sobran
            return l;
        }
        public static float LargoRuta(List<Vector2> l) { float s = 0; for (int i = 1; i < l.Count; i++) s += (l[i] - l[i - 1]).magnitude; return s; }
        /// <summary>Metros por calles entre dos sitios: de aquí salen el tiempo y lo que se paga.</summary>
        public static float Distancia(Vector2 a, Vector2 b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }
}
