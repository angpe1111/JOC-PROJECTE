#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TallerInformatico.Editor
{
    /// <summary>Añade al Input Manager los ejes de la palanca izquierda de dos mandos ("Mando1 X", "Mando1 Y", "Mando2 X", "Mando2 Y").</summary>
    [InitializeOnLoad]
    public static class EjesMando
    {
        static EjesMando() { EditorApplication.delayCall += Asegurar; }

        public static void Asegurar()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var ejes = so.FindProperty("m_Axes");
            bool cambiado = false;
            for (int mando = 1; mando <= 2; mando++)
                for (int eje = 0; eje < 2; eje++)
                {
                    string nombre = $"Mando{mando} {(eje == 0 ? "X" : "Y")}";
                    bool existe = false;
                    for (int i = 0; i < ejes.arraySize; i++)
                        if (ejes.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name").stringValue == nombre) { existe = true; break; }
                    if (existe) continue;
                    ejes.arraySize++;
                    var e = ejes.GetArrayElementAtIndex(ejes.arraySize - 1);
                    e.FindPropertyRelative("m_Name").stringValue = nombre;
                    e.FindPropertyRelative("descriptiveName").stringValue = "";
                    e.FindPropertyRelative("descriptiveNegativeName").stringValue = "";
                    e.FindPropertyRelative("negativeButton").stringValue = "";
                    e.FindPropertyRelative("positiveButton").stringValue = "";
                    e.FindPropertyRelative("altNegativeButton").stringValue = "";
                    e.FindPropertyRelative("altPositiveButton").stringValue = "";
                    e.FindPropertyRelative("gravity").floatValue = 0;
                    e.FindPropertyRelative("dead").floatValue = 0.2f;
                    e.FindPropertyRelative("sensitivity").floatValue = 1;
                    e.FindPropertyRelative("snap").boolValue = false;
                    e.FindPropertyRelative("invert").boolValue = false;
                    e.FindPropertyRelative("type").intValue = 2;          // eje de mando
                    e.FindPropertyRelative("axis").intValue = eje;        // 0 = X, 1 = Y
                    e.FindPropertyRelative("joyNum").intValue = mando;    // mando 1 o 2
                    cambiado = true;
                }
            if (cambiado) { so.ApplyModifiedProperties(); Debug.Log("[Taller] Ejes de mando añadidos al Input Manager"); }
        }
    }
}
#endif
