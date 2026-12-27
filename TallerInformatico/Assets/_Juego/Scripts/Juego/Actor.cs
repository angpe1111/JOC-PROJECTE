using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// Una postura: manos y pies en metros respecto al suelo del personaje (x a la derecha, y arriba, z delante; w es cuánto manda la postura
    /// sobre la animación), el cuerpo desplazado e inclinado, y la espalda y la cabeza en grados.
    /// </summary>
    public struct Postura
    {
        public float x, y, z, cuerpoX, cuerpoZ, pecho, giro, ladea, cabX, cabY, cabZ; public Vector4 mi, md, pi, pd; public Vector3 ci, cd;
        static Vector4 V(Vector4 a, Vector4 b, float k) { if (a.w <= 0) a = new Vector4(b.x, b.y, b.z, 0); if (b.w <= 0) b = new Vector4(a.x, a.y, a.z, 0); return Vector4.LerpUnclamped(a, b, k); }
        public static Postura Entre(Postura a, Postura b, float k)
        {
            float M(float p, float q) => Mathf.LerpUnclamped(p, q, k);
            return new Postura { x = M(a.x, b.x), y = M(a.y, b.y), z = M(a.z, b.z), cuerpoX = M(a.cuerpoX, b.cuerpoX), cuerpoZ = M(a.cuerpoZ, b.cuerpoZ), pecho = M(a.pecho, b.pecho), giro = M(a.giro, b.giro), ladea = M(a.ladea, b.ladea), cabX = M(a.cabX, b.cabX), cabY = M(a.cabY, b.cabY), cabZ = M(a.cabZ, b.cabZ),
                mi = V(a.mi, b.mi, k), md = V(a.md, b.md, k), pi = V(a.pi, b.pi, k), pd = V(a.pd, b.pd, k), ci = Vector3.LerpUnclamped(a.ci, b.ci, k), cd = Vector3.LerpUnclamped(a.cd, b.cd, k) };
        }
        /// <summary>Pies plantados: separación, uno adelantado y cuánto se agacha.</summary>
        public static Postura Planta(float ancho = 0.12f, float delante = 0, float baja = 0) => new Postura { y = -baja, pi = new Vector4(-ancho, 0, delante, 1), pd = new Vector4(ancho, 0, -delante, 1) };
        public static Vector4 W(float x, float y, float z, float w = 1) => new Vector4(x, y, z, w);
    }

    /// <summary>
    /// Uno de los personajes de siempre, suelto por ahí: los clientes de la calle, los del centro de datos y los de la intro del reparto.
    /// Hace las animaciones que ya tiene y, si hace falta, se le lleva de manos y pies a una postura (en LateUpdate, después de animarse).
    /// </summary>
    public class Actor
    {
        public readonly GameObject go; public readonly Transform t; public readonly Animator a; public readonly int quien;
        public readonly Transform cabeza, pecho; public readonly Transform[] brazoIzq, brazoDer, piernaIzq, piernaDer; public Transform ManoIzq => brazoIzq[2]; public Transform ManoDer => brazoDer[2];
        readonly Transform[] huesos; readonly Quaternion[] pose, puesta; readonly List<Material> materiales = new List<Material>();
        readonly Vector3 pieI, pieD, cadera; readonly Quaternion qPieI, qPieD; string gesto;

        public float AltoCadera => cadera.y;
        /// <summary>Gira las manos sobre el antebrazo: con 125 quedan con la palma hacia arriba. Va después de Poner.</summary>
        public void Palmas(float grados)
        {
            for (int i = 0; i < 2; i++) { var b = i == 0 ? brazoIzq : brazoDer; float g = (i == 0 ? 0.5f : -0.5f) * grados; var e = (b[2].position - b[1].position).normalized; b[1].rotation = Quaternion.AngleAxis(g, e) * b[1].rotation; b[2].rotation = Quaternion.AngleAxis(g, e) * b[2].rotation; }
        }
        /// <summary>Para llevar de manos y pies a uno que ya está puesto (quien va al volante).</summary>
        public Actor(Animator existente) : this(-1, null, UnityEngine.Color.white, true, existente) { }
        public Actor(int personaje, Transform padre, Color color, bool deCerca = false, Animator existente = null)
        {
            quien = personaje; if (existente) { a = existente; go = a.gameObject; t = a.transform; }
            else
            {
            go = Object.Instantiate(Personajes.Modelo(personaje), padre, false); go.name = Personajes.Nombres[Personajes.Valido(personaje)] + " (suelto)"; t = go.transform; t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; a = go.GetComponent<Animator>();
            foreach (var c in go.GetComponentsInChildren<CuerpoJugador>(true)) Object.DestroyImmediate(c);
            ColorJugador.PrepararMateriales(go, materiales); foreach (var m in materiales) m.SetColor("_ColorJugador", color);
            var flojo = new MaterialPropertyBlock(); flojo.SetFloat("_Borde", 0.16f); foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.On; r.SetPropertyBlock(flojo); if (deCerca && r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true; }
            a.applyRootMotion = false; a.cullingMode = deCerca ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullUpdateTransforms; a.Rebind();
            }
            var todos = go.GetComponentsInChildren<Transform>(true); Transform H(string n) => todos.FirstOrDefault(x => x.name == n || x.name.EndsWith(":" + n));
            cabeza = H("Head"); pecho = H("Spine2") ?? H("Spine1") ?? H("Spine"); brazoIzq = new[] { H("LeftArm"), H("LeftForeArm"), H("LeftHand") }; brazoDer = new[] { H("RightArm"), H("RightForeArm"), H("RightHand") }; piernaIzq = new[] { H("LeftUpLeg"), H("LeftLeg"), H("LeftFoot") }; piernaDer = new[] { H("RightUpLeg"), H("RightLeg"), H("RightFoot") };
            huesos = new[] { pecho, cabeza }.Concat(brazoIzq).Concat(brazoDer).Concat(piernaIzq).Concat(piernaDer).Where(x => x).ToArray();
            // el cuerpo en reposo, para llevar los pies y la cadera
            a.Play("Moverse", 0, 0); a.SetFloat("Velocidad", 0); a.Update(0.01f); Vector3 L(Transform x) => x ? Quaternion.Inverse(t.rotation) * (x.position - t.position) : Vector3.zero;
            pieI = L(piernaIzq[2]); pieD = L(piernaDer[2]); cadera = (L(piernaIzq[0]) + L(piernaDer[0])) / 2; if (piernaIzq[2] && piernaDer[2]) { qPieI = Quaternion.Inverse(t.rotation) * piernaIzq[2].rotation; qPieD = Quaternion.Inverse(t.rotation) * piernaDer[2].rotation; }
            pose = huesos.Select(x => x.localRotation).ToArray(); puesta = huesos.Select(x => new Quaternion(9, 9, 9, 9)).ToArray();
        }
        public void Vestir(Color c) { foreach (var m in materiales) m.SetColor("_ColorJugador", c); }
        public void Quitar() { foreach (var m in materiales) Object.Destroy(m); materiales.Clear(); if (go) Object.Destroy(go); }
        public bool Visible { get => go && go.activeSelf; set { if (go && go.activeSelf != value) { go.SetActive(value); gesto = null; } } }

        /// <summary>Pasa a una animación. Repetirla no la reinicia.</summary>
        public void Gesto(string estado, float mezcla = 0.2f, float desde = 0) { if (gesto == estado || !a || !a.isActiveAndEnabled) return; int h = Animator.StringToHash(estado); if (!a.HasState(0, h)) return; gesto = estado; a.CrossFadeInFixedTime(h, mezcla, 0, desde); }
        /// <summary>De pie, andando (0,5) o corriendo (1), con algo en los brazos o sin nada.</summary>
        public void Anda(float velocidad, bool llevando = false) { a.SetFloat("Velocidad", velocidad); a.SetBool("Llevando", llevando); Gesto(llevando ? "Moverse llevando" : "Moverse"); }

        // ---------------------------------------------------------------- posturas
        /// <summary>Lo que se suma a la animación no se acumula: antes de sumar se vuelve a la pose de la animación.</summary>
        public void Soltar() { for (int i = 0; i < huesos.Length; i++) { var q = huesos[i].localRotation; if (!q.Equals(puesta[i])) pose[i] = q; else huesos[i].localRotation = pose[i]; } }
        public void Guardar() { for (int i = 0; i < huesos.Length; i++) puesta[i] = huesos[i].localRotation; }
        /// <summary>Coloca el personaje entero: el cuerpo se mueve y los pies se quedan donde se les dice.</summary>
        public void Poner(Vector3 suelo, Quaternion r, Postura p)
        {
            Soltar(); float e = t.lossyScale.y / Mathf.Max(0.001f, t.localScale.y); var cuerpo = r * Quaternion.Euler(p.cuerpoX, 0, p.cuerpoZ); var cad = suelo + r * (cadera + new Vector3(p.x, p.y, p.z)); t.SetPositionAndRotation(cad - cuerpo * cadera, cuerpo);   // gira alrededor de la cadera
            Vector3 dx = cuerpo * Vector3.right, up = cuerpo * Vector3.up, fw = cuerpo * Vector3.forward;
            if (pecho) pecho.rotation = Quaternion.AngleAxis(p.giro, up) * Quaternion.AngleAxis(p.pecho, dx) * Quaternion.AngleAxis(p.ladea, fw) * pecho.rotation; if (cabeza) cabeza.rotation = Quaternion.AngleAxis(p.cabY, up) * Quaternion.AngleAxis(p.cabX, dx) * Quaternion.AngleAxis(p.cabZ, fw) * cabeza.rotation;
            if (p.pi.w > 0) Pie(piernaIzq, suelo + r * new Vector3(p.pi.x, p.pi.y + pieI.y, p.pi.z), r, qPieI, p.pi.w, fw + up * 0.2f - dx * 0.12f); if (p.pd.w > 0) Pie(piernaDer, suelo + r * new Vector3(p.pd.x, p.pd.y + pieD.y, p.pd.z), r, qPieD, p.pd.w, fw + up * 0.2f + dx * 0.12f);
            if (p.mi.w > 0) Alargar(brazoIzq, suelo + r * (Vector3)p.mi, brazoIzq[0].position + r * (p.ci == Vector3.zero ? new Vector3(-0.5f, -0.6f, -0.3f) : p.ci), Mathf.Clamp01(p.mi.w)); if (p.md.w > 0) Alargar(brazoDer, suelo + r * (Vector3)p.md, brazoDer[0].position + r * (p.cd == Vector3.zero ? new Vector3(0.5f, -0.6f, -0.3f) : p.cd), Mathf.Clamp01(p.md.w));
            Guardar();
        }
        public void Poner(Vector3 suelo, float yaw, Postura p) => Poner(suelo, Quaternion.Euler(0, yaw, 0), p);
        static void Pie(Transform[] h, Vector3 meta, Quaternion r, Quaternion reposo, float peso, Vector3 rodilla) { if (!h[0] || !h[2]) return; var q = h[2].rotation; Alargar(h, meta, h[0].position + rodilla * 2, Mathf.Clamp01(peso)); h[2].rotation = Quaternion.Slerp(q, r * reposo, Mathf.Clamp01(peso)); }
        /// <summary>Lleva la mano (o el pie) a un punto, doblando el codo hacia la pista.</summary>
        public static void Alargar(Transform[] h, Vector3 meta, Vector3 pista, float peso = 1)
        {
            if (h == null || !h[0] || !h[1] || !h[2]) return; Transform a = h[0], b = h[1], c = h[2]; float la = Vector3.Distance(a.position, b.position), lb = Vector3.Distance(b.position, c.position); meta = Vector3.Lerp(c.position, meta, peso);
            var dir = meta - a.position; float d = Mathf.Clamp(dir.magnitude, Mathf.Abs(la - lb) + 0.001f, (la + lb) * 0.985f); dir.Normalize(); meta = a.position + dir * d; var lado = Vector3.ProjectOnPlane(pista - a.position, dir); if (lado.sqrMagnitude < 1e-6f) lado = Vector3.ProjectOnPlane(Vector3.down, dir);
            float ang = Mathf.Acos(Mathf.Clamp((la * la + d * d - lb * lb) / (2 * la * d), -1f, 1f)); var codo = a.position + (dir * Mathf.Cos(ang) + lado.normalized * Mathf.Sin(ang)) * la; a.rotation = Quaternion.FromToRotation(b.position - a.position, codo - a.position) * a.rotation; b.rotation = Quaternion.FromToRotation(c.position - b.position, meta - b.position) * b.rotation;
        }

        // ---------------------------------------------------------------- fotogramas clave
        public enum Paso { Suave, Acelera, Frena, Rebota, Corte }
        /// <summary>A qué segundo se llega a cada postura y cómo.</summary>
        public static Postura Clave(float s, params (float t, Postura p, Paso e)[] k)
        {
            if (s <= k[0].t) return k[0].p;
            for (int i = 1; i < k.Length; i++) if (s <= k[i].t) return Postura.Entre(k[i - 1].p, k[i].p, Curva(Mathf.InverseLerp(k[i - 1].t, k[i].t, s), k[i].e));
            return k[k.Length - 1].p;
        }
        public static float Curva(float u, Paso e) => e == Paso.Suave ? u * u * (3 - 2 * u) : e == Paso.Acelera ? u * u * u : e == Paso.Frena ? 1 - Mathf.Pow(1 - u, 3) : e == Paso.Rebota ? 1 - Mathf.Exp(-7 * u) * Mathf.Cos(u * 9.5f) : 0;
    }
}
