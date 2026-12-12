using UnityEngine;

namespace TallerInformatico
{
    public enum TipoMision
    {
        [Tooltip("Mete 'averia' en 'cantidad' equipos y hay que repararlos todos")] ArreglarEquipos,
        [Tooltip("Instalar 'cantidad' servidores en racks vacíos")] InstalarServidores,
        [Tooltip("Llevar 'cantidad' piezas rotas al reciclaje")] Reciclar,
        [Tooltip("Mantener el uptime por encima de 'umbral' durante 'cantidad' segundos seguidos")] MantenerUptime,
        [Tooltip("Ir al teléfono y atender (mantener Reparar)")] AtenderLlamada,
    }

    /// <summary>Una misión (encargo especial del jefe) con su tiempo límite y recompensa.</summary>
    [CreateAssetMenu(menuName = "Taller/Misión", fileName = "Mision")]
    public class MisionDef : ScriptableObject
    {
        public string titulo = "Misión";
        [TextArea] public string descripcion;
        public TipoMision tipo;
        public int cantidad = 1;
        [Tooltip("Para ArreglarEquipos: la avería que se mete en los equipos")]
        public AveriaDef averia;
        [Tooltip("Para MantenerUptime: porcentaje mínimo")]
        public float umbral = 90f;
        public float tiempoLimite = 90f;
        public int recompensa = 40;
        [Tooltip("Puntos que se pierden si caduca")]
        public int penalizacion = 15;
    }
}
