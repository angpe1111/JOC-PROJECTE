using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Un turno (nivel): duración, ritmo de averías y qué eventos pasan.</summary>
    [CreateAssetMenu(menuName = "Taller/Nivel", fileName = "Nivel")]
    public class NivelDef : ScriptableObject
    {
        public string nombre = "Turno";
        [TextArea] public string descripcion;
        public float duracion = 300f;

        [Header("Averías")]
        public float intervaloInicial = 8f;
        public float intervaloFinal = 3.5f;
        public int maxSimultaneas = 8;

        [Header("Eventos (0 = nunca)")]
        [Tooltip("Segundos entre apagones")] public float intervaloApagon = 0f;
        [Tooltip("Segundos entre fugas de agua")] public float intervaloFuga = 0f;
        [Tooltip("Segundos entre cables por el suelo")] public float intervaloCables = 0f;
        [Tooltip("Segundos entre usuarios con tickets")] public float intervaloTickets = 0f;
        [Tooltip("Segundos entre misiones")] public float intervaloMisiones = 30f;
        public bool jefe = true;
        public bool becario;
        [Range(0.3f, 1f)] public float luz = 1f;

        [Header("Estrellas (puntos para 1, 2 y 3)")]
        public int estrella1 = 150;
        public int estrella2 = 300;
        public int estrella3 = 500;
        [Tooltip("Obras que cortan pasos en este turno (bits: 1 = paso noroeste-suroeste, 2 = entrada oeste de la sala noroeste)")]
        public int obras;
    }
}
