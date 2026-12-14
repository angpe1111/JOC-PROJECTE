using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Tutorial corto la primera vez que se juega: unos pasos que se van cumpliendo jugando. T lo salta.</summary>
    public class Tutorial : MonoBehaviour
    {
        public static Tutorial Instancia { get; private set; }
        int paso = -1;
        float tFinal;

        static readonly string[] Textos =
        {
            "Muévete con WASD (o con la palanca del mando). La rueda del ratón acerca y aleja la cámara.",
            "Ve al ALMACÉN (sala de abajo a la izquierda) y coge una pieza con E.",
            "Los equipos averiados parpadean en rojo en el minimapa. Ve a uno y pulsa E para meterle la pieza que pide.",
            "Ahora mantén F (o el clic izquierdo) para repararlo.",
            "¡Bien! Las piezas rotas van a las papeleras verdes de reciclaje. Vigila la temperatura, los apagones… y el lavabo. Suerte.",
        };

        /// <summary>Texto del paso actual o null.</summary>
        public string Texto => paso >= 0 && paso < Textos.Length ? Textos[paso] : null;
        public int Paso => paso;
        public int Pasos => Textos.Length;

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Update()
        {
            var gp = GestorPartida.Instancia;
            var j = Jugador.Local;
            if (!gp || !j) return;
            if (paso < 0)
            {
                if (gp.Jugando && !Opciones.TutorialHecho && !Red.EsCliente) paso = 0;
                return;
            }
            if (paso >= Textos.Length) return;
            if (Input.GetKeyDown(KeyCode.T) || gp.Fase == GestorPartida.Estado.Fin) { Terminar(); return; }
            switch (paso)
            {
                case 0: if (j.StatMetros > 4f) paso++; break;
                case 1: if (j.Lleva || j.StatPiezas > 0) paso++; break;
                case 2:
                    var ga = GestorAverias.Instancia;
                    if (ga) foreach (var s in ga.Rotos) if (s && s.PiezaPuesta) { paso++; break; }
                    if (j.StatReparaciones > 0) paso = 4;
                    break;
                case 3: if (j.StatReparaciones > 0) { paso++; tFinal = 7f; } break;
                case 4: if ((tFinal -= Time.deltaTime) <= 0) Terminar(); break;
            }
            if (paso == 4 && tFinal <= 0 && j.StatReparaciones > 0 && tFinal == 0) tFinal = 7f;
        }

        void Terminar()
        {
            paso = Textos.Length;
            Opciones.TutorialHecho = true;
            PlayerPrefs.Save();
        }
    }
}
