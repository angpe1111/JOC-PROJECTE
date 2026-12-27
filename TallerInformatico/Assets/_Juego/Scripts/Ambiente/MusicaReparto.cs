using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// La música del reparto (Resources/Cine/Reparto): 15 segundos de entrada, medidos con los planos de la intro y el tres, dos, uno,
    /// y luego una vuelta que se repite sin que se note la costura. Al acabar el tiempo, el remate (Resources/Cine/RepartoFin).
    /// La partitura está en Arte/Musica.
    /// </summary>
    public class MusicaReparto : MonoBehaviour
    {
        /// <summary>Lo que queda de la música de fondo del taller (1 = toda).</summary>
        public static float Fondo { get; private set; } = 1f;
        const float Entrada = 15f, Fuerza = 0.62f;
        static bool cine; static MusicaReparto yo;

        AudioSource a, b, fin; ResourceRequest pideA, pideFin; AudioClip pista; double corta; float nivel, ritmo = 1; bool suena, remate;

        /// <summary>La intro vista desde la página de cine.</summary>
        public static void Proyecta(bool si) => cine = si;

        void Awake() { yo = this; Fondo = 1f; cine = false; a = Fuente(); b = Fuente(); fin = Fuente(); }
        AudioSource Fuente() { var f = gameObject.AddComponent<AudioSource>(); f.playOnAwake = false; f.loop = false; f.spatialBlend = 0; f.priority = 12; return f; }
        void OnDestroy() { if (yo == this) { yo = null; Fondo = 1f; cine = false; } }

        /// <summary>En qué segundo de la pista se debería estar, o -1 si ya va suelta (durante la partida no se corrige).</summary>
        float Toca(GestorPartida gp) => RepartoIntro.EnMarcha ? RepartoIntro.Instancia.T : gp && gp.Fase == GestorPartida.Estado.CuentaAtras ? Mathf.Clamp(Entrada - gp.CuentaAtrasRestante, 0, Entrada) : -1;

        /// <summary>En modo loco la música sube dos semitonos y corre más; en los últimos segundos, uno.</summary>
        static float Prisa(GestorPartida gp)
        {
            if (!gp || !gp.Jugando || !Reparto.Activo) return 1; foreach (var f in Furgo.Todas) if (f && f.Mia && !f.DeCine && f.tLoco > 0) return 1.1225f; return gp.Restante < 10 ? 1.0595f : 1;
        }

        void Update()
        {
            var gp = GestorPartida.Instancia; bool quiere = cine || Reparto.Activo && gp.Fase != GestorPartida.Estado.Fin, final = Reparto.Activo && gp.Fase == GestorPartida.Estado.Fin; float dt = Time.unscaledDeltaTime;
            if (Reparto.Activo || cine) { pideA ??= Resources.LoadAsync<AudioClip>("Cine/Reparto"); pideFin ??= Resources.LoadAsync<AudioClip>("Cine/RepartoFin"); }
            Fondo = Mathf.MoveTowards(Fondo, quiere || final ? 0 : 1, dt * 3); if (AudioListener.pause) return; float vol = Opciones.VolumenMusica * Fuerza;
            if (!pista && pideA != null && pideA.isDone) { pista = pideA.asset as AudioClip; if (pista && pista.loadState == AudioDataLoadState.Unloaded) pista.LoadAudioData(); }
            if (quiere)
            {
                remate = false; if (fin.isPlaying) fin.Stop(); if (!pista || pista.loadState != AudioDataLoadState.Loaded) return; float toca = Toca(gp);
                if (!suena) { suena = true; nivel = 1; Desde(Mathf.Max(0, toca >= 0 ? toca : Entrada)); }
                else if (toca >= 0 && toca < Entrada - 0.4f && (!a.isPlaying || Mathf.Abs(a.time - toca) > 0.22f)) Desde(toca);   // se ha saltado la intro, o el anfitrión va por otro sitio
                // cuando empieza a sonar la otra, esta pasa a ser la que viene detrás
                if (AudioSettings.dspTime >= corta) { (a, b) = (b, a); Encadena(corta); }
                // al cambiar de velocidad, la que espera detrás se vuelve a citar para cuando de verdad se acabe esta
                float prisa = Prisa(gp); if (ritmo != prisa) { ritmo = Mathf.MoveTowards(ritmo, prisa, dt * 0.4f); a.pitch = b.pitch = ritmo; corta = AudioSettings.dspTime + (pista.samples - a.timeSamples) / (double)pista.frequency / ritmo; b.SetScheduledStartTime(corta); }
                float apagado = gp && gp.EnPausa ? 0.35f : CentroPatasArriba.EnEscena ? 0.55f : 1; nivel = Mathf.MoveTowards(nivel, apagado, dt * 2.5f); a.volume = b.volume = vol * nivel; return;
            }
            if (suena) { nivel -= dt * (final ? 6 : 2); a.volume = b.volume = vol * Mathf.Max(0, nivel); if (nivel <= 0) { suena = false; a.Stop(); b.Stop(); } }
            if (final && !remate && pideFin != null && pideFin.isDone) { remate = true; fin.clip = pideFin.asset as AudioClip; if (fin.clip) { fin.volume = vol; fin.Play(); } }
            if (fin.isPlaying) { if (!final) { fin.volume -= dt; if (fin.volume <= 0) fin.Stop(); } else fin.volume = vol; }
        }

        /// <summary>Empieza por ese segundo y deja preparada la vuelta: la segunda fuente arranca justo cuando se acaba la primera.</summary>
        void Desde(float s)
        {
            a.Stop(); b.Stop(); ritmo = a.pitch = b.pitch = 1; a.clip = pista; a.timeSamples = Mathf.Clamp(Mathf.RoundToInt(s * pista.frequency), 0, pista.samples - 1); double t = AudioSettings.dspTime + 0.03; a.PlayScheduled(t); corta = t + (pista.samples - a.timeSamples) / (double)pista.frequency; b.clip = pista; b.timeSamples = Mathf.RoundToInt(Entrada * pista.frequency); b.PlayScheduled(corta);
        }
        void Encadena(double empezo)
        {
            corta = empezo + (pista.samples - Entrada * pista.frequency) / pista.frequency / ritmo; b.Stop(); b.clip = pista; b.timeSamples = Mathf.RoundToInt(Entrada * pista.frequency); b.PlayScheduled(corta);
        }
    }
}
