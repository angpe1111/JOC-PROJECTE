#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TallerInformatico.Editor
{
    /// <summary>
    /// Lanza la prueba automática: abre la escena, entra en Play y añade PruebaPartida.
    /// Menú: Taller > Prueba automática. También se lanza si aparece el archivo Temp/ejecutar_prueba_taller
    /// (para poder pedirla desde fuera de Unity). Temp/parar_prueba_taller sale de Play y Temp/refrescar_taller recarga los scripts.
    /// </summary>
    [InitializeOnLoad]
    public static class PruebaAutomatica
    {
        const string Disparador = "Temp/ejecutar_prueba_taller";
        const string Parar = "Temp/parar_prueba_taller";
        const string Refrescar = "Temp/refrescar_taller";
        const string Clave = "Taller.pruebaPendiente";

        static PruebaAutomatica()
        {
            EditorApplication.update += Vigilar;
            EditorApplication.playModeStateChanged += cambio =>
            {
                if (cambio == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Clave, false))
                {
                    SessionState.SetBool(Clave, false);
                    new GameObject("Prueba automática").AddComponent<PruebaPartida>();
                }
            };
        }

        static void Vigilar()
        {
            if (File.Exists(Parar))
            {
                File.Delete(Parar);
                if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (File.Exists(Refrescar)) { File.Delete(Refrescar); AssetDatabase.Refresh(); return; }   // recompila aunque Unity no tenga el foco
            if (!File.Exists(Disparador)) return;
            File.Delete(Disparador);
            Lanzar();
        }

        [MenuItem("Taller/Prueba automática")]
        public static void Lanzar()
        {
            if (File.Exists(PruebaPartida.Resultado)) File.Delete(PruebaPartida.Resultado);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(CreadorEscena.EscenaRuta);
            PlayerSettings.runInBackground = true;   // que siga aunque Unity no tenga el foco
            SessionState.SetBool(Clave, true);
            EditorApplication.isPlaying = true;
        }
    }
}
#endif
