using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Escaparate del selector de personaje: copias de los modelos andando y girando, lejos de la sala,
    /// cada una con su cámara que pinta en una textura. Solo funciona mientras el menú lo pide.
    /// </summary>
    public class Escaparate : MonoBehaviour
    {
        static Escaparate instancia;
        static readonly Vector3 Lugar = new Vector3(400, 0, 400);

        Transform[] modelos;
        Camera[] camaras;
        RenderTexture[] texturas;
        float pedidoHasta;
        readonly System.Collections.Generic.List<Material> materiales = new System.Collections.Generic.List<Material>();
        System.Collections.Generic.List<GameObject>[] piezas;
        ulong vestido = ulong.MaxValue;

        /// <summary>Textura con el personaje i (la pide el menú en cada fotograma; null si no hay modelos).</summary>
        public static Texture Vista(int i)
        {
            if (!instancia) Crear();
            if (!instancia || instancia.texturas == null || i < 0 || i >= instancia.texturas.Length) return null;
            instancia.pedidoHasta = Time.unscaledTime + 0.25f;
            instancia.Activar(true);
            return instancia.texturas[i];
        }

        static void Crear()
        {
            var raiz = new GameObject("Escaparate de personajes");
            instancia = raiz.AddComponent<Escaparate>();
            int n = Personajes.Cantidad;
            instancia.piezas = new System.Collections.Generic.List<GameObject>[n];
            for (int i = 0; i < n; i++) instancia.piezas[i] = new System.Collections.Generic.List<GameObject>();
            instancia.modelos = new Transform[n]; instancia.camaras = new Camera[n]; instancia.texturas = new RenderTexture[n];
            for (int i = 0; i < n; i++)
            {
                var sitio = Lugar + Vector3.right * (i * 6f);
                var prefab = Personajes.Modelo(i);
                if (!prefab) continue;
                var copia = Instantiate(prefab, sitio, Quaternion.identity, raiz.transform);
                ColorJugador.PrepararMateriales(copia, instancia.materiales);
                copia.name = "Escaparate " + Personajes.Nombres[Personajes.Valido(i)];
                foreach (var c in copia.GetComponentsInChildren<CuerpoJugador>(true)) c.enabled = false;
                copia.SetActive(true);
                foreach (var r in copia.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                instancia.modelos[i] = copia.transform;

                var rt = new RenderTexture(640, 640, 24) { name = "Escaparate " + i, antiAliasing = 4 };   // cuadrada, como el hueco de la tarjeta
                var cam = new GameObject("Cámara").AddComponent<Camera>();
                cam.transform.SetParent(raiz.transform, false);
                // lo bastante lejos para que entre entero (de los pies al pelo, con un poco de aire)
                cam.transform.position = sitio + new Vector3(0, 0.95f, 3.6f);
                cam.transform.LookAt(sitio + Vector3.up * 0.9f);
                cam.fieldOfView = 34; cam.nearClipPlane = 0.1f; cam.farClipPlane = 10f;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.10f, 0.23f, 0.30f);
                cam.targetTexture = rt; cam.enabled = false;
                instancia.camaras[i] = cam; instancia.texturas[i] = rt;

                var luz = new GameObject("Luz").AddComponent<Light>();
                luz.transform.SetParent(raiz.transform, false);
                luz.type = LightType.Point; luz.range = 6; luz.intensity = 1.6f; luz.color = new Color(1f, 0.95f, 0.88f);
                luz.transform.position = sitio + new Vector3(1.2f, 2.0f, 2.0f);
            }
            instancia.Activar(false);
        }

        bool activo = true;
        void Activar(bool si)
        {
            if (activo == si) return;
            activo = si;
            foreach (var c in camaras) if (c) c.enabled = si;
            foreach (var m in modelos) if (m) m.gameObject.SetActive(si);
        }

        void Update()
        {
            if (Time.unscaledTime > pedidoHasta) { Activar(false); return; }
            var puesto = Cosmeticos.Puesto;
            if (puesto.Paquete != vestido)
            {
                vestido = puesto.Paquete;
                for (int i = 0; i < modelos.Length; i++) if (modelos[i]) Vestidor.Vestir(modelos[i].gameObject, puesto, piezas[i]);
            }
            var color = ColorJugador.Colores[Mathf.Clamp(Opciones.ColorJugador, 0, ColorJugador.Colores.Length - 1)];
            foreach (var m in materiales) m.SetColor("_ColorJugador", color);   // con el color elegido puesto
            for (int i = 0; i < modelos.Length; i++)
            {
                if (!modelos[i]) continue;
                // de frente a la cámara, girando un poco a un lado y a otro (antes daba la vuelta entera y salía de espaldas)
                modelos[i].rotation = Quaternion.Euler(0, Mathf.Sin(Time.unscaledTime * 0.7f + i * 1.3f) * 32f, 0);
                var a = modelos[i].GetComponent<Animator>();
                if (a) { a.updateMode = AnimatorUpdateMode.UnscaledTime; a.SetFloat("Velocidad", 4.6f); }   // andando (también en pausa)
            }
        }

        void OnDestroy()
        {
            foreach (var m in materiales) if (m) Destroy(m);
            if (texturas != null) foreach (var t in texturas) if (t) t.Release();
            if (instancia == this) instancia = null;
        }
    }
}
