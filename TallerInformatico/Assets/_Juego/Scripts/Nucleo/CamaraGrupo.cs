using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Cámara que sigue a todos los jugadores a la vez: se coloca sobre el punto medio y se aleja
    /// cuando se separan (como en los juegos cooperativos de cocina). Siempre con el mismo ángulo.
    /// </summary>
    public class CamaraGrupo : MonoBehaviour
    {
        public Vector3 angulo = new Vector3(55f, 0f, 0f);
        public float distanciaMin = 13f;
        public float distanciaMax = 30f;
        [Tooltip("Cuánto se aleja por cada metro de separación entre jugadores")]
        public float factorSeparacion = 1.1f;
        public float suavizado = 3f;
        [Tooltip("Límites de la sala (para no enseñar el vacío)")]
        public Vector2 limiteX = new Vector2(-12f, 12f);
        public Vector2 limiteZ = new Vector2(-9f, 7f);

        Jugador[] jugadores;

        void Start()
        {
            jugadores = FindObjectsByType<Jugador>();
            transform.rotation = Quaternion.Euler(angulo);
            Colocar(1f);
        }

        void LateUpdate() => Colocar(1f - Mathf.Exp(-suavizado * Time.deltaTime));

        void Colocar(float t)
        {
            if (jugadores == null || jugadores.Length == 0) return;
            var b = new Bounds(jugadores[0].transform.position, Vector3.zero);
            foreach (var j in jugadores.Skip(1)) b.Encapsulate(j.transform.position);
            var centro = b.center;
            centro.x = Mathf.Clamp(centro.x, limiteX.x, limiteX.y);
            centro.z = Mathf.Clamp(centro.z, limiteZ.x, limiteZ.y);
            float sep = Mathf.Max(b.size.x * 0.75f, b.size.z * 1.3f);
            float dist = Mathf.Clamp(distanciaMin + sep * factorSeparacion, distanciaMin, distanciaMax);
            var rot = Quaternion.Euler(angulo);
            var objetivo = centro + Vector3.up * 0.8f - rot * Vector3.forward * dist;
            transform.position = Vector3.Lerp(transform.position, objetivo, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, t);
        }
    }
}
