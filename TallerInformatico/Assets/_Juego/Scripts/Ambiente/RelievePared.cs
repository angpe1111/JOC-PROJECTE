using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Pone el relieve de las paredes al empezar (Resources/ModelosEscenario/Paredes_Relieve, de Arte/scripts/relieve_paredes.py):
    /// zócalo, paneles, pilares, bandejas de cables, tableros de herramientas... Solo es adorno: no tiene colisiones ni
    /// hace falta tocar la escena.
    /// </summary>
    public static class RelievePared
    {
        static Material pintura, luz;

        public static GameObject Poner(Transform padre)
        {
            var modelo = Resources.Load<GameObject>("ModelosEscenario/Paredes_Relieve");
            var sh = Resources.Load<Shader>("Shaders/MolduraPared");
            if (!modelo || !sh) return null;
            if (!pintura) pintura = new Material(sh) { name = "Relieve pared" };
            if (!luz) { luz = new Material(sh) { name = "Relieve pared (luz)" }; luz.SetFloat("_Emite", 0.9f); }
            var raiz = new GameObject("Relieve de las paredes");
            raiz.transform.SetParent(padre, false);
            raiz.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Object.Instantiate(modelo, raiz.transform, false);   // conserva el giro con el que Unity importa el FBX
            foreach (var r in raiz.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = r.name.StartsWith("Luz") ? luz : pintura;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // la sombra ya la da la pared
            }
            return raiz;
        }
    }
}
