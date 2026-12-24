using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Cosa alta (rack, armario...) que se vuelve invisible mientras tapa a un jugador desde la cámara de arriba.
    /// Su sombra se sigue viendo, así no se pierde la referencia.
    /// </summary>
    public class Ocultable : MonoBehaviour
    {
        [Tooltip("Si está vacío, todos los de sus hijos")]
        public Renderer[] renderers;
        float hasta;
        bool oculto;
        UnityEngine.Rendering.ShadowCastingMode[] antes;

        void Awake()
        {
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>(true);
        }

        public void Ocultar() { hasta = Time.time + 0.2f; if (!oculto) Aplicar(true); }

        void LateUpdate() { if (oculto && Time.time > hasta) Aplicar(false); }

        void Aplicar(bool si)
        {
            oculto = si;
            if (antes == null || antes.Length != renderers.Length)
            {
                antes = new UnityEngine.Rendering.ShadowCastingMode[renderers.Length];
                for (int i = 0; i < renderers.Length; i++) if (renderers[i]) antes[i] = renderers[i].shadowCastingMode;
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r && r.name == "Placa") { r.enabled = !si; continue; }   // letra pintada en el equipo: se va con él
                if (!r || r is ParticleSystemRenderer || r is MeshRenderer && (r.GetComponent<TextMesh>() || CartelIcono.Es(r))) continue;
                r.shadowCastingMode = si ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : antes[i];
            }
        }
    }
}
