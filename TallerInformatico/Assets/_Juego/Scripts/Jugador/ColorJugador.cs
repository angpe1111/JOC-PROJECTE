using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Color de cada jugador, para saber quién es quién (sobre todo con la cámara desde arriba):
    /// · la ropa del personaje cambia al color elegido (shader Taller/ColorJugador);
    /// · un borde de luz de ese color alrededor del personaje;
    /// · un aro de ese color en el suelo, debajo de los pies;
    /// · su nombre (en red) y su punto en el minimapa, del mismo color.
    /// Jugando solo se usa el color guardado en las opciones; en red lo manda cada jugador (JugadorRed.color).
    /// </summary>
    [RequireComponent(typeof(Jugador))]
    public class ColorJugador : MonoBehaviour
    {
        public static readonly Color[] Colores =
        {
            new Color(0.95f, 0.35f, 0.25f),   // rojo
            new Color(0.25f, 0.55f, 1f),      // azul
            new Color(0.3f, 0.85f, 0.35f),    // verde
            new Color(1f, 0.8f, 0.15f),       // amarillo
            new Color(0.7f, 0.4f, 0.95f),     // morado
            new Color(1f, 0.55f, 0.1f),       // naranja
            new Color(0.2f, 0.9f, 0.9f),      // turquesa
            new Color(1f, 0.45f, 0.75f),      // rosa
        };
        public static readonly string[] Nombres = { "Rojo", "Azul", "Verde", "Amarillo", "Morado", "Naranja", "Turquesa", "Rosa" };

        /// <summary>Color de este jugador (índice en <see cref="Colores"/>).</summary>
        public int Indice { get; private set; } = -1;
        public Color Color => Colores[Mathf.Clamp(Indice, 0, Colores.Length - 1)];

        static Shader shader;
        readonly List<Material> propios = new List<Material>();
        Transform aro;

        void Start()
        {
            // en red lo pone JugadorRed cuando sabe el color del dueño
            if (GetComponent<JugadorRed>()) return;
            var j = GetComponent<Jugador>();
            int c = Opciones.ColorJugador;
            if (j && j.numeroLocal == 1) c = (c + 1) % Colores.Length;   // el 2.º del mismo PC, otro color
            Poner(c);
        }

        /// <summary>Pone el color (si no cambia, no hace nada).</summary>
        public void Poner(int i)
        {
            i = ((i % Colores.Length) + Colores.Length) % Colores.Length;
            if (i == Indice) return;
            Indice = i;
            if (propios.Count == 0) PrepararMateriales();
            foreach (var m in propios) if (m) m.SetColor("_ColorJugador", Color);
            PonerAro();
        }

        /// <summary>Cambia los materiales de todos los modelos (Poxe, Albert...) por el shader de color, una vez.</summary>
        void PrepararMateriales()
        {
            if (!shader) shader = Shader.Find("Taller/ColorJugador");
            if (!shader) { Debug.LogWarning("[ColorJugador] No encuentro el shader Taller/ColorJugador"); return; }
            var mj = GetComponent<ModelosJugador>();
            if (mj == null || mj.modelos == null) return;
            foreach (var modelo in mj.modelos)
            {
                if (!modelo) continue;
                bool porPrendas = modelo.name.Contains("Poxe") || modelo.name.Contains("Lisboa");
                foreach (var r in modelo.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    var mats = r.sharedMaterials;
                    for (int k = 0; k < mats.Length; k++)
                    {
                        var viejo = mats[k];
                        if (!viejo) continue;
                        // (el 2.º jugador del mismo PC es una copia del 1.º: ya trae materiales de color, se duplican)
                        if (viejo.shader == shader) { var copia = new Material(viejo); propios.Add(copia); mats[k] = copia; continue; }
                        var m = new Material(shader) { name = viejo.name + " (color jugador)" };
                        if (viejo.HasProperty("_MainTex")) m.SetTexture("_MainTex", viejo.GetTexture("_MainTex"));
                        if (viejo.HasProperty("_Color")) m.SetColor("_Color", viejo.GetColor("_Color"));
                        if (viejo.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", viejo.GetFloat("_Glossiness"));
                        if (porPrendas)
                        {
                            // un material por prenda: se tiñe entera la sudadera de Poxe o las mangas de Lisboa; el resto solo lleva el borde
                            bool mangas = viejo.name.Contains("Mangas"), ropa = mangas || viejo.name.Contains("Sudadera");
                            if (mangas) m.SetColor("_Color", new Color(2f, 2f, 2f));   // son azul marino: aclaradas para que se vea el color
                            m.SetFloat("_Todo", ropa ? 1 : 0);
                            m.SetFloat("_Fuerza", ropa ? 1 : 0);
                        }
                        else
                        {
                            // Albert: una sola textura; se cambia la camiseta verde oliva (tono ~0,19)
                            m.SetFloat("_Todo", 0);
                            m.SetFloat("_TonoClave", 0.19f);
                            m.SetFloat("_Rango", 0.07f);
                        }
                        propios.Add(m);
                        mats[k] = m;
                    }
                    r.sharedMaterials = mats;
                }
            }
        }

        /// <summary>Aro de color en el suelo, debajo del jugador (se ve bien desde la cámara de arriba).</summary>
        void PonerAro()
        {
            if (!aro) aro = transform.Find("Aro del jugador");   // la copia del 2.º jugador ya lo trae
            if (!aro)
            {
                aro = new GameObject("Aro del jugador").transform;
                aro.SetParent(transform, false);
                aro.localPosition = new Vector3(0, 0.02f, 0);
                // un aro hecho con 12 trocitos (no hay malla de anillo entre las primitivas)
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI * 2f / 12f;
                    var t = Paleta.Forma(PrimitiveType.Cube, aro, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.55f, new Vector3(0.27f, 0.015f, 0.07f), Color.white).transform;
                    t.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg + 90f, 0);
                    var r = t.GetComponent<Renderer>();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }
            var mat = Paleta.Luz(Color, 1.6f);
            foreach (var r in aro.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
        }

        void OnDestroy() { foreach (var m in propios) if (m) Destroy(m); }

        /// <summary>Color de un jugador cualquiera (blanco si no tiene).</summary>
        public static Color De(Jugador j)
        {
            var c = j ? j.GetComponent<ColorJugador>() : null;
            return c && c.Indice >= 0 ? c.Color : Color.white;
        }
    }
}
