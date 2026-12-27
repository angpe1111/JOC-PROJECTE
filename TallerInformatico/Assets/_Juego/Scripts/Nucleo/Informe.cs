using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Los últimos errores y los datos del equipo, para copiarlos y pasárselos a quien lo tenga que arreglar. No se envía a ningún sitio.</summary>
    public static class Informe
    {
        static readonly Queue<string> errores = new Queue<string>();
        public static int Errores { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Escuchar()
        {
            errores.Clear(); Errores = 0;
            Application.logMessageReceived -= AlLog; Application.logMessageReceived += AlLog;
        }
        static void AlLog(string texto, string pila, LogType tipo)
        {
            if (tipo != LogType.Exception && tipo != LogType.Error && tipo != LogType.Assert) return;
            Errores++;
            errores.Enqueue($"[{Time.realtimeSinceStartup:0}s] {texto}\n{(pila != null && pila.Length > 600 ? pila.Substring(0, 600) : pila)}");
            while (errores.Count > 12) errores.Dequeue();
        }
        public static void Copiar()
        {
            var gp = GestorPartida.Instancia;
            var b = new StringBuilder();
            b.AppendLine($"Taller Informático {Application.version}");
            b.AppendLine($"{SystemInfo.operatingSystem} · {SystemInfo.processorType} · {SystemInfo.systemMemorySize} MB");
            b.AppendLine($"{SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · {Screen.width}x{Screen.height}");
            if (gp) b.AppendLine($"Turno: {(gp.NivelActual ? gp.NivelActual.nombre : "-")} · en red: {Red.Activa} · jugadores: {Jugador.Todos.Count} · reglas: {Modificadores.Activos}");
            b.AppendLine($"Errores: {Errores}");
            foreach (var e in errores) b.AppendLine(e);
            GUIUtility.systemCopyBuffer = b.ToString();
        }
    }

    /// <summary>El sobre de cada día: un poco de dinero al abrir el juego, más si se viene varios días seguidos.</summary>
    public static class SobreDiario
    {
        public static int Racha => PlayerPrefs.GetInt("Taller.sobre.racha", 0);
        public static bool Pendiente => PlayerPrefs.GetInt("Taller.sobre.dia", -999999) < GestorPartida.Hoy;
        static int RachaDeHoy => PlayerPrefs.GetInt("Taller.sobre.dia", -999999) == GestorPartida.Hoy - 1 ? Racha + 1 : 1;
        public static int Premio => 100 + 50 * Mathf.Min(RachaDeHoy, 7);
        public static int Cobrar()
        {
            if (!Pendiente) return 0;
            int r = RachaDeHoy, p = Premio;
            PlayerPrefs.SetInt("Taller.sobre.racha", r); PlayerPrefs.SetInt("Taller.sobre.dia", GestorPartida.Hoy);
            Progreso.Dinero += p; return p;
        }
    }
}
