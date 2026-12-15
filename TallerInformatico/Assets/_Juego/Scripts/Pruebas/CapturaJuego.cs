using System.Collections;
using System.IO;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Fotos de cada personaje en cada estado de su Animator dentro del juego (con IK, cámara, todo).
    /// Se activa desde el editor (Temp/capturar_juego). Deja Temp/juego_[personaje].png, una fila por estado.
    /// </summary>
    public class CapturaJuego : MonoBehaviour
    {
        public const string Activo = "Temp/capturar_juego_activo", Listo = "Temp/juego_capturas_listo";
        static readonly string[] Estados = { "Llevando", "Llevando andando", "Quieto", "Andar", "Correr", "Trabajando", "Saltar", "Tropezar", "Celebrar", "Baile 1", "Baile 2", "Baile 3", "Baile 4", "Baile 5", "Baile 6", "Baile 7", "Baile 8" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Arrancar()
        {
            if (!Application.isEditor || !File.Exists(Activo)) return;
            new GameObject("Captura juego").AddComponent<CapturaJuego>();
        }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            var j = Jugador.Local;
            var mj = j ? j.GetComponent<ModelosJugador>() : null;
            var texto = new System.Text.StringBuilder();
            if (!mj) { File.WriteAllText(Listo, "no hay jugador con modelos"); yield break; }
            j.enabled = false;   // que el jugador no pise los estados del Animator mientras se hacen las fotos
            const int an = 200, al = 260, cols = 4;
            var rt = new RenderTexture(an, al, 24);
            var cam = new GameObject("cam captura").AddComponent<Camera>();
            cam.targetTexture = rt; cam.fieldOfView = 42; cam.nearClipPlane = 0.05f; cam.farClipPlane = 30;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.12f, 0.14f, 0.2f);
            var lectura = new Texture2D(an, al, TextureFormat.RGB24, false);
            Objeto pieza = null;
            for (int m = 0; m < mj.modelos.Length; m++)
            {
                mj.Poner(m);
                var a = mj.modelos[m];
                var hoja = new Texture2D(an * cols, al * Estados.Length, TextureFormat.RGB24, false);
                for (int e = 0; e < Estados.Length; e++)
                {
                    string est = Estados[e];
                    float vel = est == "Andar" || est == "Llevando andando" ? 4.6f : est == "Correr" ? 7.4f : 0f;
                    string estado = (est == "Quieto" || est == "Andar" || est == "Correr" || est.StartsWith("Llevando")) ? "Moverse" : est;
                    // llevar una pieza en la mano (para ver las manos con IK)
                    if (est.StartsWith("Llevando") && !pieza)
                    {
                        var disp = FindFirstObjectByType<Dispensador>();
                        if (disp && disp.objeto)
                        {
                            pieza = Objeto.Crear(disp.objeto, j.mano.position);
                            pieza.transform.SetParent(j.mano, false); pieza.transform.localPosition = Vector3.zero; pieza.transform.localRotation = Quaternion.identity;
                        }
                    }
                    if (!est.StartsWith("Llevando") && pieza) { Destroy(pieza.gameObject); pieza = null; }
                    j.EspejoEstado(false, 0, false, pieza, new System.Collections.Generic.List<Objeto>());
                    bool hay = a.HasState(0, Animator.StringToHash(estado));
                    for (int k = 0; k < cols; k++)
                    {
                        a.SetFloat("Velocidad", vel);
                        if (k == 0)
                        {
                            a.SetBool("Trabajando", est == "Trabajando"); a.SetBool("Celebrando", est == "Celebrar"); a.SetBool("EnElAire", est == "Saltar");
                            a.SetInteger("Baile", est.StartsWith("Baile ") ? int.Parse(est.Substring(6)) : 0);
                            if (hay) a.Play(estado, 0, 0f);
                        }
                        yield return new WaitForSecondsRealtime(0.55f);
                        if (estado == "Moverse") a.SetFloat("Velocidad", vel);
                        var c = j.transform.position + Vector3.up * 0.9f;
                        cam.transform.position = c + j.transform.forward * 2.6f + j.transform.right * 1.2f + Vector3.up * 0.3f;
                        cam.transform.LookAt(c);
                        cam.Render();
                        RenderTexture.active = rt; lectura.ReadPixels(new Rect(0, 0, an, al), 0, 0); lectura.Apply(); RenderTexture.active = null;
                        hoja.SetPixels(k * an, (Estados.Length - 1 - e) * al, an, al, lectura.GetPixels());
                    }
                    texto.AppendLine($"{Personajes.Nombres[m]} fila {e + 1}: {est} {(hay ? "" : "(NO EXISTE)")}");
                }
                hoja.Apply();
                File.WriteAllBytes($"Temp/juego_{Personajes.Nombres[m]}.png", hoja.EncodeToPNG());
            }
            File.WriteAllText(Listo, texto.ToString());
        }
    }
}
