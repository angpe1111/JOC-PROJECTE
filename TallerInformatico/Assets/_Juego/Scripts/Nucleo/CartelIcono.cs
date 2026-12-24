using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Cartel redondo sin letras, encima de un equipo, una mesa o una caja. En el centro, la foto de lo que hace falta
    /// (o un dibujo); alrededor, un aro que se vacía con el tiempo que queda, se llena al trabajar o cuenta las piezas.
    /// Puede enseñar varios seguidos: lo que falta para montar un rack, o "esto -> esto otro" en las máquinas.
    /// </summary>
    public class CartelIcono : MonoBehaviour
    {
        /// <summary>Lo que se ve en un disco.</summary>
        public struct Ficha
        {
            public ObjetoDef pieza;      // foto de la pieza...
            public string icono;         // ...o un dibujo de Resources/UI
            public Color tinte, aro;
            public float relleno;        // aro: cuánto está lleno (0 a 1)...
            public int trozos;           // ...y en cuántos trozos va (0 = de una pieza)
            public bool apagada;         // no queda
            public string aviso; public Color colorAviso;   // disco pequeño de arriba: dos personas, escalera, llama...
        }

        public static Ficha Foto(ObjetoDef d, Color aro, float relleno = 1f, int trozos = 0) =>
            new Ficha { pieza = d, aro = aro, relleno = relleno, trozos = trozos, tinte = Color.white };
        public static Ficha Dibujo(string icono, Color aro, float relleno = 1f, Color? tinte = null) =>
            new Ficha { icono = icono, aro = aro, relleno = relleno, tinte = tinte ?? Tema.Tinta };

        class Disco
        {
            public GameObject go; public MeshRenderer cara, insignia, aviso;
            public Ficha f; public Texture tex; public bool puesto;
        }

        readonly List<Disco> discos = new List<Disco>();
        MeshRenderer flecha;
        Transform cuerpo;
        MirarCamara mirar;
        float lado = 0.6f, escala = 1f;
        bool tapable;

        /// <summary>lado: diámetro en metros. soloCerca: solo se ve con un jugador de este ordenador a menos de 'radio'.</summary>
        public static CartelIcono Crear(Transform padre, Vector3 pos, float lado = 0.6f, bool soloCerca = false, float radio = 3.5f)
        {
            var go = new GameObject("Cartel");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            var c = go.AddComponent<CartelIcono>();
            c.lado = lado; c.tapable = soloCerca;
            c.cuerpo = new GameObject("Cuerpo").transform;
            c.cuerpo.SetParent(go.transform, false);
            c.mirar = go.AddComponent<MirarCamara>();
            c.mirar.soloCerca = soloCerca; c.mirar.radioCerca = radio;
            if (soloCerca) c.mirar.distanciaVisible = 7f;
            return c;
        }

        public void Mostrar(bool si) { if (gameObject.activeSelf != si) gameObject.SetActive(si); }

        /// <summary>Tamaño (para que crezca o lata) sin pisar el que pone MirarCamara.</summary>
        public float Escala
        {
            get => escala;
            set { if (Mathf.Abs(value - escala) < 0.004f) return; escala = value; cuerpo.localScale = Vector3.one * value; }
        }

        /// <summary>Con true, desde arriba solo se ve al acercarse; con false, siempre.</summary>
        public bool SoloCerca
        {
            get => mirar.soloCerca;
            set { if (mirar.soloCerca == value) return; mirar.soloCerca = value; mirar.distanciaVisible = value ? 7f : 16f; Tapable(value); }
        }

        void Tapable(bool si)
        {
            tapable = si;
            foreach (var d in discos) foreach (var r in new[] { d.cara, d.insignia, d.aviso }) if (r) r.sharedMaterial = Mat(si);
            if (flecha) flecha.sharedMaterial = Mat(si);
        }

        // ------------------------------------------------------------------ lo que enseña
        static readonly List<Ficha> una = new List<Ficha>(2);
        public void Poner(Ficha f) { una.Clear(); una.Add(f); Poner(una); }
        /// <summary>Dos discos con una flecha en medio: de lo primero sale lo segundo.</summary>
        public void Poner(Ficha de, Ficha a) { una.Clear(); una.Add(de); una.Add(a); Poner(una, true); }

        public void Poner(List<Ficha> fichas, bool conFlecha = false)
        {
            float paso = lado * (conFlecha ? 1.5f : 1.04f);
            while (discos.Count < fichas.Count) discos.Add(Nuevo());
            for (int i = 0; i < discos.Count; i++)
            {
                var d = discos[i];
                bool ver = i < fichas.Count;
                if (d.go.activeSelf != ver) d.go.SetActive(ver);
                if (!ver) continue;
                var p = new Vector3((i - (fichas.Count - 1) / 2f) * paso, 0, 0);
                if (d.go.transform.localPosition != p) d.go.transform.localPosition = p;
                Pintar(d, fichas[i]);
            }
            if (conFlecha && !flecha)
            {
                flecha = Cuadro(cuerpo, "Flecha", Vector3.zero, lado * 0.34f, 3);
                Aplicar(flecha, Tema.Dibujo("flecha"), Tema.Acento, Tema.Fondo, Tema.Acento, 1, 0, false, 0.62f);
            }
            if (flecha && flecha.gameObject.activeSelf != conFlecha) flecha.gameObject.SetActive(conFlecha);
        }

        Disco Nuevo()
        {
            var d = new Disco { go = new GameObject("Disco") };
            d.go.transform.SetParent(cuerpo, false);
            d.cara = Cuadro(d.go.transform, "Cara", Vector3.zero, lado, 2);
            return d;
        }

        void Pintar(Disco d, Ficha f)
        {
            Texture tex = f.pieza ? FotosPiezas.De(f.pieza) : Tema.Dibujo(f.icono);
            if (d.puesto && d.tex == tex && Igual(d.f, f)) return;
            d.puesto = true; d.tex = tex; d.f = f;
            bool foto = f.pieza && tex;
            var tinte = f.apagada ? new Color(0.3f, 0.32f, 0.34f) : foto ? Color.white : f.pieza ? f.pieza.color : f.tinte;
            // mientras se hace la foto (una por fotograma), una caja del color de la pieza
            Aplicar(d.cara, tex ? tex : Tema.Dibujo("caja"), f.aro, Tema.Fondo, tinte, f.relleno, f.trozos, foto, foto ? 0.66f : 0.5f);

            // las que comparten forma se distinguen por su insignia: el USB grabado, el SSD con sistema, lo que está roto
            var (ins, col) = Tema.InsigniaDe(f.pieza);
            Pequeno(ref d.insignia, d.go.transform, ins, col, new Vector3(0.35f, -0.35f, 0));
            Pequeno(ref d.aviso, d.go.transform, f.aviso, f.colorAviso, new Vector3(0.37f, 0.37f, 0));
        }

        void Pequeno(ref MeshRenderer r, Transform padre, string icono, Color c, Vector3 donde)
        {
            bool ver = icono != null;
            if (!r) { if (!ver) return; r = Cuadro(padre, "Insignia", donde * lado, lado * 0.46f, 4); }
            if (r.gameObject.activeSelf != ver) r.gameObject.SetActive(ver);
            if (ver) Aplicar(r, Tema.Dibujo(icono), Tema.Fondo, c, Tema.Fondo, 1, 0, false, 0.56f);
        }

        static bool Igual(Ficha a, Ficha b) => a.pieza == b.pieza && a.icono == b.icono && a.trozos == b.trozos && a.apagada == b.apagada && a.aviso == b.aviso
            && Mathf.Abs(a.relleno - b.relleno) < 0.002f && a.aro == b.aro && a.tinte == b.tinte && a.colorAviso == b.colorAviso;

        // ------------------------------------------------------------------ cuadros
        static Mesh malla;
        static readonly Material[] mats = new Material[2];
        static MaterialPropertyBlock datos;
        static readonly int idTex = Shader.PropertyToID("_MainTex"), idAro = Shader.PropertyToID("_Aro"), idFondo = Shader.PropertyToID("_Fondo"),
                            idTinte = Shader.PropertyToID("_Tinte"), idDatos = Shader.PropertyToID("_Datos");

        /// <summary>0: se ve a través de todo (averías). 1: lo tapan las paredes y los muebles (rótulos de las mesas).</summary>
        static Material Mat(bool tapable)
        {
            int i = tapable ? 1 : 0;
            if (mats[i]) return mats[i];
            var sh = Resources.Load<Shader>("Shaders/CartelIcono");
            mats[i] = new Material(sh ? sh : Shader.Find("Sprites/Default")) { name = "Cartel " + i, hideFlags = HideFlags.DontSave };
            mats[i].SetFloat("_ZTest", Prueba(tapable));
            return mats[i];
        }

        static bool desdeArriba;
        static float Prueba(bool tapable) => (float)(tapable && !desdeArriba ? UnityEngine.Rendering.CompareFunction.LessEqual : UnityEngine.Rendering.CompareFunction.Always);

        /// <summary>Desde arriba no los tapa nada (la pared de delante los cortaba por la mitad); en primera persona, sí.</summary>
        public static void Vista(bool cenital)
        {
            if (desdeArriba == cenital) return;
            desdeArriba = cenital;
            if (mats[1]) mats[1].SetFloat("_ZTest", Prueba(true));
        }

        MeshRenderer Cuadro(Transform padre, string nombre, Vector3 pos, float tam, int orden)
        {
            if (!malla)
                malla = new Mesh
                {
                    name = "Cartel", hideFlags = HideFlags.DontSave,
                    vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
                    uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 },
                    bounds = new Bounds(Vector3.zero, Vector3.one),
                };
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos; go.transform.localScale = Vector3.one * tam;
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mat(tapable); r.sortingOrder = orden;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            if (mirar) mirar.Refrescar();
            return r;
        }

        static void Aplicar(MeshRenderer r, Texture tex, Color aro, Color fondo, Color tinte, float relleno, int trozos, bool foto, float tam)
        {
            if (datos == null) datos = new MaterialPropertyBlock();
            datos.Clear();
            if (tex) datos.SetTexture(idTex, tex);
            datos.SetColor(idAro, aro); datos.SetColor(idFondo, fondo); datos.SetColor(idTinte, tinte);
            datos.SetVector(idDatos, new Vector4(Mathf.Clamp01(relleno), trozos, foto ? 1 : 0, tam));
            r.SetPropertyBlock(datos);
        }

        /// <summary>¿Es parte de un cartel? (las fotos, las medidas y lo que oculta racks no los tienen en cuenta)</summary>
        public static bool Es(Component c) => c && c.GetComponentInParent<CartelIcono>(true);
    }
}
