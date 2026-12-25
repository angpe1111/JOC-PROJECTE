using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// El jefe final: en el último turno, cuando quedan menos de dos minutos, un virus gigante aparece flotando en la sala de servidores.
    /// Tiene tres fases; en cada una hackea varios equipos y hay que limpiarlos todos con el USB de seguridad. Al pasar de fase se
    /// defiende: en la segunda corta la luz y en la tercera prende fuego a un servidor. El virus lo dibuja cada ordenador por su cuenta.
    /// </summary>
    public partial class GestorSucesos
    {
        public const int FasesJefe = 3;
        const int PremioJefe = 250, PierdeJefe = 80;
        const float EmpiezaJefe = 115f, UptimeJefe = 15f;
        public int FaseJefe { get; private set; }
        /// <summary>Lo que le queda al virus, de 0 a 1.</summary>
        public float VidaJefe => Actual != Tipo.Jefe ? 0 : Mathf.Clamp01((FasesJefe - (FaseJefe - 1) - (Total > 0 ? (float)Hechos / Total : 0)) / FasesJefe);
        bool jefeHecho;
        float pausaFase;

        void ReiniciarJefe() { jefeHecho = false; FaseJefe = 0; pausaFase = 0; }

        /// <summary>En el último turno, deja sitio al jefe y lo saca a su hora. Devuelve true si no hay que empezar otros sucesos.</summary>
        bool TocaJefe(GestorPartida gp)
        {
            if (jefeHecho || pausado || Actual == Tipo.Jefe || !gp.NivelActual || gp.niveles.IndexOf(gp.NivelActual) != gp.niveles.Count - 1 || gp.duracion < 180f) return false;
            if (gp.Restante > EmpiezaJefe) return Actual == Tipo.Nada && gp.Restante < EmpiezaJefe + 40f;
            if (Actual != Tipo.Nada && gp.Restante > EmpiezaJefe - 25f) return false;   // que acabe lo que hay en marcha, sin esperar para siempre
            if (Actual != Tipo.Nada) Acabar();
            EmpezarJefe(gp);
            return true;
        }

        /// <summary>También lo usa la prueba.</summary>
        public void EmpezarJefe(GestorPartida gp)
        {
            jefeHecho = true; FaseJefe = 1; anterior = Tipo.Jefe; Actual = Tipo.Jefe;
            Restante = Mathf.Max(30f, Mathf.Min(gp.Restante - 4f, 105f));
            gp.Aviso("¡CIBERATAQUE TOTAL! El virus está en la sala de servidores");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Alarma);
            Hackear();
        }

        void Hackear()
        {
            var ga = GestorAverias.Instancia; var hackeo = ga.averias.Find(a => a && a.seContagia);
            int cuantos = Mathf.Clamp(1 + (Dificultad.Jugadores + 1) / 2 + (FaseJefe - 1) / 2, 2, 5);
            objetivos.Clear(); Hechos = 0; pausaFase = 0;
            for (int i = 0; hackeo && i < cuantos; i++) { var s = ga.Romper(null, hackeo, true); if (s) objetivos.Add(s); }
            if (objetivos.Count == 0) foreach (var e in ga.Equipos) if (e && e.Roto && !e.EnLlamas && e.Averia == hackeo) objetivos.Add(e);   // no quedaba ninguno sano: valen los ya hackeados
            Total = objetivos.Count;
            if (Total == 0) pausaFase = 2.2f;
        }

        void SiguienteFase(GestorPartida gp)
        {
            if (FaseJefe >= FasesJefe) { GanarJefe(gp); return; }
            FaseJefe++;
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Alarma);
            if (FaseJefe == 2)
            {
                gp.Aviso("El virus se defiende: ¡corta la luz!");
                GestorEnergia.Instancia?.EmpezarApagon();
            }
            else
            {
                gp.Aviso("¡Última fase! El virus echa fuego");
                var ga = GestorAverias.Instancia; var s = ServidorSano(ga);
                if (s) s.Incendiar(ga.averiaIncendio, ga.averiaQuemado);
            }
            Hackear();
        }

        void GanarJefe(GestorPartida gp)
        {
            int pts = gp.Sumar(PremioJefe);
            gp.Aviso($"¡Virus eliminado!  +{pts}");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Logro);
            Red.DifundirLogro(Logros.Id.JefeFinal);
            Acabar();
        }

        void PerderJefe(GestorPartida gp)
        {
            gp.Sumar(-PierdeJefe);
            gp.Aviso($"El virus se ha salido con la suya  -{PierdeJefe}");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Error);
            Acabar();
            gp.CambiarUptime(-Mathf.Min(UptimeJefe, Mathf.Max(0, gp.Uptime - 5f)));   // duele, pero no acaba la partida de golpe
        }

        // ------------------------------------------------------------------ el virus (en todos los ordenadores)
        VirusGigante virus;
        void VerJefe()
        {
            if (Actual == Tipo.Jefe) { if (!virus) virus = VirusGigante.Crear(); }
            else if (virus) { virus.Irse(); virus = null; }
        }
    }

    /// <summary>El virus: una bola con púas y cara de malo que flota, tiembla al perder vida y lanza rayos a los equipos que tiene hackeados.</summary>
    public class VirusGigante : MonoBehaviour
    {
        static readonly Vector3 Sitio = new Vector3(9.7f, 2.35f, 4.65f);
        Transform cuerpo, puas, boca; readonly Transform[] ojos = new Transform[2], cejas = new Transform[2];
        readonly List<LineRenderer> rayos = new List<LineRenderer>();
        Light luz; Material matRayo;
        float nace, golpe, vida = 1, yendose = -1;

        public static VirusGigante Crear()
        {
            var v = new GameObject("Virus gigante").AddComponent<VirusGigante>(); v.Montar(); return v;
        }

        void Montar()
        {
            nace = Time.time; transform.position = Sitio;
            cuerpo = new GameObject("Cuerpo").transform; cuerpo.SetParent(transform, false);
            Color piel = new Color(0.42f, 0.05f, 0.5f), claro = new Color(1f, 0.25f, 0.85f);
            Paleta.Forma(PrimitiveType.Sphere, cuerpo, Vector3.zero, Vector3.one * 1.25f, piel);
            puas = new GameObject("Púas").transform; puas.SetParent(cuerpo, false);
            const int n = 26;
            for (int i = 0; i < n; i++)
            {
                // repartidas por igual en la bola, menos por delante, donde va la cara
                float y = 1 - 2f * (i + 0.5f) / n, r = Mathf.Sqrt(1 - y * y), a = i * 2.399963f; var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                if (d.z < -0.62f) continue;
                var p = Paleta.Forma(PrimitiveType.Cylinder, puas, d * 0.74f, new Vector3(0.09f, 0.16f, 0.09f), piel).transform; p.localRotation = Quaternion.FromToRotation(Vector3.up, d);
                Paleta.Forma(PrimitiveType.Sphere, puas, d * 0.94f, Vector3.one * 0.19f, claro).GetComponent<Renderer>().sharedMaterial = Paleta.Luz(claro, 1.6f);
            }
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? -0.23f : 0.23f;
                ojos[s] = Paleta.Forma(PrimitiveType.Sphere, cuerpo, new Vector3(x, 0.12f, -0.53f), new Vector3(0.3f, 0.34f, 0.16f), new Color(1f, 0.95f, 0.8f)).transform;
                ojos[s].GetComponent<Renderer>().sharedMaterial = Paleta.Luz(new Color(1f, 0.9f, 0.45f), 1.1f);
                Paleta.Forma(PrimitiveType.Sphere, ojos[s], new Vector3(s == 0 ? 0.12f : -0.12f, -0.05f, -0.42f), new Vector3(0.36f, 0.36f, 0.36f), new Color(0.05f, 0, 0.06f));
                cejas[s] = Paleta.Forma(PrimitiveType.Cube, cuerpo, new Vector3(x, 0.33f, -0.58f), new Vector3(0.36f, 0.08f, 0.09f), new Color(0.12f, 0, 0.15f)).transform;
                cejas[s].localRotation = Quaternion.Euler(0, 0, s == 0 ? -24 : 24);
            }
            boca = new GameObject("Boca").transform; boca.SetParent(cuerpo, false); boca.localPosition = new Vector3(0, -0.24f, -0.56f);
            Paleta.Forma(PrimitiveType.Cube, boca, Vector3.zero, new Vector3(0.52f, 0.17f, 0.08f), new Color(0.06f, 0, 0.08f));
            for (int i = 0; i < 5; i++) Paleta.Forma(PrimitiveType.Cube, boca, new Vector3(-0.2f + i * 0.1f, i % 2 == 0 ? 0.04f : -0.04f, -0.04f), new Vector3(0.065f, 0.075f, 0.04f), new Color(0.95f, 0.95f, 0.85f)).transform.localRotation = Quaternion.Euler(0, 0, 45);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            luz = new GameObject("Luz").AddComponent<Light>(); luz.transform.SetParent(transform, false); luz.type = LightType.Point; luz.range = 8; luz.color = claro; luz.shadows = LightShadows.None;
            matRayo = Paleta.Luz(claro, 2f);
        }

        /// <summary>Se deshincha y desaparece con una explosión de chispas.</summary>
        public void Irse() { if (yendose < 0) { yendose = 0; var c = Ambiente.Chispas(transform, Vector3.zero); if (c) c.Emit(60); } }

        void Update()
        {
            var gs = GestorSucesos.Instancia; float t = Time.time - nace;
            if (yendose >= 0)
            {
                yendose += Time.deltaTime;
                float k = Mathf.Clamp01(yendose / 0.7f);
                cuerpo.localScale = Vector3.one * Mathf.Max(0.001f, (1 + 0.5f * Mathf.Sin(k * Mathf.PI)) * (1 - k * k));
                cuerpo.Rotate(0, 900 * Time.deltaTime, 0); luz.intensity = 5 * (1 - k);
                foreach (var l in rayos) l.enabled = false;
                if (yendose > 1.6f) Destroy(gameObject);
                return;
            }
            float queda = gs ? gs.VidaJefe : 0;
            if (queda < vida - 0.001f) { vida = queda; golpe = 1; }
            golpe = Mathf.MoveTowards(golpe, 0, Time.deltaTime * 1.6f);
            float sale = Mathf.SmoothStep(0, 1, t / 0.9f);
            // da vueltas despacio por la sala y mira a quien juega en este ordenador
            transform.position = Sitio + new Vector3(Mathf.Sin(t * 0.32f) * 2.4f, Mathf.Sin(t * 1.7f) * 0.14f, Mathf.Sin(t * 0.21f + 1f) * 1.2f) + (Vector3)(Random.insideUnitCircle * (0.09f * golpe));
            var j = Jugador.Local; var hacia = (j ? j.transform.position + Vector3.up * 1.3f : transform.position + Vector3.back * 3) - transform.position;
            if (hacia.sqrMagnitude > 0.1f) cuerpo.rotation = Quaternion.Slerp(cuerpo.rotation, Quaternion.LookRotation(-hacia), 1 - Mathf.Exp(-3 * Time.deltaTime));
            cuerpo.localScale = Vector3.one * (sale * Mathf.Lerp(0.72f, 1.15f, vida) * (1 + 0.05f * Mathf.Sin(t * 5) - 0.22f * golpe));
            puas.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f) * 14);
            boca.localScale = new Vector3(1, golpe > 0.05f ? 2.1f : 1 + 0.35f * Mathf.Abs(Mathf.Sin(t * 7)), 1);
            float cierra = golpe > 0.05f ? 0.35f : Mathf.Repeat(t, 3.7f) < 0.12f ? 0.15f : 1;
            foreach (var o in ojos) o.localScale = new Vector3(0.3f, 0.34f * cierra, 0.16f);
            luz.intensity = sale * (2.2f + 0.8f * Mathf.Sin(t * 6) + 3 * golpe);
            Rayos(t);
        }

        void Rayos(float t)
        {
            int n = 0; var ga = GestorAverias.Instancia;
            if (ga) for (int i = 0; i < ga.Equipos.Count; i++)
            {
                var e = ga.Equipos[i];
                if (!e || !e.Roto || e.EnLlamas || !e.Averia || !e.Averia.seContagia) continue;
                if (n == rayos.Count)
                {
                    var l = new GameObject("Rayo").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = matRayo; l.positionCount = 9; l.useWorldSpace = true;
                    l.startWidth = 0.05f; l.endWidth = 0.02f; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; rayos.Add(l);
                }
                var r = rayos[n++]; r.enabled = true;
                Vector3 a = transform.position, b = e.transform.position + Vector3.up * (e.altura * 0.75f), lado = Vector3.Cross(b - a, Vector3.up).normalized; int paso = Mathf.FloorToInt(t * 14);
                for (int k = 0; k < 9; k++)
                {
                    float q = k / 8f, abre = Mathf.Sin(q * Mathf.PI) * 0.22f;
                    r.SetPosition(k, Vector3.Lerp(a, b, q) + lado * ((Mathf.PerlinNoise(k * 3.1f + i, paso * 0.71f) - 0.5f) * 2 * abre) + Vector3.up * ((Mathf.PerlinNoise(paso * 0.53f, k * 2.7f + i) - 0.5f) * 2 * abre));
                }
            }
            for (; n < rayos.Count; n++) rayos[n].enabled = false;
        }
    }
}
