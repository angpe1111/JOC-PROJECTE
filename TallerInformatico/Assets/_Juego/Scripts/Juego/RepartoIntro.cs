using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// La intro de «Reparto loco»: se llega volando al taller, el equipo carga la furgoneta a cajazos, portazo, la furgoneta revienta la
    /// persiana, derrapa en la esquina, salta desde el aparcamiento y aparece en la salida, lista para el tres, dos, uno.
    /// Todo sale del segundo por el que va (la cuenta atrás de la partida), así que en red se ve a la vez en todos los ordenadores.
    /// También se puede ver desde la página de cine de la portada.
    /// </summary>
    [DefaultExecutionOrder(900)]
    public class RepartoIntro : MonoBehaviour
    {
        public static RepartoIntro Instancia { get; private set; }
        /// <summary>Lo que dura. Con los 3,2 segundos de la cuenta atrás suman 15: diez compases justos de su música.</summary>
        public const float Dura = 11.8f;
        const float Carga = 1.875f, Portazo = 3.75f, Volante = 4.5f, Persiana = 5.6f, Derrape = 7.5f, Salto = 9f, Llega = 11.25f;

        static bool cine; public static bool EnCine => cine;
        static bool EnPartida { get { var gp = GestorPartida.Instancia; return Reparto.Activo && gp.CuentaAtrasRestante > 3.2f && (gp.Fase == GestorPartida.Estado.CuentaAtras || gp.Fase == GestorPartida.Estado.Pausa); } }
        public static bool EnMarcha => Instancia && (cine || EnPartida);
        /// <summary>Mientras dura (menos el último plano) las furgonetas de verdad no se ven.</summary>
        public static bool Esconde => EnMarcha && Instancia.t < Llega;
        public float T => t;

        float t, antes; bool montada; Transform raiz; Furgo furgo; readonly List<Actor> equipo = new List<Actor>(); readonly List<Transform> cajas = new List<Transform>(), lamas = new List<Transform>(), pila = new List<Transform>(); static Mesh mLama; int planoAntes = -1; float tiembla, fin;

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) { Instancia = null; cine = false; } }

        // ================================================================ en la página de cine
        public static void Proyectar()
        {
            if (!Instancia || cine || Reparto.Activo) return; var c = Ciudad.Levantar(); c.gameObject.SetActive(true); c.Entrar((Ciudad.Hora)Random.Range(0, 4)); Ciudad.Reloj = 0; cine = true; Instancia.t = 0; Instancia.fin = 0; MusicaReparto.Proyecta(true);
        }
        void AcabarCine()
        {
            cine = false; Desmontar(); MusicaReparto.Proyecta(false); Ciudad.Salir(); if (Ciudad.Instancia) Ciudad.Instancia.gameObject.SetActive(false); Efectos.Limpiar(); foreach (var j in Jugador.Todos) if (j && j.EsPropio) j.RefrescarVista();
        }

        // ================================================================ montar
        void Montar()
        {
            montada = true; planoAntes = -1; antes = -1; tiembla = 0; raiz = new GameObject("Intro del reparto").transform; raiz.position = Ciudad.Centro; var c = Ciudad.Instancia; c.Recomponer(); c.Persiana(0);
            // el equipo: primero quien juega y luego el resto de la plantilla, sin repetir
            var quien = new List<int>(); foreach (var j in Jugador.Todos.Where(x => x).OrderBy(x => x.IdPartida)) { var m = j.GetComponent<ModelosJugador>(); int p = m ? Mathf.Max(0, m.Actual) : 0; if (!quien.Contains(p)) quien.Add(p); } for (int i = 0; i < Personajes.Cantidad; i++) if (!quien.Contains(i)) quien.Add(i);
            var color = Jugador.Local ? ColorJugador.De(Jugador.Local) : ColorJugador.Colores[0]; for (int i = 0; i < 5; i++) equipo.Add(new Actor(quien[i], raiz, i == 0 ? color : ColorJugador.Colores[(i * 2 + 1) % ColorJugador.Colores.Length], true));
            furgo = Furgo.Crear(null, color); Furgo.Todas.Remove(furgo); furgo.DeCine = true; furgo.transform.SetParent(raiz, true);
            for (int i = 0; i < 9; i++) cajas.Add(Malla.Copia(Reparto.Caja(false), raiz, Vector3.zero, Quaternion.identity).transform); for (int i = 0; i < 12; i++) pila.Add(Malla.Copia(Reparto.Caja(false), raiz, Vector3.zero, Quaternion.identity).transform);
            if (!mLama) { var m = new Malla(); m.P(0).E(Malla.Lamas).Caja(Vector3.zero, new Vector3(1.6f, 0.62f, 0.05f), new Color(0.93f, 0.46f, 0.15f), null, true); mLama = m.Hacer("Trozo de persiana"); } for (int i = 0; i < 20; i++) lamas.Add(Malla.Copia(mLama, raiz, Vector3.zero, Quaternion.identity).transform);
        }
        void Desmontar()
        {
            if (!montada) return; montada = false; foreach (var a in equipo) a.Quitar(); equipo.Clear(); cajas.Clear(); lamas.Clear(); pila.Clear(); if (furgo) Destroy(furgo.gameObject); furgo = null; if (raiz) Destroy(raiz.gameObject); raiz = null;
            if (Ciudad.Instancia) { Ciudad.Instancia.Persiana(1); Ciudad.Instancia.Recomponer(); Trafico(true); }
        }
        static void Trafico(bool ver) { foreach (var a in Ciudad.Instancia.trafico) if (a.t && a.t.gameObject.activeSelf != ver) a.t.gameObject.SetActive(ver); }

        void Update()
        {
            if (!EnMarcha) { if (montada) Desmontar(); return; }
            float dt = Time.deltaTime; if (dt <= 0) return; var gp = GestorPartida.Instancia;
            if (cine) { t += dt; Ciudad.Reloj += dt; if (t > 0.5f && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0)) && fin <= 0) fin = 0.001f; if (t > Dura - 0.5f && fin <= 0) fin = 0.001f; if (fin > 0 && (fin += dt) > 0.55f) { AcabarCine(); return; } }
            else
            {
                // la cuenta atrás de los demás ordenadores llega a saltos: se sigue la propia y se corrige si se va
                float meta = Dura + 3.2f - gp.CuentaAtrasRestante; if (!montada || Mathf.Abs(meta - t) > 0.35f) t = meta; else t += dt + (meta - t) * Mathf.Min(1, dt * 2);
                if (t > 0.4f && Red.Simula && !gp.EnPausa && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0))) gp.SaltarIntro();
            }
            t = Mathf.Clamp(t, 0, Dura); if (!montada) Montar();
        }

        // ================================================================ cada fotograma
        static Vector4 W(float x, float y, float z, float w = 1) => new Vector4(x, y, z, w);
        static Vector3 P(float x, float y, float z) => Ciudad.Centro + new Vector3(x, y, z);
        static float Suave(float a, float b, float s) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, s));
        static float Ruido(float s, float f = 0) => Mathf.PerlinNoise(s, f * 7.31f + 0.5f) * 2 - 1;
        bool En(float s) => antes < s && t >= s;
        static void Suena(GestorSonido.Sonido s, Vector3? p = null) => GestorSonido.Instancia?.TocarLocal(s, p);
        const float Y = Ciudad.Bordillo, X0 = -21, Z0 = 6.2f;

        void LateUpdate()
        {
            if (!montada || !furgo) return; float dt = Time.deltaTime; if (dt <= 0) return; int plano = t < Carga ? 0 : t < Portazo ? 1 : t < Volante ? 2 : t < Persiana ? 3 : t < Derrape ? 4 : t < Salto ? 5 : t < Llega ? 6 : 7; bool corte = plano != planoAntes; planoAntes = plano; tiembla = Mathf.MoveTowards(tiembla, 0, dt * 2.2f);
            for (int i = 0; i < equipo.Count; i++) equipo[i].Visible = plano == 1 || plano == 2 || i == 0 && plano < 7; foreach (var x in lamas) x.gameObject.SetActive(plano == 4 && t > Persiana + 0.4f); if (corte) { Trafico(plano < 5 || plano == 7); foreach (var x in cajas) x.gameObject.SetActive(plano == 1 || plano == 2 || plano == 6); foreach (var x in pila) x.gameObject.SetActive(plano == 5); if (plano >= 4) Ciudad.Instancia.Persiana(1); furgo.gameObject.SetActive(plano < 7); if (plano == 7) { tiembla = 1; Suena(GestorSonido.Sonido.Golpe); foreach (var f in Furgo.Todas) if (f) { f.Agita(1); for (int i = 0; i < 10; i++) Efectos.Polvo(f.transform.position + new Vector3(Random.Range(-1.4f, 1.4f), 0.2f, Random.Range(-2.2f, 2.2f)), Vector3.up, 2, new Color(0.75f, 0.75f, 0.73f, 0.5f), 1.4f, 0.9f); } } }
            if (plano < 4) { furgo.Quema = plano == 3; furgo.gas = plano == 3 ? 1 : 0; if (corte) furgo.Colocar(new Vector3(X0, Y, Z0), 180); furgo.vel = Vector2.zero; furgo.pos = new Vector3(X0 + (plano == 3 ? 0.012f * Ruido(t * 40) : 0), Y, Z0 - 0.10f * Suave(5.2f, 5.6f, t)); }
            if (plano == 1 || plano == 2) Cargar(); if (plano == 3) Motor(); if (plano == 4) Reventar(corte, dt); if (plano == 5) Esquina(corte); if (plano == 6) Volar(corte);
            if (plano < 7) furgo.Dibujar(dt); if (plano < 7) Conductor(plano);
            if (cine) { var j = Jugador.Local; if (j && j.camara) Camara(j.camara); if (plano == 7 && furgo) { furgo.gameObject.SetActive(true); furgo.Colocar(Ciudad.Salida(0), Ciudad.GiroSalida); furgo.Dibujar(dt); equipo[0].Visible = true; Conductor(7); } }
            antes = t;
        }
        void Conductor(int plano)
        {
            float v = plano == 5 ? furgo.volante : plano == 6 ? 0.25f * Mathf.Sin(t * 9) : 0; Jugador.PosturaAlVolante(equipo[0], furgo, v, false, plano == 3 ? 1 - Suave(Volante + 0.15f, Volante + 0.55f, t) : plano == 6 ? 0.8f : 0);
        }

        // ---------------------------------------------------------------- 1. se cargan las cajas
        static readonly (float t, int quien)[] Tiros = { (0.30f, 1), (0.60f, 2), (0.90f, 1), (1.20f, 2), (1.50f, 1), (1.74f, 2) };
        static readonly Vector3[] Sitio = { default, new Vector3(-22.55f, Y, 10.35f), new Vector3(-19.45f, Y, 10.35f), new Vector3(-21f, Y + 0.62f, 7.35f), new Vector3(-19.55f, Y, 8.7f) };
        static readonly float[] Mira = { 0, 152, 208, 0, 250 };
        void Cargar()
        {
            float s = t - Carga, vuelo = 0.36f; furgo.Puertas = t < Portazo + 0.10f ? 1 : 1 - Actor.Curva(Mathf.Clamp01((t - Portazo - 0.10f) / 0.18f), Actor.Paso.Acelera);
            // las cajas: en las manos, por el aire y dentro, una encima de otra
            for (int i = 0; i < cajas.Count; i++)
            {
                if (i >= Tiros.Length) { bool izq = i % 2 == 0; cajas[i].position = P(izq ? -23.2f : -18.8f, Y + 0.23f + (i - 6) / 2 * 0.46f, 10.95f); cajas[i].rotation = Quaternion.Euler(0, izq ? 12 : -20, 0); continue; }
                var (T, q) = Tiros[i]; float u = s - T; var a = equipo[q]; var manos = (a.ManoIzq.position + a.ManoDer.position) / 2; var dentro = P(X0 - 0.45f + i % 3 * 0.45f, Y + 0.86f + i / 3 * 0.46f, 6.75f); if (u < -0.30f) { cajas[i].position = P(0, -20, 0); continue; }
                if (u < 0) { cajas[i].position = manos + a.t.forward * 0.12f; cajas[i].rotation = a.t.rotation; } else if (u < vuelo) { float k = u / vuelo; cajas[i].position = Vector3.Lerp(manos, dentro + new Vector3(0, 0.35f, 0.5f), k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.45f; cajas[i].rotation = Quaternion.Euler(k * 300, k * 160, 0); } else { cajas[i].position = dentro; cajas[i].rotation = Quaternion.Euler(0, i * 37 % 30 - 15, 0); }
                if (En(Carga + T)) Suena(GestorSonido.Sonido.Zas); if (En(Carga + T + vuelo)) { Suena(GestorSonido.Sonido.Clonc); furgo.Agita(0.2f); tiembla = Mathf.Max(tiembla, 0.25f); }
            }
            for (int q = 1; q <= 2; q++)
            {
                // coge de la pila, coge impulso y la lanza
                float u = 9; foreach (var x in Tiros) if (x.quien == q && Mathf.Abs(s - x.t) < Mathf.Abs(u)) u = s - x.t; var pie = Postura.Planta(0.14f, 0.12f); var baja = pie; baja.y = -0.20f; baja.pecho = 30; baja.giro = q == 1 ? 34 : -34; baja.mi = W(-0.20f, 0.45f, 0.38f); baja.md = W(0.20f, 0.45f, 0.38f); var carga = pie; carga.y = -0.10f; carga.z = -0.08f; carga.pecho = 12; carga.mi = W(-0.22f, 0.86f, 0.24f); carga.md = W(0.22f, 0.86f, 0.24f); var lanza = pie; lanza.z = 0.14f; lanza.pecho = 4; lanza.mi = W(-0.20f, 1.30f, 0.52f); lanza.md = W(0.20f, 1.30f, 0.52f);
                var p = Actor.Clave(u, (-0.30f, baja, Actor.Paso.Suave), (-0.12f, carga, Actor.Paso.Suave), (0, lanza, Actor.Paso.Acelera), (0.10f, lanza, Actor.Paso.Suave), (0.28f, baja, Actor.Paso.Suave));
                if (t >= Portazo) { float k = Suave(Portazo, Portazo + 0.25f, t); var ok = pie; ok.md = W(0.34f, 1.50f, 0.10f); ok.cd = new Vector3(0.7f, -0.2f, 0); ok.mi = W(-0.24f, 0.70f, 0.10f); ok.cabX = -8; p = Postura.Entre(p, ok, k); } equipo[q].Gesto("Moverse"); equipo[q].a.SetFloat("Velocidad", 0); equipo[q].Poner(Ciudad.Centro + Sitio[q], Mira[q], p);
            }
            {
                // quien está dentro para lo que puede... con la cara, la última
                float u = s - (1.74f + vuelo - 0.03f), h = 0; foreach (var x in Tiros) { float v = s - x.t - vuelo; if (v > 0) h += Mathf.Exp(-v * 7) * 0.8f; } var p = Postura.Planta(0.16f, -0.05f); p.y = -0.06f - 0.05f * h; p.z = -0.10f * h; p.pecho = -10 * h; p.mi = W(-0.24f, 1.16f, 0.42f - 0.16f * h); p.md = W(0.24f, 1.16f, 0.42f - 0.16f * h); p.cabX = -6;
                if (u > 0) { var cae = p; cae.cuerpoX = -58; cae.y = -0.42f; cae.z = -0.42f; cae.mi = W(-0.6f, 1.0f, 0.2f); cae.md = W(0.6f, 1.0f, 0.2f); cae.pi = W(-0.2f, 0.35f, 0.45f); cae.pd = W(0.2f, 0.30f, 0.5f); cae.cabX = 20; p = Postura.Entre(p, cae, Actor.Curva(Mathf.Clamp01(u / 0.22f), Actor.Paso.Frena)); } equipo[3].Gesto("Moverse"); equipo[3].a.SetFloat("Velocidad", 0); equipo[3].Poner(Ciudad.Centro + Sitio[3], Mira[3], p);
            }
            {
                // quien cierra: portazo con las dos manos y dos palmadas para que arranque
                float q = t - Portazo; var ve = Postura.Planta(0.13f); ve.mi = W(-0.12f, 0.98f, 0.30f); ve.md = W(0.10f, 1.02f, 0.28f); ve.cabX = 14; ve.giro = 6 * Mathf.Sin(t * 3); var abre = Postura.Planta(0.16f, 0.14f); abre.mi = W(-0.74f, 1.16f, 0.30f); abre.md = W(0.74f, 1.16f, 0.30f); var da = Postura.Planta(0.16f, 0.20f); da.z = 0.20f; da.pecho = 14; da.mi = W(-0.22f, 1.20f, 0.62f); da.md = W(0.22f, 1.20f, 0.62f); var atras = Postura.Planta(0.16f, 0.1f); atras.mi = W(-0.26f, 0.85f, 0.2f); atras.md = W(0.24f, 1.42f, 0.30f); var toca = atras; toca.md = W(0.16f, 1.34f, 0.62f); toca.z = 0.08f; toca.pecho = 8;
                var p = q < 0 ? ve : Actor.Clave(q, (0, abre, Actor.Paso.Suave), (0.10f, abre, Actor.Paso.Suave), (0.28f, da, Actor.Paso.Acelera), (0.40f, atras, Actor.Paso.Suave), (0.48f, toca, Actor.Paso.Acelera), (0.56f, atras, Actor.Paso.Suave), (0.64f, toca, Actor.Paso.Acelera), (0.75f, atras, Actor.Paso.Suave)); equipo[4].Gesto("Moverse"); equipo[4].a.SetFloat("Velocidad", 0); equipo[4].Poner(q < 0 ? Ciudad.Centro + Sitio[4] : P(X0, Y, 9.20f), q < 0 ? Mira[4] : 180, p);
                if (En(Portazo + 0.28f)) { Suena(GestorSonido.Sonido.Portazo); Suena(GestorSonido.Sonido.Golpe); tiembla = 0.8f; for (int i = 0; i < 6; i++) Efectos.Polvo(P(X0 + Random.Range(-0.9f, 0.9f), Y + Random.Range(0.6f, 2.2f), 8.4f), new Vector3(0, 0.4f, 1.6f), 3, new Color(0.8f, 0.78f, 0.72f, 0.5f), 0.9f); } if (En(Portazo + 0.48f) || En(Portazo + 0.64f)) { Suena(GestorSonido.Sonido.Golpe); tiembla = 0.35f; }
            }
        }

        // ---------------------------------------------------------------- 2. arranca
        void Motor()
        {
            if (En(Volante + 0.12f)) Suena(GestorSonido.Sonido.Motor); if (En(Volante + 0.50f)) { Suena(GestorSonido.Sonido.PowerUp); tiembla = 0.4f; foreach (float x in new[] { -0.72f, 0.72f }) Efectos.Destello(furgo.Cuerpo.TransformPoint(new Vector3(x, 0.92f, 2.25f)), 1.9f, new Color(1f, 0.92f, 0.7f), 0.45f); } if (En(Volante + 0.72f)) Suena(GestorSonido.Sonido.Frenazo); if (t > Volante + 0.5f) { tiembla = Mathf.Max(tiembla, 0.22f); if (Random.value < 0.6f) Efectos.Polvo(P(X0 + Random.Range(-1.5f, 1.5f), Y + 0.3f, Z0 + 1.4f), new Vector3(Random.Range(-1f, 1f), 1.2f, 0.6f), 2, new Color(0.9f, 0.9f, 0.88f, 0.5f), 1.7f, 1.2f); }
        }

        // ---------------------------------------------------------------- 3. por la persiana
        const float Golpe = 0.40f;
        static float Lento(float u, float a, float b, float k) => u < a ? u : u < b ? a + (u - a) * k : a + (b - a) * k + u - b;
        /// <summary>El tiempo de lo que se ve en este plano: a cámara lenta justo al reventar.</summary>
        float TPersiana => Lento(t - Persiana, Golpe + 0.03f, Golpe + 0.72f, 0.24f);
        void Reventar(bool corte, float dt)
        {
            float w = TPersiana, u = t - Persiana; if (corte) { furgo.Colocar(new Vector3(X0, Y, Z0), 180); furgo.Puertas = 0; Ciudad.Instancia.Persiana(u < Golpe ? 0 : 1); } if (antes < Persiana + Golpe && u >= Golpe) { Ciudad.Instancia.Persiana(1); Suena(GestorSonido.Sonido.Bum); Suena(GestorSonido.Sonido.Persiana); tiembla = 1; Efectos.Chispas(P(X0, 1.6f, 1.4f), new Vector3(0, 2, -7), 60, 1.6f); for (int i = 0; i < 14; i++) Efectos.Polvo(P(X0 + Random.Range(-2.4f, 2.4f), Random.Range(0.4f, 3.6f), 1.6f), new Vector3(0, 0.6f, -5), 2, new Color(0.86f, 0.82f, 0.74f, 0.55f), 1.7f, 1.2f); } else if (u < Golpe && Ciudad.Instancia.persiana) { float g = u > 0.12f ? 0.05f * Ruido(t * 60) : 0; var pe = Ciudad.Instancia.persiana; pe.localPosition = new Vector3(X0 + g, Y, 1.6f + g); }
            float v = 19, z = u < 0.20f ? Z0 : u < Golpe ? Mathf.Lerp(Z0, 3.7f, (u - 0.20f) / (Golpe - 0.20f)) : 3.7f - v * (w - Golpe); furgo.pos = new Vector3(X0, Y, z); furgo.rumbo = 180 + (w > 0.9f ? -26 * Suave(0.95f, 1.35f, w) : 0); furgo.vel = new Vector2(0, u < 0.2f ? 0 : -v * (u > Golpe + 0.03f && u < Golpe + 0.72f ? 0.5f : 1)); furgo.gas = 1; furgo.turbo = 0.1f; furgo.Quema = u < 0.25f; furgo.volante = -Suave(0.95f, 1.3f, w); if (w > 0.95f) furgo.pos.x += 3.2f * Mathf.Pow(Mathf.InverseLerp(0.95f, 1.6f, w), 2);
            // los trozos vuelan hacia la cámara
            float d = Mathf.Max(0, w - Golpe); for (int i = 0; i < lamas.Count; i++) { int f = i % 7, c = i / 7; float x = (c - 1) * 1.7f, y = 0.35f + f * 0.56f; var ve = new Vector3(x * 2.4f + Ruido(i * 3.7f) * 3, 2.4f + (y - 1) * 2.2f + Ruido(i * 1.9f, 2) * 2, -14 - 6 * Mathf.Abs(Ruido(i * 2.3f, 4)) + Mathf.Abs(x) * 2); var p = new Vector3(X0 + x, Y + y, 1.55f) + ve * d + Vector3.down * 8.5f * d * d; float quieto = 0; if (p.y < Y + 0.06f) { quieto = 1; p.y = Y + 0.06f; } lamas[i].localPosition = p; lamas[i].localRotation = quieto > 0 ? Quaternion.Euler(88, i * 47, 0) : Quaternion.Euler(d * (300 + i * 40), d * (i % 2 == 0 ? 260 : -340), d * i * 50); }
            if (u > Golpe && u < Golpe + 0.7f && Random.value < 0.5f) Efectos.Polvo(P(X0 + Random.Range(-1.6f, 1.6f), 0.5f, z + 1), new Vector3(0, 1, -2), 1, new Color(0.86f, 0.82f, 0.74f, 0.4f), 1.6f, 1.1f);
            if (corte) for (int i = 0; i < lamas.Count; i++) lamas[i].gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- 4. la esquina, de lado
        static readonly Vector2 Curva0 = new Vector2(-6, -24), CurvaC = new Vector2(-6, -15); const float Radio = 9;
        static void Camino(float m, out Vector2 p, out float rumbo, out float gira)
        {
            const float recta = 8; float arco = Radio * Mathf.PI / 2; if (m < recta) { p = Curva0 + Vector2.left * (recta - m); rumbo = 90; gira = 0; } else if (m < recta + arco) { float a = (m - recta) / Radio; p = CurvaC + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * Radio; rumbo = 90 - a * Mathf.Rad2Deg; gira = 1; } else { p = new Vector2(3, -15 + m - recta - arco); rumbo = 0; gira = 0; }
        }
        void Esquina(bool corte)
        {
            float u = t - Derrape, m = 19.5f * u + 0.5f; Camino(m, out var p, out float rumbo, out _); float k = Suave(0.12f, 0.45f, u) * (1 - Suave(1.02f, 1.36f, u)), tuerce = -40 * k; if (corte) { furgo.Colocar(new Vector3(p.x, 0, p.y), rumbo); Suena(GestorSonido.Sonido.Frenazo); }
            furgo.pos = new Vector3(p.x, 0, p.y); furgo.rumbo = rumbo + tuerce; float r = rumbo * Mathf.Deg2Rad; furgo.vel = new Vector2(Mathf.Sin(r), Mathf.Cos(r)) * 19.5f; furgo.derrapa = k > 0.25f; furgo.volante = k > 0.3f ? 0.9f : -0.4f * k; furgo.gas = 1; furgo.Quema = false; furgo.turbo = u > 1.2f ? 0.3f : 0;
            // un montón de cajas en medio de la curva
            const float pega = 0.60f; if (antes < Derrape + pega && u >= pega) { Suena(GestorSonido.Sonido.Madera); Suena(GestorSonido.Sonido.Golpe); tiembla = 0.7f; Efectos.Trozos(P(0.2f, 0.8f, -21.6f), new Vector3(6, 3, 3), 26, new Color(0.74f, 0.55f, 0.34f)); Efectos.Papeles(P(0.2f, 1, -21.6f), new Vector3(4, 4, 2), 26); }
            float d = Mathf.Max(0, u - pega); for (int i = 0; i < pila.Count; i++) { int f = i < 5 ? 0 : i < 9 ? 1 : 2, c = i < 5 ? i : i < 9 ? i - 5 : i - 9; var p0 = new Vector3(0.6f + (c - (f == 0 ? 2 : f == 1 ? 1.5f : 1)) * 0.50f, 0.29f + f * 0.575f, -21.2f - (c - 2) * 0.42f); var ve = new Vector3(5 + Ruido(i * 3.1f) * 6, 5 + f * 2 + Ruido(i * 1.7f, 3) * 3, 3 + Ruido(i * 2.9f, 5) * 7); var q = p0 + ve * d + Vector3.down * 9 * d * d; bool suelo = q.y < 0.26f; if (suelo) q.y = 0.26f; pila[i].localPosition = q; pila[i].localRotation = d <= 0 ? Quaternion.Euler(0, 40 + i * 31 % 40, 0) : suelo ? Quaternion.Euler(0, i * 57, 90) : Quaternion.Euler(d * (420 + i * 60), d * 300, d * (i % 2 == 0 ? 500 : -380)); pila[i].localScale = Vector3.one * 1.25f; }
            foreach (var o in Ciudad.Instancia.Embestir(p, furgo.Frente, Furgo.Talla, 0, new Vector3(furgo.vel.x, 0, furgo.vel.y))) Suena(o.tipo.suena);
        }

        // ---------------------------------------------------------------- 5. el salto del aparcamiento
        const float Borde = -54.8f, Alto = 3.85f, Vz = 17.5f, Vy = 7.4f;
        float TSalto => Lento(t - Salto, 0.44f, 2.02f, 0.34f);
        void Volar(bool corte)
        {
            float w = TSalto, z = Borde + 6.6f - Vz * w, y, s = 0; bool aire = z < Borde; if (corte) furgo.Colocar(new Vector3(-64, 3.1f, z), 180); if (!aire) { y = Ciudad.Instancia.Suelo(-64, z, 4.6f); } else { float a = (Borde - z) / Vz; y = Mathf.Max(Y, Alto + Vy * a - 8.5f * a * a); s = Vy - 17 * a; if (antes < Salto + 0.44f && t >= Salto + 0.30f && antes >= 0 && !salio) { salio = true; Suena(GestorSonido.Sonido.Zas); } }
            if (corte) salio = false; furgo.pos = new Vector3(-64, y, z); furgo.rumbo = 180 + (aire ? 7 * Mathf.Sin((w - 0.37f) * 5) : 0); furgo.vel = new Vector2(0, -Vz); furgo.sube = s; furgo.aire = aire; furgo.derrapa = false; furgo.turbo = 0.2f; furgo.gas = 1; furgo.volante = 0; furgo.Puertas = aire ? Mathf.Clamp01((Borde - z) / 5) * 0.8f : 0;
            // se abren las puertas y se escapan un par de cajas
            for (int i = 0; i < cajas.Count; i++) { float d = Mathf.Max(0, w - 0.46f - i * 0.055f); if (d <= 0 || i > 6) { cajas[i].localPosition = new Vector3(0, -30, 0); continue; } float z0 = Borde + 6.6f - Vz * (w - d) + 2.4f, a0 = Mathf.Max(0, (Borde - (z0 - 2.4f)) / Vz), y0 = Alto + Vy * a0 - 8.5f * a0 * a0 + 1.0f; cajas[i].localPosition = new Vector3(-64 + Ruido(i * 2.7f) * 1.5f * d + (i % 2 - 0.5f) * 0.5f, Mathf.Max(0.4f, y0 + (3 + i % 3) * d - 8.5f * d * d), z0 - (Vz - 5 - i) * d); cajas[i].localRotation = Quaternion.Euler(d * 260 + i * 40, d * 190, d * 120); }
        }
        bool salio;

        // ================================================================ la cámara
        public void Camara(Camera c)
        {
            if (!furgo) return; float s; Vector3 p, m; float fov = 50, gira = 0, mueve = 0.02f; var f = furgo.transform.position;
            if (t < Carga) { s = Actor.Curva(t / Carga, Actor.Paso.Suave); p = Vector3.Lerp(P(-66, 40, -74), P(-17.2f, 6.2f, -23.5f), s) + Vector3.up * 5 * Mathf.Sin(s * Mathf.PI); m = Vector3.Lerp(P(4, 0, 2), P(-21, 5.4f, 1.5f), Suave(0, 0.8f, s)); fov = Mathf.Lerp(62, 50, s); gira = 7 * Mathf.Sin(s * Mathf.PI); }
            else if (t < Portazo) { s = (t - Carga) / (Portazo - Carga); p = Vector3.Lerp(P(-22.3f, 2.85f, 11.4f), P(-20.1f, 2.15f, 11.4f), Suave(0, 1, s)); m = P(-21f, 1.28f, 8.3f); fov = Mathf.Lerp(74, 66, s); gira = Mathf.Lerp(-5, 2, s); }
            else if (t < Volante) { s = (t - Portazo) / (Volante - Portazo); p = Vector3.Lerp(P(-21.75f, 1.10f, 11.2f), P(-21.6f, 1.22f, 10.7f), s); m = P(-20.95f, 1.40f, 8.75f); fov = Mathf.Lerp(60, 52, s); gira = 4; }
            else if (t < Persiana) { s = (t - Volante) / (Persiana - Volante); p = f + new Vector3(Mathf.Lerp(-0.55f, 0.05f, s), Mathf.Lerp(1.95f, 1.78f, s), Mathf.Lerp(-3.7f, -2.95f, s)); m = f + new Vector3(0.44f, 1.62f, -0.85f); fov = Mathf.Lerp(36, 28, Suave(0, 1, s)); gira = -3; }
            else if (t < Derrape) { float w = TPersiana; float z = furgo.pos.z; s = Suave(-4.5f, -9.5f, z); p = P(-18.35f, 0.62f, -9.6f) + new Vector3(0, 0.25f * s, 0); var antesMira = P(-20.9f, 1.75f, 1.4f); m = Vector3.Lerp(antesMira, f + new Vector3(0, 1.1f, 0), Suave(3, -5, z)); fov = Mathf.Lerp(58, 64, s); gira = Mathf.Lerp(-6, 5, s); mueve = 0.03f; _ = w; }
            else if (t < Salto) { float u = t - Derrape; p = Vector3.Lerp(P(9.4f, 0.85f, -28.2f), P(8.2f, 1.15f, -25.4f), u / 1.5f); m = f + new Vector3(0, 1.0f, 0) + new Vector3(furgo.vel.x, 0, furgo.vel.y) * 0.05f; fov = Mathf.Lerp(40, 54, Suave(0.1f, 0.8f, u)); gira = -7 + 10 * u; mueve = 0.04f; }
            else if (t < Llega) { float u = t - Salto; s = u / (Llega - Salto); p = Vector3.Lerp(P(-56.6f, 0.75f, -66.5f), P(-57.6f, 0.95f, -70.5f), s); m = f + new Vector3(0, 1.0f - 0.7f * s, -0.6f); fov = Mathf.Lerp(50, 56, s); gira = Mathf.Lerp(9, -5, s); }
            else { s = Actor.Curva((t - Llega) / (Dura - Llega), Actor.Paso.Suave); var v = Jugador.Local ? Furgo.De(Jugador.Local) : null; var b = v ? v.transform.position : Ciudad.AlMundo(Ciudad.Salida(0)); float an = Mathf.Lerp(148, 0, s) * Mathf.Deg2Rad, lejos = Mathf.Lerp(5.2f, 8.4f, s); p = b + new Vector3(Mathf.Sin(an) * lejos, Mathf.Lerp(0.7f, 3.95f, s), Mathf.Cos(an) * lejos); m = b + new Vector3(0, Mathf.Lerp(1.2f, 1.75f, s), Mathf.Lerp(0, -5, s)); fov = Mathf.Lerp(52, Opciones.CampoVision, s); }
            float tb = Opciones.SinSacudidas ? 0 : mueve + 0.22f * tiembla * tiembla; p += new Vector3(Ruido(t * 22, 1), Ruido(t * 22, 2), Ruido(t * 22, 3)) * tb * (tiembla > 0.05f ? 1 : 0) + new Vector3(Ruido(t * 1.3f, 4), Ruido(t * 1.3f, 5), 0) * mueve;
            c.transform.SetPositionAndRotation(p, Quaternion.LookRotation(m - p) * Quaternion.Euler(0, 0, gira)); c.fieldOfView = fov;
        }

        // ================================================================ rótulos (los pinta el HUD, ya escalado)
        static GUIStyle st;
        public static void Letra(Rect r, string s, int tam, Color c, float inclina = 0, TextAnchor a = TextAnchor.MiddleCenter, float filo = 0, Color? borde = null)
        {
            st ??= new GUIStyle(GUI.skin.label) { font = Tema.Fuente, wordWrap = false, clipping = TextClipping.Overflow, fontStyle = FontStyle.Bold }; st.fontSize = tam; st.alignment = a; var antes = GUI.matrix; if (inclina != 0) Tema.Girar(inclina, r.center); string x = Idioma.T(s);
            if (filo > 0) { st.normal.textColor = borde ?? new Color(0.05f, 0.08f, 0.10f, c.a); for (int i = 0; i < 8; i++) { float g = i * Mathf.PI / 4; GUI.Label(new Rect(r.x + Mathf.Cos(g) * filo, r.y + Mathf.Sin(g) * filo + filo * 0.5f, r.width, r.height), x, st); } } st.normal.textColor = c; GUI.Label(r, x, st); GUI.matrix = antes;
        }
        public void Dibujar(float An, float Al)
        {
            if (Event.current.type != EventType.Repaint) return; float franja = Al * 0.105f * (1 - Suave(Llega + 0.1f, Dura, t)); Tema.Caja(new Rect(0, 0, An, franja), Color.black, 0); Tema.Caja(new Rect(0, Al - franja, An, franja), Color.black, 0);
            float u = t - Salto - 0.52f; if (u > 0 && t < Llega)
            {
                // el título cae de golpe, cada palabra por su lado
                for (int i = 0; i < 2; i++) { float k = Mathf.Clamp01((u - i * 0.20f) / 0.16f); if (k <= 0) continue; float tam = Mathf.Lerp(2.6f, 1, k * k), g = 1 + 0.02f * Mathf.Sin(t * 5 + i); int px = Mathf.RoundToInt((i == 0 ? 150 : 210) * tam * g); var r = new Rect(An * 0.50f - 700 + (i == 0 ? -170 : 190), Al * (i == 0 ? 0.595f : 0.735f) - 60, 1400, 260); float sac = Opciones.SinSacudidas ? 0 : 10 * Mathf.Exp(-(u - i * 0.2f - 0.16f) * 9) * (k >= 1 ? 1 : 0); r.x += Ruido(t * 40, i) * sac; r.y += Ruido(t * 40, i + 3) * sac; Letra(r, i == 0 ? "REPARTO" : "LOCO", px, i == 0 ? Tema.ConAlfa(Tema.Crema, k) : Tema.ConAlfa(Tema.Acento, k), -7, TextAnchor.MiddleCenter, 7); }
                if (!cayo1 && u > 0.14f) { cayo1 = true; Suena(GestorSonido.Sonido.Golpe); } if (!cayo2 && u > 0.34f) { cayo2 = true; Suena(GestorSonido.Sonido.Bum); }
            }
            else if (t < Salto) cayo1 = cayo2 = false;
            if (t > 0.6f && t < Llega && (cine || Red.Simula)) Letra(new Rect(An - 330, 14, 300, 30), "Espacio: saltar", 18, Tema.Apagado, 0, TextAnchor.MiddleRight);
            float negro = cine ? Mathf.Max(1 - t / 0.3f, fin / 0.5f) : 1 - t / 0.3f; if (negro > 0) Tema.Caja(new Rect(0, 0, An, Al), new Color(0, 0, 0, Mathf.Clamp01(negro)), 0);
        }
        bool cayo1, cayo2;
    }
}
