using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Qué clase de equipo es. Cada avería solo le pasa a un tipo de equipo.</summary>
    public enum TipoDispositivo { Servidor, Switch, Climatizacion, SAI, Fibra, Portatil }

    /// <summary>
    /// Un tipo de avería: en qué equipo pasa, qué pieza o herramienta hace falta, cuánto se tarda,
    /// qué pieza rota sale y cuánto aguanta el equipo antes de caerse.
    /// </summary>
    [CreateAssetMenu(menuName = "Taller/Avería", fileName = "Averia")]
    public class AveriaDef : ScriptableObject
    {
        public string nombre = "Avería";
        public TipoDispositivo dispositivo = TipoDispositivo.Servidor;
        [Tooltip("Pieza o herramienta necesaria. Vacío = se arregla solo con las manos.")]
        public ObjetoDef pieza;
        [Tooltip("Herramienta: no se gasta. Hay que tenerla en la mano mientras se repara (extintor, USB...).")]
        public bool herramienta;
        [Tooltip("Pieza estropeada que sale al repararlo (va al reciclaje). Puede quedar vacío.")]
        public ObjetoDef piezaRota;
        [Tooltip("Segundos manteniendo el botón de reparar")]
        public float tiempoReparacion = 2.5f;
        [Tooltip("Segundos hasta que el equipo se cae si nadie lo arregla")]
        public float tiempoLimite = 40f;
        public int puntos = 15;
        [Tooltip("Más alto = sale más a menudo. 0 = nunca sale sola (solo por misiones, eventos o incendios).")]
        public float probabilidad = 1f;

        [Header("Especiales")]
        [Tooltip("Avería desconocida: al 'repararla' con la herramienta se descubre la avería real")]
        public bool diagnostico;
        [Tooltip("Se contagia al equipo de al lado si no se arregla a tiempo (hackeo)")]
        public bool seContagia;
        public float segundosParaContagiar = 15f;
        [Tooltip("Hay que estar subido (ojos a más de 2 m), p. ej. en una escalera")]
        public bool necesitaAltura;
    }
}
