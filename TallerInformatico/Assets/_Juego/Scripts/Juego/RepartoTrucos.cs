using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Los trucos de quien conduce: rozar coches, mandarlos a volar, derrapar, saltar, dar trompos y pillar monedas. Seguidos hacen cadena
    /// (cada uno vale más que el anterior), rellenan el turbo y llenan la barra del modo loco.
    /// </summary>
    public partial class Reparto
    {
        public struct Propina { public string icono, texto; public int euros, por; public float cuando; }
        /// <summary>Lo que lleva encadenado quien conduce, su barra del modo loco y la aguja con la que arregla.</summary>
        public class Racha
        {
            public Furgo f; public int combo, pendiente, mejor, rotas, ganado, rotaDe; public float hasta, tEnvio, aguja, zona = 0.5f, fallo; public int averia = -1;
            /// <summary>De 0 a 1. Llena, se dispara sola.</summary>
            public float loco; public float tTruco = 9, tHito = 9, tRota = 9, tCierra = 9; public string palabra; public int premio, veces;
            public readonly List<Propina> lista = new List<Propina>(); public readonly HashSet<Ciudad.Auto> cerca = new HashSet<Ciudad.Auto>();
            internal int hito, estado = -1, notaMoneda; internal float tMoneda = 9, tEstado, derrape, aire, tPito; internal bool eraLoco;
        }
        public const float DuraCombo = 4.5f, DuraLoco = 8;
        /// <summary>Por cuánto se multiplica cada truco según los que se llevan seguidos.</summary>
        public static int Por(int n) => n <= 5 ? Mathf.Max(1, n) : Mathf.Min(10, 5 + (n - 5) / 3);
        /// <summary>Lo que se cobra de más al acabar una cadena sin estamparse.</summary>
        public static int PremioCadena(int n) => n < 4 ? 0 : Mathf.Min(150, Mathf.RoundToInt(n * (1 + n * 0.1f)));
        static readonly (int n, string s)[] hitos = { (5, "¡Fino!"), (10, "¡Bestia!"), (15, "¡De locos!"), (20, "¡Imparable!"), (30, "¡Leyenda!"), (45, "¡Nivel dios!") };
        readonly List<Racha> propinas = new List<Racha>(); readonly HashSet<int> idas = new HashSet<int>();
        public Racha RachaDe(Furgo f) { for (int i = 0; i < propinas.Count; i++) if (propinas[i].f == f) return propinas[i]; return null; }

        void Escuchar(Furgo f)
        {
            propinas.RemoveAll(x => !x.f || x.f == f); var r = new Racha { f = f }; propinas.Add(r); void Reto(RepartoGaraje.R q, int n = 1) { if (EnMarcha) RepartoGaraje.Anotar(q, n); }
            f.AlCaer = t => { r.aire += t; if (r.aire >= 1) { int s = (int)r.aire; r.aire -= s; Reto(RepartoGaraje.R.Aire, s); } if (t >= 0.5f) Da(r, "salto", t > 1.15f ? "¡Vuelo directo!" : "¡Salto!", Mathf.RoundToInt(1 + t * 3), 0.35f, 0.07f); };
            f.AlTrompo = g => { bool dos = Mathf.Abs(g) > 640; Da(r, "repetir", dos ? "¡Doble trompo!" : "¡Trompo!", dos ? 10 : 5, 0.5f, 0.12f); Reto(RepartoGaraje.R.Trompos); };
            f.AlDerrapar = t => { r.derrape += t; if (r.derrape >= 1) { int s = (int)r.derrape; r.derrape -= s; Reto(RepartoGaraje.R.Derrape, s); } if (t >= 0.8f) Da(r, "derrape", t > 2.2f ? "¡Derrape eterno!" : "¡Derrape!", Mathf.RoundToInt(Mathf.Min(5, 0.6f + t)), Mathf.Min(0.6f, 0.14f + t * 0.15f) * f.agarraTurbo, 0.05f + Mathf.Min(0.05f, t * 0.015f)); };
            f.AlChocar = g => { r.cerca.Clear(); if (f.Fuerte) return; if (g > f.aguante && r.combo > 0) Romper(r); if (g > 5.5f && De(f.j) is Encargo e && e.tipo == Tipo.Fragil) Pide(f.j, Red.Accion.Golpazo, Mathf.RoundToInt(g)); };
            f.AlRomper = o => { r.rotas++; Reto(RepartoGaraje.R.Romper); f.Llena(0.04f); SumaLoco(r, 0.006f); if (r.combo > 0) r.hasta = Mathf.Max(r.hasta, Time.time + DuraCombo * 0.6f); };
            f.AlLanzar = quieto => { Da(r, "turbo", "¡A volar!", quieto ? 1 : 2, quieto ? 0.10f : 0.25f, quieto ? 0.035f : 0.06f); if (f.tLoco > 0) f.tLoco = Mathf.Min(DuraLoco, f.tLoco + (quieto ? 0.15f : 0.35f)); Reto(RepartoGaraje.R.Coches); };
            f.AlCarambola = () => { Da(r, "clon", "¡Carambola!", 4, 0.2f, 0.06f); Reto(RepartoGaraje.R.Coches); };
            f.AlTurbo = seguido => { if (seguido) Da(r, "turbo", "¡Turbo encadenado!", 2, 0, 0.04f); };
            f.AlEmbestir = (o, g) => Embiste(r, o);
        }
        /// <summary>Un truco: suma a la cadena, paga, y echa turbo y locura.</summary>
        void Da(Racha r, string icono, string texto, int euros, float turbo = 0.2f, float loco = 0.05f)
        {
            if (!EnMarcha) return; var f = r.f; if (r.combo == 0 || Time.time > r.hasta) { r.combo = r.ganado = r.hito = 0; } r.combo++; r.hasta = Time.time + DuraCombo; r.mejor = Mathf.Max(r.mejor, r.combo); r.tTruco = 0; r.tCierra = 9; int por = Por(r.combo); euros *= por; if (f.tLoco > 0 || f.tDoble > 0) euros *= 2;
            r.ganado += euros; r.pendiente += euros; r.lista.Add(new Propina { icono = icono, texto = texto, euros = euros, por = por, cuando = Time.time }); if (r.lista.Count > 4) r.lista.RemoveAt(0); f.Llena(turbo); SumaLoco(r, loco * (1 + 0.05f * Mathf.Min(20, r.combo)));
            GestorSonido.Instancia?.TocarNota(GestorSonido.Sonido.Coger, r.combo - 1); RepartoGaraje.Anotar(RepartoGaraje.R.Cadena, r.combo); if (icono == "roce") RepartoGaraje.Anotar(RepartoGaraje.R.Roces);
            for (int i = r.hito; i < hitos.Length; i++) if (r.combo >= hitos[i].n) { r.hito = i + 1; r.palabra = hitos[i].s; r.tHito = 0; Suena(GestorSonido.Sonido.PowerUp); SumaLoco(r, 0.1f); f.Agita(0.3f); }
        }
        void SumaLoco(Racha r, float k) { if (r.f.tLoco <= 0) r.loco = Mathf.Min(1, r.loco + k); }
        /// <summary>Se acaba la cadena sin haberse estampado: se cobra el premio.</summary>
        void Cierra(Racha r) { int n = r.combo, e = PremioCadena(n); r.combo = 0; if (e == 0) return; r.premio = e; r.pendiente += e; r.tCierra = 0; r.rotaDe = n; Suena(GestorSonido.Sonido.Mision); }
        void Romper(Racha r) { if (r.combo >= 4) { r.rotaDe = r.combo; r.tRota = 0; Suena(GestorSonido.Sonido.PowerFin); } r.combo = 0; r.hasta = 0; r.tCierra = 9; }
        /// <summary>Dio gas justo cuando tocaba: sale disparado.</summary>
        public void SalidaPerfecta(Furgo f) { f.turbo = 0.9f; f.vel += f.Frente * 5; var r = RachaDe(f); if (r != null) Da(r, "turbo", "¡Salida perfecta!", 2); }
        static bool EnMarcha { get { var gp = GestorPartida.Instancia; return gp && gp.Jugando; } }
        static void Suena(GestorSonido.Sonido s, Vector3? donde = null) => GestorSonido.Instancia?.TocarLocal(s, donde);

        void EntraLoco(Racha r)
        {
            var f = r.f; f.tLoco = DuraLoco; r.loco = 1; r.veces++; f.Agita(0.8f); f.vel += f.Frente * 4; Suena(GestorSonido.Sonido.PowerUp); Suena(GestorSonido.Sonido.Zas); Suena(GestorSonido.Sonido.Bum); Avisos.RemoveAll(a => a.f == f); Avisos.Insert(0, new Aviso { titulo = "¡MODO LOCO!", icono = "llama", color = Tema.Hex(0xFF6A2B), dura = 1.5f, f = f });
            Efectos.Destello(f.transform.position + Vector3.up, 5, new Color(1f, 0.55f, 0.2f)); RepartoGaraje.Anotar(RepartoGaraje.R.Loco); Pide(f.j, Red.Accion.Loco, 0);
        }

        void MisPropinas(GestorPartida gp, float dt)
        {
            var c = Ciudad.Instancia; if (!gp.Jugando) return;
            foreach (var f in Furgo.Todas)
            {
                if (!f || f.DeCine) continue; var r = f.Mia ? RachaDe(f) : null; bool atrae = r != null && (f.tIman > 0 || f.tLoco > 0); float radio = 2.35f * f.escala; var yo = f.pos + Vector3.up;
                for (int i = 0; i < c.monedas.Count; i++)
                {
                    var m = c.monedas[i]; if (m.hasta > 0 || m.miga && m.miga != f) continue; float dx = m.pos.x - yo.x, dz = m.pos.z - yo.z, d = dx * dx + dz * dz; if (d > 100) continue; float dy = Mathf.Abs(m.pos.y - yo.y);
                    if (atrae && dy < 5) { m.pos = Vector3.MoveTowards(m.pos, yo, (30 + f.Rapidez) * dt); m.t.localPosition = m.pos; dx = m.pos.x - yo.x; dz = m.pos.z - yo.z; d = dx * dx + dz * dz; dy = Mathf.Abs(m.pos.y - yo.y); }
                    if (d > radio * radio || dy > 2.6f) continue; if (m.miga) { m.miga = null; m.hasta = 1e9f; } else m.hasta = Time.time + 32; m.t.gameObject.SetActive(false); Efectos.Destello(Ciudad.AlMundo(m.pos), m.gorda ? 2.4f : 1.3f, new Color(1f, 0.8f, 0.3f)); if (r == null) continue;
                    // cada moneda seguida suena un poco más aguda
                    r.notaMoneda = r.tMoneda < 1.1f ? r.notaMoneda + 1 : 0; r.tMoneda = 0; int e = (m.gorda ? 5 : 1) * (f.tLoco > 0 || f.tDoble > 0 ? 2 : 1); r.pendiente += e; if (r.combo > 0) r.hasta = Mathf.Max(r.hasta, Time.time + DuraCombo * 0.6f); f.Llena(0.03f); SumaLoco(r, 0.008f); GestorSonido.Instancia?.TocarNota(GestorSonido.Sonido.Coger, r.notaMoneda); RepartoGaraje.Anotar(RepartoGaraje.R.Monedas);
                }
                if (r == null) continue; r.tMoneda += dt; r.tTruco += dt; r.tHito += dt; r.tRota += dt; r.tCierra += dt;
                // arreglando o en el centro de datos, la cadena espera
                bool ocupado = AveriaDe(f) != null || CentroPatasArriba.EscenaDe(f); if (ocupado) r.hasta += dt; if (r.combo > 0 && Time.time > r.hasta) Cierra(r);
                if (r.loco >= 1 && f.tLoco <= 0 && !ocupado && f.Rapidez > 6) EntraLoco(r); if (f.tLoco > 0) { r.eraLoco = true; r.loco = f.tLoco / DuraLoco; } else if (r.eraLoco) { r.eraLoco = false; r.loco = 0; Suena(GestorSonido.Sonido.PowerFin); }
                // pasar pegado a un coche sin tocarlo
                foreach (var o in c.trafico)
                {
                    float dx = o.pos.x - f.pos.x, dz = o.pos.z - f.pos.z; bool roza = !o.vuela && dx * dx + dz * dz < 64 && !f.aire && f.pos.y < 1.2f && o.golpe > 1.4f && (f.vel - o.dir * o.v).sqrMagnitude > 70 && f.Rapidez > 7.5f && Ciudad.Chocan(f.Plano, f.Frente, f.TallaYa + new Vector2(0.1f, 0.85f), new Vector2(o.pos.x, o.pos.z), o.dir, new Vector2(o.largo, o.medio), out _);
                    if (roza) r.cerca.Add(o); else if (r.cerca.Remove(o) && !o.vuela && o.golpe > 1.4f && dx * dx + dz * dz < 160) { Da(r, "roce", "¡Por los pelos!", 2, 0.3f, 0.06f); f.AlRozar?.Invoke(); if (Random.value < 0.6f) Suena(GestorSonido.Sonido.Bocina, Ciudad.AlMundo(o.pos)); }
                }
                foreach (var k in Capsulas) if (!idas.Contains(k.id)) { var q = Punto(k.punto) - f.Plano; float a = 2.3f + f.TallaYa.y; if (q.sqrMagnitude < a * a && f.pos.y < Alto(k.punto) + 3) { Coge(r, k); break; } }
                // la batería hinchada: pita cada vez más deprisa y va echando humo
                var lleva = De(f.j); if (lleva != null && lleva.tipo == Tipo.Bomba && (r.tPito -= dt) <= 0) { r.tPito = Mathf.Lerp(0.11f, 0.9f, lleva.Paciencia); Suena(GestorSonido.Sonido.Pitido, f.transform.position); Efectos.Humo(f.transform.TransformPoint(new Vector3(0, 1.6f, -2.3f)), Vector3.up * 1.2f, 2, new Color(0.9f, 0.55f, 0.2f, 0.45f), 0.8f, 1); }
                // la aguja de arreglar
                var e2 = AveriaDe(f); if (e2 == null) r.averia = -1; else { if (r.averia != e2.id) { r.averia = e2.id; r.aguja = 0; r.zona = Random.Range(0.3f, 0.75f); r.fallo = 0; } r.fallo -= dt; if (r.fallo <= 0) r.aguja += dt * (1.05f + e2.hecho * 0.5f); }
                if (r.pendiente > 0 && (r.tEnvio -= dt) <= 0) { r.tEnvio = 0.5f; int n = Mathf.Min(TopePropina, r.pendiente); Pide(f.j, Red.Accion.Propina, n); r.pendiente -= n; }
                // lo que lleva puesto, para que lo vean los demás
                int es = (f.tLoco > 0 ? 1 : 0) | (f.tGigante > 0 ? 2 : 0) | (f.tEscudo > 0 ? 4 : 0) | (f.tIman > 0 ? 8 : 0) | (f.tDoble > 0 ? 16 : 0); if (es != r.estado || (r.tEstado -= dt) <= 0) { r.estado = es; r.tEstado = 1.5f; Pide(f.j, Red.Accion.Estado, es); RepartoGaraje.Anotar(RepartoGaraje.R.Tiempo, (int)gp.Aguantado); RepartoGaraje.Anotar(RepartoGaraje.R.Euros, CuentaDe(Id(f.j)).euros); }
            }
        }
        const int TopePropina = 250;
    }
}
