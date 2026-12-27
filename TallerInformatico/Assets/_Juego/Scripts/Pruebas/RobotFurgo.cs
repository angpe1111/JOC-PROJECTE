using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Conduce solo, para las pruebas: sigue la ruta por su carril, frena en las curvas, da marcha atrás si se atasca y se para en el destino.</summary>
    public class RobotFurgo
    {
        readonly List<Vector2> ruta = new List<Vector2>(); float parado, atras, rehace; public float Atascos; public Vector2 Meta; Vector2? entra; float carril = 2.3f;
        public Vector2 Mando; public bool Derrape, Turbo;
        public void Ir(Vector2 meta, Vector2? por = null) { Meta = meta; entra = por; rehace = 0; }

        public void Pensar(Furgo f, float dt, float prisa = 1)
        {
            rehace -= dt; if (rehace <= 0) { rehace = 0.7f; Ciudad.Ruta(f.Plano, Meta, entra, ruta); }
            var p = f.Plano; float v = f.Avance, falta = (Meta - p).magnitude, mira = 5 + Mathf.Abs(v) * 0.42f;
            // el punto de la ruta que está 'mira' metros más adelante, corrido a la derecha para ir por su carril
            Vector2 En(float m) { var a = p; for (int i = 1; i < ruta.Count; i++) { var b = ruta[i]; float l = (b - a).magnitude; if (l >= m) { var d = (b - a) / Mathf.Max(l, 0.01f); bool ultimo = i == ruta.Count - 1; return a + d * m + new Vector2(d.y, -d.x) * (ultimo && l - m < 12 || i == 1 && ruta.Count > 2 && l < 8 ? 0 : carril); } m -= l; a = b; } return Meta; }
            // los demás coches: adelantar por la izquierda si se puede; si se van a cruzar, frenar
            float quiere = 2.3f; bool cruza = false; var fr = f.Frente; var de = new Vector2(fr.y, -fr.x); var ciu = Ciudad.Instancia; bool libre = true, tapa = false;
            foreach (var a in ciu.trafico)
            {
                var q = new Vector2(a.pos.x, a.pos.z) - p; float x = Vector2.Dot(q, de), z = Vector2.Dot(q, fr), mismo = Vector2.Dot(a.dir, fr); if (z < -3 || z > 34) continue;
                if (mismo > 0.7f && Mathf.Abs(x) < 2.2f && z < 6 + v * 0.8f) tapa = true; if (mismo < -0.7f && x < 1 && x > -7 && z < 30) libre = false;
                if (Mathf.Abs(mismo) < 0.7f) for (float s = 0.2f; s < 1.5f; s += 0.2f) if ((q + a.dir * a.v * s - fr * v * s).sqrMagnitude < 13) cruza = true;
            }
            if (tapa) { if (libre) quiere = -1.4f; else cruza = true; } carril = Mathf.MoveTowards(carril, quiere, 6 * dt);
            var o = En(mira) - p; float an = Mathf.DeltaAngle(f.rumbo, Mathf.Atan2(o.x, o.y) * Mathf.Rad2Deg); var o2 = En(mira + 11) - En(mira + 1); float curva = Mathf.Abs(Mathf.DeltaAngle(f.rumbo, Mathf.Atan2(o2.x, o2.y) * Mathf.Rad2Deg));
            float tope = Furgo.Max * prisa; if (curva > 35) tope = Mathf.Lerp(12.5f, 7.5f, (curva - 35) / 70) * Mathf.Max(0.85f, prisa); if (Mathf.Abs(an) > 45) tope = Mathf.Min(tope, 7); if (cruza) tope = Mathf.Min(tope, 4.5f); tope = Mathf.Min(tope, Mathf.Sqrt(Mathf.Max(0, falta - 1.6f) * 2 * 17));
            Turbo = curva < 12 && Mathf.Abs(an) < 8 && falta > 45 && f.carga >= 1 && !tapa && !cruza; Derrape = curva > 55 && v > 9 && Mathf.Abs(an) > 16;
            if (atras > 0) { atras -= dt; Mando = new Vector2(-Mathf.Sign(an), -1); Derrape = Turbo = false; return; }
            Mando = new Vector2(Mathf.Clamp(an / 24, -1, 1), v < tope - 0.5f ? 1 : v > tope + 1.5f ? -1 : 0.2f); if (falta < 2) Mando = new Vector2(0, v > 0.5f ? -1 : 0);
            if (falta > 3 && f.Rapidez < 0.7f && !f.aire) { parado += dt; if (parado > 1) { parado = 0; atras = 1.1f; Atascos++; } } else parado = 0;
        }
    }
}
