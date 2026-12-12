#if UNITY_EDITOR
using System.Linq;
using UnityEditor;

namespace TallerInformatico.Editor
{
    /// <summary>
    /// Ajustes de importación de los modelos de personaje (carpeta Modelos):
    /// rig Humanoid creado desde el propio modelo y animaciones de movimiento en bucle.
    /// </summary>
    public class ImportarPoxe : AssetPostprocessor
    {
        static readonly string[] EnBucle = { "Quieto", "Andar", "Correr", "Conducir" };

        void OnPreprocessModel()
        {
            if (!assetPath.Contains("/_Juego/Modelos/")) return;
            var imp = (ModelImporter)assetImporter;
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;   // el material lo pone CreadorEscena
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.Contains("/_Juego/Modelos/")) return;
            var imp = (ModelImporter)assetImporter;
            var clips = imp.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            foreach (var c in clips)
            {
                string corto = c.takeName.Contains("|") ? c.takeName.Substring(c.takeName.LastIndexOf('|') + 1) : c.takeName;
                c.name = corto;
                c.loopTime = EnBucle.Contains(corto);
                c.lockRootRotation = true;
                c.lockRootHeightY = false;
                c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionXZ = true;
                c.keepOriginalPositionY = true;
            }
            imp.clipAnimations = clips;
        }
    }
}
#endif
