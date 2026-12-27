using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Una pieza por el aire. La mueve quien lleva la partida (a los demás les llega como cualquier otra pieza): si da en la
    /// cabeza a alguien, lo tumba; si da en otro sitio, cae y se queda en el suelo.
    /// </summary>
    public class PiezaVoladora : MonoBehaviour
    {
        public const float Gravedad = 11f, Radio = 0.13f, AlturaCabeza = 1.18f;
        Objeto objeto;
        Jugador quien;
        Vector3 vel, giro;
        float t;
        bool dado;
        static readonly RaycastHit[] golpes = new RaycastHit[24];

        public static PiezaVoladora Lanzar(Objeto o, Jugador quien, Vector3 desde, Vector3 vel)
        {
            o.transform.SetParent(null, true);
            o.transform.position = desde;
            var p = o.gameObject.AddComponent<PiezaVoladora>();
            p.objeto = o; p.quien = quien; p.vel = vel;
            p.giro = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.4f, 0.4f), Random.Range(-1f, 1f)).normalized * Random.Range(420f, 760f);
            return p;
        }

        /// <summary>Velocidad para acertar en un punto que se mueve, con su parábola.</summary>
        public static Vector3 Hacia(Vector3 desde, Vector3 blanco, Vector3 suVelocidad)
        {
            float d = Vector3.Distance(desde, blanco), tv = Mathf.Max(0.12f, d / 12f);
            var fin = blanco + suVelocidad * tv * 0.85f;
            return (fin - desde) / tv + Vector3.up * 0.5f * Gravedad * tv;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0) return;
            t += dt;
            vel += Vector3.down * Gravedad * dt;
            var paso = vel * dt; float largo = paso.magnitude;
            transform.Rotate(giro * dt, Space.World);
            // lo primero que se encuentra por el camino, sin contar a quien la ha tirado
            RaycastHit mejor = default; float cerca = float.MaxValue;
            int n = Physics.SphereCastNonAlloc(transform.position, Radio, paso / largo, golpes, largo, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = golpes[i].collider;
                if (!c || c.transform.IsChildOf(transform) || quien && c.transform.IsChildOf(quien.transform)) continue;
                if (golpes[i].distance < cerca) { cerca = golpes[i].distance; mejor = golpes[i]; }
            }
            if (cerca == float.MaxValue)
            {
                transform.position += paso;
                if (t > 4f || transform.position.y < -1f) Caer(transform.position);
                return;
            }
            // un solape de salida no trae punto de contacto: vale donde está
            var punto = mejor.distance <= 0 && mejor.point == Vector3.zero ? transform.position : mejor.point;
            transform.position += paso * Mathf.Clamp01(mejor.distance / largo);
            var j = mejor.collider.GetComponentInParent<Jugador>();
            if (j && !dado)
            {
                dado = true;
                bool cabeza = punto.y - j.transform.position.y >= AlturaCabeza;
                if (cabeza && j.Tumbar(quien, vel, objeto.Def)) { }
                else GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Clonc, transform.position);
                // rebota hacia arriba y cae al lado
                var plano = new Vector3(vel.x, 0, vel.z);
                vel = -plano * 0.18f + Vector3.up * 2.6f;
                quien = j;   // no le vuelve a dar
                return;
            }
            if (mejor.normal.y > 0.5f || j) { Caer(punto == Vector3.zero ? transform.position : punto); return; }
            // contra un mueble o una pared: rebota flojo
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Clonc, transform.position);
            vel = Vector3.Reflect(vel, mejor.normal) * 0.22f;
            transform.position += mejor.normal * 0.04f;
            if (t > 2.5f) Caer(transform.position);
        }

        /// <summary>Al suelo (nunca encima de un armario ni dentro de una pared: donde se pueda recoger).</summary>
        void Caer(Vector3 donde)
        {
            var p = donde;
            if (Physics.Raycast(new Vector3(donde.x, Mathf.Max(donde.y, 0) + 0.4f, donde.z), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
            if (p.y > 0.35f || p.y < -0.3f) p = AlPie(donde);
            transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            var rot = transform.rotation;
            enabled = false; Destroy(this);
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Golpe, p);
            EnSuelo.Crear(objeto, p, rot);
        }

        /// <summary>Ha caído encima de algo: resbala hacia quien la tiró hasta dar con el suelo.</summary>
        Vector3 AlPie(Vector3 donde)
        {
            var hacia = quien ? quien.transform.position - donde : -vel; hacia.y = 0;
            float largo = hacia.magnitude; if (largo < 0.1f) return quien ? quien.transform.position : new Vector3(donde.x, 0, donde.z);
            hacia /= largo;
            for (float d = 0.35f; d < largo; d += 0.3f)
            {
                var q = donde + hacia * d;
                if (Physics.Raycast(new Vector3(q.x, 2.4f, q.z), Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore) && h.point.y < 0.3f && h.point.y > -0.3f) return h.point;
            }
            return quien ? quien.transform.position : new Vector3(donde.x, 0, donde.z);
        }

        // ------------------------------------------------------------------ estrellitas
        static Mesh estrella;
        public static GameObject Estrellas(Transform padre)
        {
            var raiz = new GameObject("Estrellitas");
            raiz.transform.SetParent(padre, false);
            for (int i = 0; i < 4; i++)
            {
                var g = new GameObject("Estrella");
                g.transform.SetParent(raiz.transform, false);
                float a = i * Mathf.PI / 2;
                g.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.36f, 0.05f * (i % 2), Mathf.Sin(a) * 0.36f);
                g.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90, 0);
                g.transform.localScale = Vector3.one * 0.11f;
                g.AddComponent<MeshFilter>().sharedMesh = Malla();
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = Paleta.Luz(new Color(1f, 0.82f, 0.2f), 1.6f);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            raiz.SetActive(false);
            return raiz;
        }

        static Mesh Malla()
        {
            if (estrella) return estrella;
            var v = new Vector3[12]; var tri = new int[60];
            v[0] = new Vector3(0, 0, -0.25f); v[11] = new Vector3(0, 0, 0.25f);
            for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5 + Mathf.PI / 2, r = i % 2 == 0 ? 1f : 0.45f; v[i + 1] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0); }
            for (int i = 0; i < 10; i++)
            {
                int a = i + 1, b = (i + 1) % 10 + 1;
                tri[i * 6] = 0; tri[i * 6 + 1] = b; tri[i * 6 + 2] = a;
                tri[i * 6 + 3] = 11; tri[i * 6 + 4] = a; tri[i * 6 + 5] = b;
            }
            estrella = new Mesh { name = "Estrella", vertices = v, triangles = tri };
            estrella.RecalculateNormals(); estrella.RecalculateBounds();
            return estrella;
        }
    }
}
