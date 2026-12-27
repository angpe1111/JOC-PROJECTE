using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Apagones: de vez en cuando se va la luz. Quedan las luces de emergencia y los equipos aguantan con los
    /// SAI mientras les quede batería. Hay que ir al cuadro eléctrico y rearmarlo. Sin SAI, los servidores
    /// se van apagando ("Sin corriente").
    /// </summary>
    public class GestorEnergia : MonoBehaviour
    {
        public static GestorEnergia Instancia { get; private set; }

        [Tooltip("Segundos entre apagones (0 = nunca)")]
        public float intervalo = 0f;
        [Tooltip("% de batería de los SAI que se gasta por segundo durante un apagón")]
        public float consumoSAI = 3.5f;
        public float recargaSAI = 2f;
        public AveriaDef sinCorriente;
        public Light luzPrincipal;
        [Tooltip("Luces de las salas: se apagan en el apagón")]
        public List<Light> lucesSala = new List<Light>();
        Color ecuadorNormal, sueloNormal;
        public List<Light> lucesEmergencia = new List<Light>();
        public List<Renderer> panelesTecho = new List<Renderer>();
        public Color colorPanel = new Color(0.95f, 0.97f, 1f);

        public bool Apagon { get; private set; }
        public float CargaSAI { get; private set; } = 100f;
        public bool HaySAI => CargaSAI > 0 && ContarSAIs(false) > 0;
        static int ContarSAIs(bool rotos)
        {
            int n = 0; var ga = GestorAverias.Instancia;
            if (ga) for (int i = 0; i < ga.Equipos.Count; i++) if (ga.Equipos[i].tipo == TipoDispositivo.SAI && ga.Equipos[i].Roto == rotos) n++;
            return n;
        }

        float siguiente, siguienteCorte, intensidadNormal;
        Color ambienteNormal;
        Material matPanelEncendido, matPanelApagado;

        void Awake() { Instancia = this; }

        void Start()
        {
            siguiente = intervalo > 0 ? intervalo * Random.Range(0.6f, 1f) : float.MaxValue;
            if (luzPrincipal) intensidadNormal = luzPrincipal.intensity;
            ambienteNormal = RenderSettings.ambientLight;
            ecuadorNormal = RenderSettings.ambientEquatorColor; sueloNormal = RenderSettings.ambientGroundColor;
            foreach (var l in lucesEmergencia) if (l) l.enabled = false;
            if (panelesTecho.Count > 0)
            {
                matPanelEncendido = panelesTecho[0].sharedMaterial;
                matPanelApagado = new Material(matPanelEncendido) { color = new Color(0.12f, 0.12f, 0.14f) };
                matPanelApagado.DisableKeyword("_EMISSION");
            }
        }

        public void Configurar(float cadaSegundos) { intervalo = cadaSegundos; siguiente = intervalo > 0 ? intervalo * Random.Range(0.6f, 1f) : float.MaxValue; }

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (Apagon) foreach (var l in lucesEmergencia) if (l) l.intensity = 1.6f + Mathf.Sin(Time.time * 3f) * 0.3f;   // parpadeo
            if (!gp || !gp.Jugando || !Red.Simula) return;

            if (!Apagon)
            {
                CargaSAI = Mathf.Min(100f, CargaSAI + recargaSAI * Time.deltaTime);
                siguiente -= Time.deltaTime;
                if (siguiente <= 0) EmpezarApagon();
                return;
            }

            int rotos = ContarSAIs(true);
            float consumo = consumoSAI / (1f + 0.4f * Progreso.Nivel(Progreso.Mejora.SAI)) * (1f + rotos);
            CargaSAI = Mathf.Max(0, CargaSAI - consumo * Time.deltaTime);
            if (!HaySAI && sinCorriente && GestorAverias.Instancia)
            {
                siguienteCorte -= Time.deltaTime;
                if (siguienteCorte <= 0)
                {
                    siguienteCorte = 4f;
                    if (GestorAverias.Instancia.Romper(null, sinCorriente, true))
                        gp.Aviso("¡Sin SAI! Los servidores se apagan");
                }
            }
        }

        public void EmpezarApagon()
        {
            if (Apagon) return;
            Apagon = true;
            siguienteCorte = 2f;
            VerApagon(true);
            GestorPartida.Instancia?.Aviso("¡APAGÓN! Rearma el cuadro eléctrico");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Apagon);
        }

        public void Restaurar()
        {
            if (!Apagon) return;
            Apagon = false;
            siguiente = intervalo > 0 ? intervalo * Random.Range(0.8f, 1.2f) : float.MaxValue;
            VerApagon(false);
            int pts = GestorPartida.Instancia ? GestorPartida.Instancia.Sumar(15) : 15;
            GestorPartida.Instancia?.Aviso($"[rayo] [hecho] +{pts}");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Reparado);
        }

        // ---- la hora del día tiñe la luz (ver AmbienteSala) ----
        Color tinteLuz = Color.white, tinteAmbiente = Color.white, luzNormal; bool luzGuardada;
        public void Tintar(Color luz, Color ambiente)
        {
            if (luzPrincipal && !luzGuardada) { luzNormal = luzPrincipal.color; luzGuardada = true; }
            tinteLuz = luz; tinteAmbiente = ambiente;
            if (luzPrincipal && !Ciudad.Dentro) luzPrincipal.color = luzNormal * tinteLuz;
            Ambientar(Apagon);
        }
        void Ambientar(bool apagon)
        {
            if (Ciudad.Dentro) return;
            float k = apagon ? 0.25f : 1f;
            RenderSettings.ambientLight = ambienteNormal * tinteAmbiente * k;
            RenderSettings.ambientEquatorColor = ecuadorNormal * tinteAmbiente * k;
            RenderSettings.ambientGroundColor = sueloNormal * tinteAmbiente * k;
        }

        /// <summary>Luces del apagón (o normales).</summary>
        void VerApagon(bool si)
        {
            if (luzPrincipal) luzPrincipal.intensity = si ? intensidadNormal * 0.12f : intensidadNormal;
            Ambientar(si);
            foreach (var l in lucesSala) if (l) l.enabled = !si;
            foreach (var l in lucesEmergencia) if (l) l.enabled = si;
            if (si && matPanelApagado) foreach (var r in panelesTecho) r.sharedMaterial = matPanelApagado;
            if (!si && matPanelEncendido) foreach (var r in panelesTecho) r.sharedMaterial = matPanelEncendido;
        }

        /// <summary>En los demás ordenadores: copia el apagón y la carga de los SAI del anfitrión.</summary>
        public void AplicarRed(bool apagon, float carga)
        {
            CargaSAI = carga;
            if (apagon == Apagon) return;
            Apagon = apagon;
            VerApagon(apagon);
            GestorSonido.Instancia?.TocarLocal(apagon ? GestorSonido.Sonido.Apagon : GestorSonido.Sonido.Reparado);
        }

        public void AjustarLuz(float factor)
        {
            if (!luzPrincipal) return;
            if (intensidadNormal <= 0) intensidadNormal = luzPrincipal.intensity;
            intensidadNormal *= factor;
            ambienteNormal = RenderSettings.ambientLight * factor;
            RenderSettings.ambientLight = ambienteNormal;
            ecuadorNormal = RenderSettings.ambientEquatorColor * factor; RenderSettings.ambientEquatorColor = ecuadorNormal;
            sueloNormal = RenderSettings.ambientGroundColor * factor; RenderSettings.ambientGroundColor = sueloNormal;
            foreach (var l in lucesSala) if (l) l.intensity *= Mathf.Lerp(1f, factor, 0.6f);
            if (!Apagon) luzPrincipal.intensity = intensidadNormal;
        }
    }
}
