using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Deja siempre algo de margen a la gráfica. Un límite de fotogramas no basta: si la gráfica no llega a él, trabaja al 100 % sin parar.
    /// Mide lo que tarda en dibujar y, si va justa, baja la resolución interna del 3D (los menús y textos siguen nítidos);
    /// si ni así, baja el tope de fotogramas. Cuando sobra, lo devuelve poco a poco.
    /// </summary>
    public class RitmoGrafica : MonoBehaviour
    {
        const float Justa = 0.85f, Meta = 0.72f, Sobra = 0.75f;
        static readonly int[] Topes = { 240, 165, 144, 120, 90, 75, 60, 50, 40, 30 };

        readonly FrameTiming[] tiempos = new FrameTiming[1];
        double sumaGpu; float sumaDt; int nGpu, nDt;
        float tBateria; float tCuenta, tEspera = 2f, tTranquila, esperaSubir = 6f, desdeSubida = 999f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Crear()
        {
            if (Application.isBatchMode) return;
            Opciones.PonerRitmo(1f, 0);
            var g = new GameObject("RitmoGrafica") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(g); g.AddComponent<RitmoGrafica>();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            desdeSubida += dt;
            if ((tBateria -= dt) <= 0) { tBateria = 5f; Opciones.MirarBateria(); }
            if (!Opciones.CuidarGrafica || !Application.isFocused || dt > 0.25f) { Limpiar(0.5f); return; }   // en segundo plano o cargando, la medida no vale
            FrameTimingManager.CaptureFrameTimings();
            if (tEspera > 0) { tEspera -= dt; return; }
            if (FrameTimingManager.GetLatestTimings(1, tiempos) > 0 && tiempos[0].gpuFrameTime > 0.05) { sumaGpu += tiempos[0].gpuFrameTime; nGpu++; }
            sumaDt += dt; nDt++; tCuenta += dt;
            if (tCuenta < 1f) return;

            int tope = Opciones.TopeFps;
            if (Opciones.TopeAuto > 0) tope = Mathf.Min(tope, Opciones.TopeAuto);
            if (Application.targetFrameRate > 0) tope = Mathf.Min(tope, Application.targetFrameRate);   // con batería se juega a 30
            float hueco = 1f / tope, medio = sumaDt / nDt;
            bool mide = nGpu >= nDt / 2;
            // qué parte del tiempo está ocupada. Sin medida de la gráfica, solo se sabe si no llega al tope
            float carga = mide ? (float)(sumaGpu / nGpu) / 1000f / hueco : medio > hueco * 1.15f ? medio / hueco : 0.8f;
            Limpiar(0);
            Decidir(carga, tope);
        }

        void Limpiar(float espera)
        {
            sumaGpu = 0; sumaDt = 0; nGpu = nDt = 0; tCuenta = 0;
            if (espera > 0) tEspera = espera;
        }

        void Decidir(float carga, int tope)
        {
            float escala = Opciones.EscalaAuto;
            float minima = Mathf.Ceil(Mathf.Clamp(620f / Mathf.Max(1, Screen.height), 0.55f, 0.9f) * 20f - 0.01f) / 20f;   // nunca por debajo de unas 620 líneas
            if (carga > Justa)
            {
                tTranquila = 0;
                if (desdeSubida < 10f) esperaSubir = Mathf.Min(esperaSubir * 2f, 120f);   // se subió demasiado pronto: la próxima, con más calma
                desdeSubida = 999f;
                if (escala > minima + 0.01f)
                    Poner(Mathf.Clamp(Mathf.Floor(escala * Mathf.Sqrt(Meta / carga) * 20f + 0.01f) / 20f, minima, escala - 0.05f), Opciones.TopeAuto);
                else
                    foreach (int t in Topes)
                        if (t < tope) { Poner(escala, t); break; }
                return;
            }
            tTranquila += 1f;
            if (tTranquila < esperaSubir) return;
            // sobra: primero se devuelven los fotogramas y luego la resolución, si la cuenta dice que cabe
            if (Opciones.TopeAuto > 0)
            {
                int sube = 0;
                foreach (int t in Topes) if (t > Opciones.TopeAuto) sube = t;
                int nuevo = sube == 0 || sube >= Opciones.TopeFps ? 0 : sube;
                if (carga * (nuevo == 0 ? Opciones.TopeFps : nuevo) / tope < Sobra) { Poner(escala, nuevo); desdeSubida = 0; }
            }
            else if (escala < 0.99f)
            {
                float e = Mathf.Min(1f, escala + 0.05f);
                if (carga * (e * e) / (escala * escala) < Sobra) { Poner(e, 0); desdeSubida = 0; }
            }
        }

        void Poner(float escala, int tope)
        {
            Opciones.PonerRitmo(escala, tope);
            tTranquila = 0; tEspera = 0.6f;
        }
    }
}
