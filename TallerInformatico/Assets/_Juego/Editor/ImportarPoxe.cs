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
        public override uint GetVersion() => 8;   // al cambiar estos ajustes, súbelo para que Unity reimporte los modelos

        static readonly string[] EnBucle = { "Quieto", "Andar", "Correr", "Caminar_Llevando", "Conducir", "Reparar", "Saltar", "Celebrar", "Saludar", "Baile_Robot", "Baile_Saltitos", "Baile_Ola", "Baile_Giro",
                                                     "Baile_Pantallazo", "Baile_Reiniciar", "Baile_Pollo", "Baile_Gusano",
                                                     "Patinar", "Esc_Hombro", "Esc_Decidido", "Esc_Espuma" };

        void OnPreprocessModel()
        {
            if (assetPath.Contains("/_Juego/Resources/Cosmeticos/"))
            {
                // accesorios de la tienda: solo mallas, con el color en los vértices (Taller/Accesorio)
                var acc = (ModelImporter)assetImporter;
                acc.animationType = ModelImporterAnimationType.None; acc.importAnimation = false;
                acc.materialImportMode = ModelImporterMaterialImportMode.None;
                acc.importTangents = ModelImporterTangents.None; acc.importBlendShapes = false; acc.importCameras = false; acc.importLights = false;
                return;
            }
            if (!assetPath.Contains("/_Juego/Modelos/")) return;
            var imp = (ModelImporter)assetImporter;
            // Generic: las animaciones se reproducen tal cual se hicieron en Blender. Con Humanoid, Unity las pasaba
            // a "músculos" y las rehacía sobre su idea del esqueleto: hombros retorcidos y mangas estiradas.
            imp.animationType = ModelImporterAnimationType.Generic;
            // los bailes de la tienda van sin malla: sin esto Unity quita el nodo del esqueleto y los clips no encuentran los huesos
            if (assetPath.EndsWith("_tienda.fbx")) imp.preserveHierarchy = true;
            imp.optimizeGameObjects = false;   // hacen falta los huesos (IK de las manos, chispas de los golpes)
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;   // el material lo pone CreadorEscena
        }

        /// <summary>
        /// Guarda en cada vértice dónde está con el personaje quieto (UV 3) y hacia dónde mira (UV 4), en metros y con los ejes de Unity.
        /// Lo usa el shader de las skins: así los dibujos van cosidos a la ropa y no se mueven al andar ni se rompen en las costuras de la textura.
        /// </summary>
        void OnPostprocessModel(UnityEngine.GameObject g)
        {
            if (!assetPath.Contains("/_Juego/Modelos/")) return;
            foreach (var smr in g.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true))
            {
                var malla = smr.sharedMesh;
                if (!malla) continue;
                var m = g.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix;
                malla.SetUVs(2, malla.vertices.Select(v => m.MultiplyPoint3x4(v)).ToList());
                malla.SetUVs(3, malla.normals.Select(v => m.MultiplyVector(v).normalized).ToList());
            }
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
