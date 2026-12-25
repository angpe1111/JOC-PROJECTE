using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// El maniquí de la tienda: tu personaje con lo que estás mirando puesto, lejos de la sala y con su propia cámara.
    /// Solo funciona mientras el menú lo pide.
    /// </summary>
    public class Probador : MonoBehaviour
    {
        static Probador yo;
        static readonly Vector3 Lugar = new Vector3(400, 0, 440);

        GameObject modelo;
        Animator anim;
        ParticleSystem estela;
        Camera cam;
        RenderTexture rt;
        readonly List<GameObject> piezas = new List<GameObject>();
        readonly List<Material> materiales = new List<Material>();
        int personaje = -1, estelaPuesta, baile;
        ulong vestido = ulong.MaxValue;
        Aspecto quiere;
        Cosmeticos.Tipo tipo;
        float pedidoHasta, giro, arrastre, fiestaHasta, cerca;
        bool activo = true;

        /// <summary>Tu personaje con ese aspecto (y bailando, si baile > 0). Se pide en cada fotograma.</summary>
        public static Texture Vista(Aspecto a, int baile, Cosmeticos.Tipo tipo)
        {
            if (!yo) Crear();
            if (yo.tipo != tipo) { yo.tipo = tipo; yo.arrastre = 0; }
            yo.quiere = a; yo.baile = baile;
            yo.pedidoHasta = Time.unscaledTime + 0.25f;
            yo.Activar(true);
            return yo.rt;
        }
        /// <summary>El baile que está enseñando ahora, para ponerle su música (falso si no se está viendo o no baila).</summary>
        public static bool Bailando(out int n, out Animator a)
        {
            n = 0; a = null;
            if (!yo || !yo.anim || Time.unscaledTime > yo.pedidoHasta) return false;
            n = yo.anim.GetInteger("Baile"); a = yo.anim;
            return n > 0;
        }
        /// <summary>Gira el maniquí (arrastrando con el ratón).</summary>
        public static void Girar(float grados) { if (yo) yo.arrastre += grados; }
        /// <summary>Al comprar, lo celebra un momento.</summary>
        public static void Fiesta() { if (yo) yo.fiestaHasta = Time.unscaledTime + 1.9f; }

        static void Crear()
        {
            yo = new GameObject("Probador de la tienda").AddComponent<Probador>();
            yo.transform.position = Lugar;
            yo.rt = new RenderTexture(760, 860, 24, RenderTextureFormat.ARGB32) { name = "Probador", antiAliasing = 4 };
            yo.cam = new GameObject("Cámara").AddComponent<Camera>();
            yo.cam.transform.SetParent(yo.transform, false);
            yo.cam.fieldOfView = 32; yo.cam.nearClipPlane = 0.1f; yo.cam.farClipPlane = 12f;
            yo.cam.clearFlags = CameraClearFlags.SolidColor; yo.cam.backgroundColor = new Color(0.10f, 0.23f, 0.30f, 0f);   // sin fondo: lo pone la página
            yo.cam.targetTexture = yo.rt;
            foreach (var (sitio, fuerza, color) in new[] { (new Vector3(1.3f, 2.1f, 2.2f), 1.5f, new Color(1f, 0.95f, 0.88f)), (new Vector3(-1.8f, 1.4f, -1.4f), 0.9f, new Color(0.65f, 0.82f, 1f)) })
            {
                var luz = new GameObject("Luz").AddComponent<Light>();
                luz.transform.SetParent(yo.transform, false); luz.transform.localPosition = sitio;
                luz.type = LightType.Point; luz.range = 7; luz.intensity = fuerza; luz.color = color;
            }
        }

        void Activar(bool si)
        {
            if (activo == si) return;
            activo = si;
            foreach (Transform h in transform) h.gameObject.SetActive(si);
        }

        void Poner(int i)
        {
            personaje = i;
            if (modelo) Destroy(modelo);
            foreach (var m in materiales) if (m) Destroy(m);
            materiales.Clear(); piezas.Clear(); estela = null; estelaPuesta = 0; vestido = ulong.MaxValue;
            var prefab = Personajes.Modelo(i);
            if (!prefab) return;
            modelo = Instantiate(prefab, transform);
            modelo.name = "Maniquí"; modelo.transform.localPosition = Vector3.zero; modelo.SetActive(true);
            ColorJugador.PrepararMateriales(modelo, materiales);
            foreach (var c in modelo.GetComponentsInChildren<CuerpoJugador>(true)) c.enabled = false;
            foreach (var r in modelo.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            anim = modelo.GetComponent<Animator>();
            if (anim) anim.updateMode = AnimatorUpdateMode.UnscaledTime;   // también en pausa
        }

        void Update()
        {
            if (Time.unscaledTime > pedidoHasta) { Activar(false); return; }
            if (personaje != Opciones.Personaje) Poner(Opciones.Personaje);
            if (!modelo) return;
            if (vestido != quiere.Paquete)
            {
                vestido = quiere.Paquete;
                Vestidor.Vestir(modelo, quiere, piezas);
                if (estelaPuesta != quiere.estela)
                {
                    if (estela) Destroy(estela.gameObject);
                    estelaPuesta = quiere.estela;
                    estela = Estelas.Crear(modelo.transform, estelaPuesta, true);
                    if (estela) foreach (var ps in estela.GetComponentsInChildren<ParticleSystem>()) { var m = ps.main; m.useUnscaledTime = true; }
                }
            }
            var color = ColorJugador.Colores[Mathf.Clamp(Opciones.ColorJugador, 0, ColorJugador.Colores.Length - 1)];
            foreach (var m in materiales) if (m) m.SetColor("_ColorJugador", color);

            // de frente; de espaldas si lo que se mira va detrás
            float suave = 1 - Mathf.Exp(-6f * Time.unscaledDeltaTime);
            bool detras = tipo == Cosmeticos.Tipo.Espalda || tipo == Cosmeticos.Tipo.Estela;
            giro = Mathf.LerpAngle(giro, detras ? 205f : 0f, suave);
            modelo.transform.localRotation = Quaternion.Euler(0, giro + arrastre + (baile > 0 ? 0 : Mathf.Sin(Time.unscaledTime * 0.7f) * 20f), 0);
            cerca = Mathf.Lerp(cerca, tipo == Cosmeticos.Tipo.Cabeza || tipo == Cosmeticos.Tipo.Cara ? 1 : 0, suave);
            cam.transform.localPosition = Vector3.Lerp(new Vector3(0, 0.98f, 3.75f), new Vector3(0, 1.50f, 1.9f), cerca);
            cam.transform.LookAt(transform.position + Vector3.up * Mathf.Lerp(0.90f, 1.47f, cerca));
            if (anim)
            {
                anim.SetFloat("Velocidad", tipo == Cosmeticos.Tipo.Estela ? 4.6f : 0f);
                anim.SetInteger("Baile", Time.unscaledTime < fiestaHasta ? 8 : baile);
            }
        }

        void OnDestroy()
        {
            foreach (var m in materiales) if (m) Destroy(m);
            if (rt) rt.Release();
            if (yo == this) yo = null;
        }
    }
}
