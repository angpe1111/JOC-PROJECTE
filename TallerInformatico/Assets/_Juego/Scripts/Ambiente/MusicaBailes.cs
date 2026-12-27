using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// La música de los bailes: cada uno tiene la suya (Resources/Bailes, con el nombre de su animación), compuesta con el pulso de sus pasos.
    /// En cada ordenador suena una a la vez: la del baile propio o, si no, la de quien baile más cerca, más floja cuanto más lejos. También al
    /// mirar un baile en la tienda o en la taquilla. Va enganchada a la animación, así que los golpes caen con los pasos.
    /// Las partituras y el programa que las genera están en Arte/Musica.
    /// </summary>
    public class MusicaBailes : MonoBehaviour
    {
        /// <summary>Lo que queda de la música de fondo mientras se baila (1 = toda).</summary>
        public static float Fondo { get; private set; } = 1f;

        const float Cerca = 4f, Lejos = 20f, Fuerza = 0.8f, Adelanto = 0.04f, Desfase = 0.25f;

        AudioSource fuente;
        readonly Dictionary<int, ResourceRequest> pistas = new Dictionary<int, ResourceRequest>();
        Jugador quien;
        int suena, mirando;
        float entra, freno, mirandoDesde;

        void Awake()
        {
            Fondo = 1f;
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false; fuente.loop = true; fuente.spatialBlend = 0; fuente.priority = 16;
        }
        void OnDestroy() { Fondo = 1f; }

        void Update()
        {
            bool probador = EnElProbador(out int baile, out var anim);
            if (AudioListener.pause && !probador && !fuente.ignoreListenerPause) return;   // en pausa se queda donde está
            float nivel = 1, lado = 0, dt = Time.unscaledDeltaTime;
            if (!probador && RecursosRumanos.ConHimno) { quien = null; baile = 0; anim = null; }
            else if (!probador) { quien = Elegir(ref nivel, ref lado); baile = quien ? quien.Baile : 0; anim = quien ? quien.animator : null; }
            float volumen = Opciones.VolumenBailes * Fuerza;

            if (baile != suena)
            {
                // la que sonaba se frena, como un disco parado con la mano; si viene otra detrás, más deprisa
                freno += dt / (baile > 0 ? 0.12f : 0.32f);
                if (fuente.isPlaying && freno < 1) { fuente.pitch = Mathf.Lerp(1f, 0.3f, freno); fuente.volume = volumen * entra * (1 - freno); }
                else { fuente.Stop(); suena = baile; freno = entra = 0; }
            }
            else if (suena > 0)
            {
                freno = 0;
                Seguir(anim, probador);
                entra = Mathf.MoveTowards(entra, nivel, dt * 8f);
                fuente.volume = volumen * entra; fuente.panStereo = lado;
            }
            Fondo = Mathf.MoveTowards(Fondo, suena > 0 && fuente.isPlaying && volumen > 0.01f ? 1 - 0.92f * nivel : 1, dt * 2.5f);
        }

        /// <summary>El baile que se está mirando en la tienda o en la taquilla. Espera un momento, para no sonar al pasar de largo.</summary>
        bool EnElProbador(out int baile, out Animator anim)
        {
            bool hay = Probador.Bailando(out baile, out anim);
            if (baile != mirando) { mirando = baile; mirandoDesde = Time.unscaledTime; }
            if (hay && Time.unscaledTime - mirandoDesde < 0.15f) baile = 0;
            return hay;
        }

        /// <summary>Quién pone la música: uno de esta pantalla o el que baile más cerca.</summary>
        Jugador Elegir(ref float nivel, ref float lado)
        {
            var yo = Jugador.Local;
            if (!yo) return null;
            var otro = JugadoresLocales.Segundo;
            if (yo.Baile > 0 || otro && otro.Baile > 0) return quien && quien.Baile > 0 && (quien == yo || quien == otro) ? quien : yo.Baile > 0 ? yo : otro;
            Jugador mejor = null; float d = Lejos;
            foreach (var j in Jugador.Todos)
            {
                if (!j || j.Baile <= 0) continue;
                float l = Vector3.Distance(j.transform.position, yo.transform.position) - (j == quien ? 3f : 0f);   // sin ir saltando entre dos que están igual de cerca
                if (l < d) { d = l; mejor = j; }
            }
            if (!mejor) return null;
            var hacia = mejor.transform.position - yo.transform.position;
            float lejos = Mathf.InverseLerp(Cerca, Lejos, hacia.magnitude);
            nivel = (1 - lejos) * (1 - lejos);
            if (yo.camara && hacia.sqrMagnitude > 1f) lado = Vector3.Dot(hacia.normalized, yo.camara.transform.right) * 0.6f * Mathf.Clamp01(hacia.magnitude / 6f);
            return mejor;
        }

        void Seguir(Animator anim, bool probador)
        {
            var pista = Pista(suena);
            if (!pista || !Momento(anim, pista, out float t)) return;   // aún cargando, o a medio entrar en el baile
            float ritmo = probador ? 1f : Mathf.Max(0.1f, Time.timeScale);
            if (!fuente.isPlaying || fuente.clip != pista)
            {
                fuente.ignoreListenerPause = probador;
                fuente.clip = pista; fuente.pitch = ritmo; fuente.time = t; fuente.Play();
                return;
            }
            float va = Mathf.Repeat(t - fuente.time + pista.length / 2, pista.length) - pista.length / 2;   // lo que se ha adelantado la animación
            if (Mathf.Abs(va) > Desfase) { fuente.time = t; va = 0; }
            fuente.pitch = ritmo * (1 + Mathf.Clamp(va * 0.3f, -0.015f, 0.015f));
        }

        /// <summary>Por dónde va la pista según la animación: en una vuelta de la música caben varias del baile.</summary>
        bool Momento(Animator a, AudioClip pista, out float t)
        {
            t = 0;
            if (!a || !a.isActiveAndEnabled) return false;
            var s = a.IsInTransition(0) ? a.GetNextAnimatorStateInfo(0) : a.GetCurrentAnimatorStateInfo(0);
            if (!s.IsName(Bailes.Estado(suena)) || s.length < 0.1f) return false;
            float vueltas = Mathf.Max(1, Mathf.Round(pista.length / s.length));
            t = Mathf.Repeat(Mathf.Repeat(s.normalizedTime, vueltas) / vueltas * pista.length + Adelanto, pista.length - 0.01f);
            return true;
        }

        AudioClip Pista(int n)
        {
            if (!pistas.TryGetValue(n, out var p)) pistas[n] = p = Resources.LoadAsync<AudioClip>("Bailes/" + Bailes.Clips[n - 1]);
            var clip = p.isDone ? p.asset as AudioClip : null;
            return clip && clip.loadState == AudioDataLoadState.Loaded ? clip : null;
        }
    }
}
