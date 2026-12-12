using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Suaviza el movimiento de algo que llega por la red a saltos (el jefe, el becario, los usuarios).</summary>
    public class SeguirRed : MonoBehaviour
    {
        Vector3 pos;
        Quaternion rot;
        bool tiene;

        public void Objetivo(Vector3 p, Quaternion r)
        {
            if (!tiene || (p - transform.position).sqrMagnitude > 9f) transform.SetPositionAndRotation(p, r);   // primera vez o salto grande
            pos = p; rot = r; tiene = true;
        }

        void Update()
        {
            if (!tiene) return;
            float k = 1f - Mathf.Exp(-12f * Time.deltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, pos, k), Quaternion.Slerp(transform.rotation, rot, k));
        }
    }
}
