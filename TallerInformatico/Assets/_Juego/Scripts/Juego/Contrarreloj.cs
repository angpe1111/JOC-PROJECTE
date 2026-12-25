using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// El modo contrarreloj: el reloj empieza corto, cada reparación le suma segundos y cada equipo que se cae se los quita.
    /// Cuanto más aguantas, más deprisa se rompe todo y menos segundos da cada arreglo. Aquí están las cuentas y el
    /// marcador del circuito (el semáforo de la salida y el reloj de la pared). El reloj lo lleva GestorPartida.
    /// </summary>
    public class Contrarreloj : MonoBehaviour
    {
        public const float Inicio = 75f, Tope = 120f, Penalizacion = 6f, Apuro = 10f;
        /// <summary>Segundos hasta que el ritmo es el máximo.</summary>
        public const float Subida = 300f;
        public static readonly int[] Medallas = { 120, 195, 285 };   // bronce, plata y oro

        /// <summary>Lo que suma arreglar esto: lo que cuesta más, más.</summary>
        public static float Premio(AveriaDef a, bool estabaCaido, bool deGolpe, float aguantado)
        {
            if (!a) return 0;
            bool fuego = GestorAverias.Instancia && a == GestorAverias.Instancia.averiaIncendio;
            float s = deGolpe ? 3f : fuego ? 5f : !a.pieza ? 5f : a.herramienta ? 8f : a.pieza.nombre == "SSD con SO" || a.pieza.nombre == "Cable RJ45" ? 11f : 8f;
            s *= Mathf.Lerp(1.2f, 0.45f, aguantado / Subida);
            s /= 1f + 0.55f * (Dificultad.Jugadores - 1);   // entre más se arregla más: cada arreglo vale menos
            s *= Dificultad.Actual switch { Dificultad.Nivel.Facil => 1.2f, Dificultad.Nivel.Dificil => 0.85f, _ => 1f };
            if (estabaCaido && !fuego) s *= 0.5f;
            return Mathf.Max(1f, Mathf.Round(s * PowerUps.FactorPuntos));
        }

        public static int MedallasCon(float segundos) { int n = 0; foreach (int m in Medallas) if (segundos >= m) n++; return n; }
        public static string Reloj(float s) { int t = Mathf.Max(0, Mathf.FloorToInt(s)); return $"{t / 60}:{t % 60:00}"; }

        // ------------------------------------------------------------------ marcador del circuito
        [Tooltip("Las luces del semáforo, de izquierda a derecha")] public Renderer[] focos = new Renderer[0];
        [Tooltip("Segmentos del reloj: siete por cifra (minutos, decenas y unidades)")] public Renderer[] segmentos = new Renderer[0];

        //  segmentos: 0 arriba, 1 arriba dcha., 2 abajo dcha., 3 abajo, 4 abajo izda., 5 arriba izda., 6 en medio
        static readonly int[] Cifras = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };
        static readonly Color Ambar = new Color(1f, 0.62f, 0.1f), Rojo = new Color(1f, 0.12f, 0.08f), Verde = new Color(0.2f, 1f, 0.35f), Apagado = new Color(0.09f, 0.08f, 0.08f);
        int mostrado = -1, semaforo = -1, pitido = -1;

        void Update()
        {
            var gp = GestorPartida.Instancia;
            if (!gp) return;
            bool salida = gp.Fase == GestorPartida.Estado.CuentaAtras;
            // semáforo: se encienden de dos en dos y al salir se ponen todos verdes un momento
            int luces = salida ? Mathf.Clamp(Mathf.FloorToInt(gp.cuentaAtras - gp.CuentaAtrasRestante) * 2 + 1, 1, 5) : gp.Jugando && gp.Aguantado < 3f ? 10 : 0;
            if (luces != semaforo)
            {
                semaforo = luces;
                for (int i = 0; i < focos.Length; i++) if (focos[i]) focos[i].sharedMaterial = luces == 10 ? Paleta.Luz(Verde, 2f) : i < luces ? Paleta.Luz(Rojo, 2f) : Paleta.De(Apagado);
            }
            int seg = Mathf.Clamp(Mathf.CeilToInt(gp.Restante), 0, 599);
            bool apuro = gp.Jugando && gp.Restante < Apuro;
            int clave = seg + (apuro ? 1000 : 0);
            if (clave != mostrado) { mostrado = clave; Marcar(seg, apuro ? Rojo : Ambar); }
            // los últimos segundos se oyen
            if (apuro && seg > 0 && seg != pitido) { pitido = seg; GestorSonido.Instancia?.TocarLocal(GestorSonido.Sonido.Pitido); }
            if (!apuro) pitido = -1;
        }

        void Marcar(int seg, Color c)
        {
            var si = Paleta.Luz(c, 1.8f); var no = Paleta.De(Apagado);
            for (int d = 0; d < 3; d++)
            {
                int cifra = Cifras[d == 0 ? seg / 60 : d == 1 ? seg % 60 / 10 : seg % 10];
                for (int s = 0; s < 7; s++) { int i = d * 7 + s; if (i < segmentos.Length && segmentos[i]) segmentos[i].sharedMaterial = (cifra >> s & 1) != 0 ? si : no; }
            }
        }
    }
}
