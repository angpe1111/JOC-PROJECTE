using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Un tipo de objeto que se puede llevar: pieza, herramienta, pieza rota, escalera...</summary>
    [CreateAssetMenu(menuName = "Taller/Objeto", fileName = "Objeto")]
    public class ObjetoDef : ScriptableObject
    {
        public enum Forma { Pieza, Torre, Ventilador, Cilindro, Caja, Escalera, Fregona }

        public string nombre = "Objeto";
        public Color color = Color.white;
        public Forma forma = Forma.Pieza;
        public Vector3 escala = new Vector3(0.35f, 0.12f, 0.35f);
        [Tooltip("Pieza estropeada: cuenta para las misiones de reciclaje")]
        public bool esRoto;
        [Tooltip("Multiplica la velocidad mientras se lleva (1 = normal, 0.6 = pesa mucho y no deja saltar)")]
        [Range(0.3f, 1f)] public float velocidadAlLlevar = 1f;
        [Tooltip("Al dejarlo en el suelo es sólido (se puede subir encima, como una escalera)")]
        public bool solidoEnSuelo;
        [Tooltip("Herramienta que acelera las reparaciones (x2) mientras se lleva en la mano")]
        public bool aceleraReparacion;
        [Tooltip("Si es una bebida: segundos que corre más quien se la bebe (tecla de reparar)")]
        public float segundosBebida;
        [Tooltip("Sirve como cualquier pieza o USB que pida un equipo (la patata). Se gasta al usarla.")]
        public bool comodin;
        [Tooltip("Usos antes de gastarse (0 = infinitos). Al gastarse se convierte en 'gastado'.")]
        public int usos;
        public ObjetoDef gastado;
        [Tooltip("Si es una caja del pedido: la pieza que trae (se vacía en la estantería de esa pieza)")]
        public ObjetoDef contenidoCaja;
        [Tooltip("Cuántas piezas trae la caja")]
        public int unidadesCaja;
        [Tooltip("Opcional: modelo propio. Si está vacío se usa una forma simple de color.")]
        public GameObject prefab;
    }
}
