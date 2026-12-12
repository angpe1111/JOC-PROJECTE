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
        public List<Light> lucesEmergencia = new List<Light>();
        public List<Renderer> panelesTecho = new List<Renderer>();
        public Color colorPanel = new Color(0.95f, 0.97f, 1f);

        public bool Apagon { get; private set; }
        public float CargaSAI { get; private set; } = 100f;
        public bool HaySAI => CargaSAI > 0 && SAIs.Any(s => !s.Roto);
        IEnumerable<Servidor> SAIs => GestorAverias.Instancia ? GestorAverias.Instancia.Equipos.Where(e => e.tipo == TipoDispositivo.SAI) : Enumerable.Empty<Servidor>();

        float siguiente, siguienteCorte, intensidadNormal;
        Color ambienteNormal;
        Material matPanelEncendido, matPanelApagado;

        void Awake() { Instancia = this; }

        void Start()
        {
            siguiente = intervalo > 0 ? intervalo * Random.Range(0.6f, 1f) : float.MaxValue;
            if (luzPrincipal) intensidadNormal = luzPrincipal.intensity;
            ambienteNormal = RenderSettings.ambientLight;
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
            if (!gp || !gp.Jugando) return;

            if (!Apagon)
            {
                CargaSAI = Mathf.Min(100f, CargaSAI + recargaSAI * Time.deltaTime);
                siguiente -= Time.deltaTime;
                if (siguiente <= 0) EmpezarApagon();
                return;
            }

            int rotos = SAIs.Count(s => s.Roto);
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
            // parpadeo de las luces de emergencia
            foreach (var l in lucesEmergencia) if (l) l.intensity = 1.6f + Mathf.Sin(Time.time * 3f) * 0.3f;
        }

        public void EmpezarApagon()
        {
            if (Apagon) return;
            Apagon = true;
            siguienteCorte = 2f;
            if (luzPrincipal) luzPrincipal.intensity = intensidadNormal * 0.12f;
            RenderSettings.ambientLight = ambienteNormal * 0.25f;
            foreach (var l in lucesEmergencia) if (l) l.enabled = true;
            if (matPanelApagado) foreach (var r in panelesTecho) r.sharedMaterial = matPanelApagado;
            GestorPartida.Instancia?.Aviso("¡APAGÓN! Rearma el cuadro eléctrico");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Apagon);
        }

        public void Restaurar()
        {
            if (!Apagon) return;
            Apagon = false;
            siguiente = intervalo > 0 ? intervalo * Random.Range(0.8f, 1.2f) : float.MaxValue;
            if (luzPrincipal) luzPrincipal.intensity = intensidadNormal;
            RenderSettings.ambientLight = ambienteNormal;
            foreach (var l in lucesEmergencia) if (l) l.enabled = false;
            if (matPanelEncendido) foreach (var r in panelesTecho) r.sharedMaterial = matPanelEncendido;
            GestorPartida.Instancia?.Sumar(15);
            GestorPartida.Instancia?.Aviso("Luz restablecida  +15");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Reparado);
        }

        public void AjustarLuz(float factor)
        {
            if (!luzPrincipal) return;
            if (intensidadNormal <= 0) intensidadNormal = luzPrincipal.intensity;
            intensidadNormal *= factor;
            ambienteNormal = RenderSettings.ambientLight * factor;
            RenderSettings.ambientLight = ambienteNormal;
            if (!Apagon) luzPrincipal.intensity = intensidadNormal;
        }
    }
}
