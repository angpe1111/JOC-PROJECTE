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
            var mj = GetComponent<ModelosJugador>();
            if (mj && mj.modelos != null) foreach (var a in mj.modelos) Vestir(a);
            foreach (var m in propios) if (m) m.SetColor("_ColorJugador", Color);
            GetComponent<Vestidor>()?.Vestir();   // los materiales pueden ser nuevos
            PonerAro();
        }

        readonly HashSet<Animator> vestidos = new HashSet<Animator>();
        /// <summary>Prepara un modelo recién puesto para llevar el color de este jugador (una vez por modelo).</summary>
        public void Vestir(Animator modelo)
        {
            if (!modelo || Indice < 0 || !vestidos.Add(modelo)) return;
            int desde = propios.Count;
            PrepararMateriales(modelo.gameObject, propios);
            for (int i = desde; i < propios.Count; i++) propios[i].SetColor("_ColorJugador", Color);
        }

        /// <summary>Cambia los materiales de un modelo por el shader de color y los apunta en la lista.</summary>
        public static void PrepararMateriales(GameObject modelo, List<Material> lista)
        {
            if (!shader) shader = Shader.Find("Taller/ColorJugador");
            if (!shader) { Debug.LogWarning("[ColorJugador] No encuentro el shader Taller/ColorJugador"); return; }
            bool albertAntiguo = modelo.name.Contains("Albert") && !modelo.name.Contains("Albert2");
            foreach (var r in modelo.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials;
                for (int k = 0; k < mats.Length; k++)
                {
                    var viejo = mats[k];
                    if (!viejo) continue;
                    // (el 2.º jugador del mismo PC es una copia del 1.º: ya trae materiales de color, se duplican)
                    if (viejo.shader == shader || Vestidor.EsDeSkin(viejo)) { var copia = new Material(viejo); lista.Add(copia); mats[k] = copia; continue; }
                    var m = new Material(shader) { name = viejo.name + " (color jugador)" };
                    if (viejo.HasProperty("_MainTex")) m.SetTexture("_MainTex", viejo.GetTexture("_MainTex"));
                    if (viejo.HasProperty("_Color")) m.SetColor("_Color", viejo.GetColor("_Color"));
                    if (viejo.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", viejo.GetFloat("_Glossiness"));
                    if (albertAntiguo)
                    {
                        // una sola textura: se cambia la camiseta verde oliva (tono ~0,19)
                        m.SetFloat("_Todo", 0); m.SetFloat("_TonoClave", 0.19f); m.SetFloat("_Rango", 0.07f);
                    }
                    else
                    {
                        // un material por prenda. Las mangas de Artem y la sudadera antigua se tiñen enteras; las demás prendas de arriba solo
                        // toman el tono, para que cada uno siga llevando su ropa. El resto del cuerpo solo lleva el borde de luz
                        bool mangas = viejo.name.Contains("Mangas"), entera = mangas || viejo.name.Contains("Sudadera");
                        bool arriba = viejo.name.Contains("Camiseta") && !viejo.name.Contains("Lisboa");
                        if (mangas) m.SetColor("_Color", new Color(2f, 2f, 2f));   // son azul marino: aclaradas para que se vea el color
                        m.SetFloat("_Todo", entera || arriba ? 1 : 0);
                        m.SetFloat("_Fuerza", entera ? 1 : arriba ? 0.45f : 0);
                    }
                    lista.Add(m);
                    mats[k] = m;
                }
                r.sharedMaterials = mats;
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
