using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Tipos de estación de proceso. Añade aquí los nuevos.</summary>
    public enum TipoEstacion { Clonar, GrabarUSB, Crimpar, Cargar }

    /// <summary>Lo que hace una estación de proceso: metes 'entrada' y sale 'salida'.
    /// Las automáticas trabajan solas; las manuales (crimpadora) necesitan mantener Reparar.
    /// Si 'quemado' no está vacío y no la sacas a tiempo, se estropea.</summary>
    [CreateAssetMenu(menuName = "Taller/Proceso de estación", fileName = "Proceso")]
    public class ProcesoDef : ScriptableObject
    {
        public TipoEstacion estacion = TipoEstacion.Clonar;
        public ObjetoDef entrada;
        public ObjetoDef salida;
        public float tiempo = 5f;
        [Tooltip("Vacío = nunca se estropea")]
        public ObjetoDef quemado;
        [Tooltip("Segundos que aguanta terminado antes de estropearse")]
        public float tiempoQuemado = 8f;
    }
}
