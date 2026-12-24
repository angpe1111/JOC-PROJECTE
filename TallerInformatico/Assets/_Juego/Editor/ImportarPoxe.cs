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
        public override uint GetVersion() => 7;   // al cambiar estos ajustes, súbelo para que Unity reimporte los modelos

        static readonly string[] EnBucle = { "Quieto", "Andar", "Correr", "Caminar_Llevando", "Conducir", "Reparar", "Saltar", "Celebrar", "Saludar", "Baile_Robot", "Baile_Saltitos", "Baile_Ola", "Baile_Giro",
                                                     "Baile_Pantallazo", "Baile_Reiniciar", "Baile_Pollo", "Baile_Gusano",
                                                     "Patinar", "Esc_Hombro", "Esc_Decidido", "Esc_Espuma" };

        void OnPreprocessModel()
        {
            if (!assetPath.Contains("/_Juego/Modelos/")) return;
            var imp = (ModelImporter)assetImporter;
            // Generic: las animaciones se reproducen tal cual se hicieron en Blender. Con Humanoid, Unity las pasaba
            // a "músculos" y las rehacía sobre su idea del esqueleto: hombros retorcidos y mangas estiradas.
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.optimizeGameObjects = false;   // hacen falta los huesos (IK de las manos, chispas de los golpes)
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
                c.loopTime = corto.StartsWith("Baile_") || EnBucle.Contains(corto);   // todos los bailes se repiten, también los que se añadan
                c.lockRootRotation = true;
                c.lockRootHeightY = true;          // la altura va en la pose: así puede tumbarse en el suelo (gusano, pantallazo)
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
