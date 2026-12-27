using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Los coches que salen por los aires cuando los embiste una furgoneta con turbo. Vuelan, rebotan en las casas, se llevan por delante lo que
    /// pillan (y a otros coches) y al rato vuelven a su sitio. Como lo que se rompe, cada ordenador lo hace por su cuenta.
    /// También las monedas que van marcando el camino de un encargo.
    /// </summary>
    public partial class Ciudad
    {
        class Volador { public Transform t; public Renderer r, sombra; public Vector3 p, v, giro; public float hace, largo, medio; public Auto auto; public Aparcado apar; public Furgo quien; public bool quieto, sono; }
        readonly List<Volador> voladores = new List<Volador>(); const float Panza = 0.7f;

        /// <summary>Un coche en marcha se va por los aires.</summary>
        public void LanzarAuto(Auto c, Vector3 vel, Furgo quien)
        {
            if (c.vuela) return; c.vuela = true; Despega(new Volador { t = c.t, r = c.r, sombra = c.sombra, largo = c.largo, medio = c.medio, auto = c, quien = quien, v = new Vector3(c.dir.x, 0, c.dir.y) * c.v * 0.4f }, vel);
        }
        /// <summary>Los aparcados que toca la furgoneta, también. Devuelve cuántos.</summary>
        public int LanzarAparcados(Vector2 p, Vector2 d, Vector2 m, float y, Vector3 vel, Furgo quien)
        {
            int n = 0; float r = m.magnitude + 2.6f;
            for (int i = 0; i < aparcados.Count; i++)
            {
                var a = aparcados[i]; if (a.vuela) continue; float dx = a.pos.x - p.x, dz = a.pos.z - p.y; if (dx * dx + dz * dz > r * r || Mathf.Abs(a.pos.y - y) > 1.3f) continue; var s = solidos[a.solido]; if (!Chocan(p, d, m + Vector2.one * 0.12f, s.c, s.d, s.m, out _)) continue;
                a.vuela = true; a.y1 = s.y1; s.y1 = -50; solidos[a.solido] = s; Despega(new Volador { t = a.t, r = a.r, largo = 2.1f, medio = 0.87f, apar = a, quien = quien }, vel); n++;
            }
            return n;
        }
        /// <summary>Lo mismo para la furgoneta de otro jugador, que aquí solo se dibuja.</summary>
        public void Barrer(Vector2 p, Vector2 d, Vector2 m, float y, Vector3 vel, Furgo quien)
        {
            LanzarAparcados(p, d, m, y, vel, quien); if (ChocaTrafico(p, d, m + Vector2.one * 0.3f, y, out _) is Auto c && c.movil == 0) { LanzarAuto(c, vel, quien); GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Golpe, AlMundo(c.pos)); }
        }
        void Despega(Volador o, Vector3 vel)
        {
            vel.y = 0; float v = vel.magnitude, grande = o.largo > 3 ? 0.62f : 1; var lado = Vector3.Cross(Vector3.up, vel.normalized) * Random.Range(-0.42f, 0.42f) * v; o.v += vel * Random.Range(0.85f, 1.2f) + lado + Vector3.up * Random.Range(6.8f, 10.2f) * grande; o.p = o.t.localPosition + Vector3.up * Panza;
            o.giro = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.5f, 0.5f), Random.Range(-1f, 1f)).normalized * Random.Range(240, 480) * grande; if (o.sombra) o.sombra.enabled = false; voladores.Add(o); var m = AlMundo(o.p); Efectos.Trozos(m, vel * 0.7f, 9, new Color(0.78f, 0.80f, 0.82f)); Efectos.Chispas(m, vel * 0.3f + Vector3.up * 3, 16); Efectos.Destello(m, 3.2f, new Color(1f, 0.72f, 0.35f));
        }
        void MoverVoladores(float dt)
        {
            for (int i = voladores.Count - 1; i >= 0; i--)
            {
                var o = voladores[i]; if (!o.t) { voladores.RemoveAt(i); continue; } o.hace += dt; var q = o.t.localRotation;
                if (!o.quieto)
                {
                    o.v.y -= 19 * dt; var p = o.p + o.v * dt; var pl = new Vector2(p.x, p.z); var ve = new Vector2(o.v.x, o.v.z); var d = ve.sqrMagnitude > 0.1f ? ve.normalized : Vector2.up;
                    // contra las casas, rebota
                    if (Sacar(ref pl, d, new Vector2(1.0f, 1.0f), p.y - Panza, out var n, out _)) { float vn = Vector2.Dot(ve, n); if (vn < 0) { ve -= n * vn * 1.55f; o.v.x = ve.x; o.v.z = ve.y; o.giro *= -0.6f; if (vn < -5) { Efectos.Trozos(AlMundo(o.p), new Vector3(n.x, 1, n.y) * 3, 6, new Color(0.8f, 0.78f, 0.74f)); GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Golpe, AlMundo(o.p)); } } p.x = pl.x; p.z = pl.y; }
                    float s = Suelo(p.x, p.z, p.y + 0.6f) + Panza * 0.92f;
                    if (p.y < s)
                    {
                        p.y = s; if (o.v.y < -3.2f) { if (!o.sono || o.v.y < -8) { o.sono = true; GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Clonc, AlMundo(p)); } Efectos.Polvo(AlMundo(p + Vector3.down * 0.5f), o.v * 0.15f, 6, new Color(0.74f, 0.74f, 0.73f, 0.42f), 1.1f); o.v.y *= -0.38f; o.v.x *= 0.72f; o.v.z *= 0.72f; o.giro *= 0.55f; }
                        else { o.v.y = 0; o.v = Vector3.MoveTowards(o.v, Vector3.zero, 13 * dt); o.giro = Vector3.MoveTowards(o.giro, Vector3.zero, 1100 * dt); var up = q * Vector3.up; q = Quaternion.Slerp(q, Quaternion.FromToRotation(up, up.y < -0.25f ? Vector3.down : Vector3.up) * q, 1 - Mathf.Exp(-7 * dt)); if (o.v.sqrMagnitude < 0.05f && o.giro.sqrMagnitude < 1) o.quieto = true; else if (Random.value < 0.3f) Efectos.Chispas(AlMundo(p + Vector3.down * 0.5f), o.v * 0.2f + Vector3.up, 2, 0.6f); }
                    }
                    o.p = p; if (o.giro.sqrMagnitude > 1) q = Quaternion.AngleAxis(o.giro.magnitude * dt, o.giro) * q; o.t.localRotation = q; o.t.localPosition = p - q * Vector3.up * Panza;
                    // y se lleva lo que pille: farolas, puestos... y otros coches
                    if (o.hace < 2.4f && ve.sqrMagnitude > 20)
                    {
                        foreach (var x in Embestir(pl, d, new Vector2(o.medio + 0.5f, o.medio + 0.5f), Mathf.Max(0, p.y - Panza), new Vector3(ve.x, 0, ve.y))) GestorSonido.Instancia?.TocarLocal(x.tipo.suena, AlMundo(x.pos));
                        if (o.hace > 0.08f && p.y < 2.6f && ChocaTrafico(pl, d, new Vector2(o.largo * 0.8f, o.medio), 0, out _) is Auto otro && otro != o.auto && otro.movil == 0) { LanzarAuto(otro, new Vector3(ve.x, 0, ve.y) * 0.85f, o.quien); o.v *= 0.7f; GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Golpe, AlMundo(p)); if (o.quien) o.quien.AlCarambola?.Invoke(); }
                    }
                }
                if (o.hace > 3.4f && o.hace < 4) o.t.localScale = Vector3.one * Mathf.Max(0.01f, (4 - o.hace) / 0.6f); else if (o.hace >= 4 && o.r.enabled) o.r.enabled = false;
                if (o.hace > 5 && o.auto != null && o.auto.movil != 0) { trafico.Remove(o.auto); Destroy(o.t.gameObject); voladores.RemoveAt(i); }
                else if (o.hace > 7) { Vector3 vuelve = o.apar != null ? o.apar.pos : Donde(o.auto); if (!Alguien(vuelve, o.apar != null ? 16 : 30)) { Baja(o); voladores.RemoveAt(i); } }
            }
        }
        /// <summary>Por dónde iría ahora ese coche si no lo hubieran sacado de la calle.</summary>
        static Vector3 Donde(Auto c) { var b = bucles[c.bucle]; float s = c.s0 + c.v * Reloj; var p = Punto(b, b.horario ? s : -s, out _); return new Vector3(p.x, 0, p.y); }
        void Baja(Volador o)
        {
            if (o.auto != null && o.auto.movil != 0) { trafico.Remove(o.auto); Destroy(o.t.gameObject); return; }
            o.t.localScale = Vector3.one; o.r.enabled = true; if (o.sombra) o.sombra.enabled = true;
            if (o.apar != null) { var a = o.apar; a.vuela = false; a.golpe = 9; a.t.localPosition = a.pos; a.t.localRotation = a.rot; var s = solidos[a.solido]; s.y1 = a.y1; solidos[a.solido] = s; } else { o.auto.vuela = false; o.auto.golpe = 9; o.auto.pos = Donde(o.auto); }
        }
        void BajarTodos() { foreach (var o in voladores) if (o.t) Baja(o); voladores.Clear(); }

        // ================================================================ migas: monedas que marcan el camino
        const int Migajas = 16;
        /// <summary>Pone una hilera de monedas por el camino de una furgoneta. Las que tuviera de antes desaparecen.</summary>
        public void Migas(Furgo f, List<Vector2> ruta)
        {
            QuitarMigas(f); if (ruta == null || ruta.Count < 2) return; int puestas = 0; float falta = 15, paso = 6.5f, lado = 0; var a = ruta[0];
            for (int i = 1; i < ruta.Count && puestas < Migajas; i++)
            {
                var b = ruta[i]; var d = b - a; float l = d.magnitude; if (l < 0.01f) continue; d /= l; float u = falta;
                for (; u < l && puestas < Migajas; u += paso)
                {
                    var q = a + d * u + new Vector2(d.y, -d.x) * (Mathf.Sin(lado) * 1.5f); lado += 0.75f; if ((q - ruta[ruta.Count - 1]).sqrMagnitude < 90) break; var m = MigaLibre(); if (m == null) return; m.miga = f; m.hasta = 0; m.pos = m.casa = new Vector3(q.x, Suelo(q.x, q.y) + 0.95f, q.y); m.t.localPosition = m.pos; m.t.gameObject.SetActive(true); puestas++;
                }
                falta = Mathf.Max(0, u - l); a = b;
            }
        }
        public void QuitarMigas(Furgo f) { for (int i = 0; i < monedas.Count; i++) { var m = monedas[i]; if (m.miga != f || !m.miga) continue; m.miga = null; m.hasta = 1e9f; m.t.gameObject.SetActive(false); } }
        Moneda MigaLibre()
        {
            for (int i = monedas.Count - 1; i >= 0; i--) if (monedas[i].hasta > 1e8f) return monedas[i]; if (monedas.Count > 190) return null;
            var r = Malla.Copia(mallaMoneda, sueltas, Vector3.zero, Quaternion.identity, false); var n = new Moneda { t = r.transform, hasta = 1e9f }; monedas.Add(n); return n;
        }
        /// <summary>La moneda suelta, para las que saltan de un sitio a otro.</summary>
        public Mesh MallaMoneda => mallaMoneda;
    }
}
