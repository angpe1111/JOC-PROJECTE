using UnityEngine;

namespace TallerInformatico
{
    /// <summary>La cámara que persigue a la furgoneta: se abre con la velocidad, enseña el lado del derrape, no se mete en las casas y tiembla con los golpes.</summary>
    public class FurgoCamara
    {
        Vector3 donde, foco; float giro, campo, lejos, alto, lado, ladoHasta; bool lista;
        public void Cortar() => lista = false;
        /// <summary>Deja la cámara donde diga y sigue desde ahí (al acabar una escena).</summary>
        public void Desde(Transform t, float fov) { donde = t.position; campo = fov; giro = t.eulerAngles.y; lista = true; }

        public void Seguir(Camera c, Furgo f, bool cenital, float dt, float raton, float campoBase)
        {
            var p = f.transform.position; float r = f.Rapidez, k = Mathf.Clamp01(r / Furgo.Max); bool turbo = f.turbo > 0; float tiembla = Opciones.SinSacudidas ? 0 : f.Temblor * f.Temblor;
            if (cenital)
            {
                var q = Quaternion.Euler(75, 0, 0); var o = p + new Vector3(f.vel.x, 0, f.vel.y) * 0.55f; if (!lista) { foco = o; lejos = 40; campo = 46; lista = true; } foco = Vector3.Lerp(foco, o, 1 - Mathf.Exp(-4.5f * dt)); lejos = Mathf.Lerp(lejos, 38 + k * 8 + (f.escala - 1) * 10, 1 - Mathf.Exp(-1.6f * dt)); campo = Mathf.Lerp(campo, 46, 1 - Mathf.Exp(-6 * dt));
                c.transform.SetPositionAndRotation(foco - q * Vector3.forward * lejos + Ruido(tiembla * 0.8f), q); c.fieldOfView = campo; return;
            }
            // mirar a los lados con el ratón; al soltarlo vuelve detrás
            if (Mathf.Abs(raton) > 0.01f) { lado = Mathf.Clamp(lado + raton, -150, 150); ladoHasta = Time.time + (r > 3 ? 0.7f : 2.5f); } else if (Time.time > ladoHasta) lado = Mathf.Lerp(lado, 0, 1 - Mathf.Exp(-4 * dt));
            float meta = f.rumbo; if (r > 4 && f.Avance > 1) meta += Mathf.Clamp(Mathf.DeltaAngle(f.rumbo, Mathf.Atan2(f.vel.x, f.vel.y) * Mathf.Rad2Deg), -60, 60) * 0.5f;
            if (!lista) { giro = meta; lejos = 9; alto = p.y; campo = campoBase; lado = 0; }
            giro = Mathf.LerpAngle(giro, meta, 1 - Mathf.Exp(-(f.aire ? 2.5f : 5.5f) * dt)); float talla = 1 + (f.escala - 1) * 0.35f; lejos = Mathf.Lerp(lejos, (8.4f + k * 1.1f) * talla + (turbo ? 1.7f : 0), 1 - Mathf.Exp(-3.5f * dt)); alto = Mathf.Lerp(alto, p.y, 1 - Mathf.Exp(-(p.y > alto ? 5 : 9) * dt));
            campo = Mathf.Lerp(campo, campoBase + k * 9 + (turbo ? 11 : 0), 1 - Mathf.Exp(-4.5f * dt));
            var q2 = Quaternion.Euler(0, giro + lado, 0); var centro = new Vector3(p.x, alto + 2.0f * talla, p.z); var quiere = q2 * new Vector3(0, (1.95f + k * 0.15f) * talla, -lejos); float cabe = 1; var ciu = Ciudad.Instancia;
            if (ciu) for (int i = 2; i <= 12; i++) if (ciu.Tapa(Ciudad.ALocal(centro + quiere * (i / 12f)), 0.45f)) { cabe = Mathf.Max(0.22f, (i - 1.6f) / 12f); break; }
            var va = centro + quiere * cabe + Vector3.up * (1 - cabe) * 2.6f; if (!lista) donde = va; donde = Vector3.Lerp(donde, va, 1 - Mathf.Exp(-(cabe < 1 ? 11 : 24) * dt)); lista = true;
            var mira = new Vector3(p.x, alto + 1.75f * talla, p.z) + q2 * Vector3.forward * 5; var rot = Quaternion.LookRotation(mira - donde) * Quaternion.Euler(0, 0, -f.volante * k * 1.6f); c.transform.SetPositionAndRotation(donde + Ruido(tiembla * 0.5f), rot); c.fieldOfView = campo; if (ciu) ciu.Despejar(c, donde, centro);
        }
        /// <summary>Al acabar: da vueltas alrededor, con quien conduce encima del techo.</summary>
        public void Orbitar(Camera c, Furgo f, float t, float dt)
        {
            var p = f.transform.position + Vector3.up * 2.5f; var ciu = Ciudad.Instancia; if (!lista) { lejos = 7.5f; lista = true; Mejor(p, f.rumbo, ciu); } giro = medio + abre * Mathf.Sin(t * 0.32f - 0.9f); float cabe = 1; var quiere = Quaternion.Euler(0, giro, 0) * new Vector3(0, 0.9f, 7.2f); if (ciu) for (int i = 3; i <= 10; i++) if (ciu.Tapa(Ciudad.ALocal(p + quiere * (i / 10f)), 0.4f)) { cabe = Mathf.Max(0.4f, (i - 1.5f) / 10f); break; }
            lejos = Mathf.Lerp(lejos, cabe, 1 - Mathf.Exp(-(lejos > 2 ? 99 : 4) * dt)); var va = p + quiere * lejos + Vector3.up * (1 - lejos) * 1.8f; donde = t < 0.05f ? va : Vector3.Lerp(donde, va, 1 - Mathf.Exp(-4 * dt)); campo = Mathf.Lerp(campo, 46, 1 - Mathf.Exp(-3 * dt)); c.transform.SetPositionAndRotation(donde, Quaternion.LookRotation(p + Vector3.up * 0.35f - donde) * Quaternion.Euler(0, -11, 0)); c.fieldOfView = campo; if (ciu) ciu.Despejar(c, donde, p);
        }
        float medio, abre;
        /// <summary>Desde dónde mirarla al acabar: el trozo más ancho sin casas en medio, mejor si es de frente.</summary>
        void Mejor(Vector3 p, float rumbo, Ciudad ciu)
        {
            const int N = 36; var ve = new bool[N]; for (int k = 0; k < N; k++) { ve[k] = true; if (ciu) for (int i = 3; i <= 10; i++) if (ciu.Tapa(Ciudad.ALocal(p + Quaternion.Euler(0, k * 10, 0) * new Vector3(0, 0.9f, 7.2f) * (i / 10f)), 0.4f)) { ve[k] = false; break; } }
            float mejor = -1; medio = rumbo + 25; abre = 60; for (int k = 0; k < N; k++) { if (!ve[k]) continue; int a = 0; while (a < 9 && ve[(k + a + 1) % N] && ve[(k - a - 1 + N) % N]) a++; float nota = Mathf.Min(a, 6) * 10 - Mathf.Abs(Mathf.DeltaAngle(k * 10, rumbo + 25)) * 0.12f; if (nota > mejor) { mejor = nota; medio = k * 10; abre = Mathf.Clamp(a * 10 - 8, 6, 55); } }
        }
        static Vector3 Ruido(float k) { if (k < 0.001f) return Vector3.zero; float t = Time.time * 26; return new Vector3(Mathf.PerlinNoise(t, 1) - 0.5f, Mathf.PerlinNoise(t, 7) - 0.5f, Mathf.PerlinNoise(t, 13) - 0.5f) * 2 * k; }
    }
}
