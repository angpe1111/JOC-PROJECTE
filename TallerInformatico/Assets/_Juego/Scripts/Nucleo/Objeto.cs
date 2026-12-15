using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Un objeto real en la escena (lo que el jugador lleva o lo que hay encima de una estación).</summary>
    public class Objeto : MonoBehaviour
    {
        public ObjetoDef Def { get; private set; }
        /// <summary>Usos que le quedan (destornillador...). -1 = infinitos.</summary>
        public int Usos { get; set; } = -1;

        public static Objeto Crear(ObjetoDef def, Vector3 posicion)
        {
            var go = new GameObject(def.nombre);
            go.transform.position = posicion;
            var o = go.AddComponent<Objeto>();
            o.Def = def;
            o.Usos = def.usos > 0 ? def.usos + Progreso.Nivel(Progreso.Mejora.Destornillador) * 3 : -1;
            o.ConstruirVisual();
            return o;
        }

        /// <summary>Gasta un uso. Devuelve true si se ha agotado.</summary>
        public bool Gastar()
        {
            if (Usos < 0) return false;
            Usos--;
            return Usos <= 0;
        }

        static GameObject ModeloPorNombre(string nombre)
        {
            if (string.IsNullOrEmpty(nombre)) return null;
            string n = nombre.ToLowerInvariant();
            string clave = null;
            if (n.Contains("ram")) clave = "RAM";
            else if (n.Contains("ssd")) clave = "SSD";
            else if (n.Contains("disco")) clave = "HDD";
            else if (n.Contains("fuente")) clave = "Fuente";
            else if (n.Contains("ventilador")) clave = "Ventilador";
            else if (n.Contains("servidor")) clave = "Servidor";
            return clave != null ? Resources.Load<GameObject>("ModelosPiezas/" + clave) : null;
        }

        void ConstruirVisual()
        {
            var modelo = Def.prefab ? Def.prefab : ModeloPorNombre(Def.nombre);
            if (modelo)
            {
                var m = Instantiate(modelo, transform);
                m.transform.localPosition = Vector3.zero;
                m.transform.localRotation = Quaternion.identity;
                foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
                // Si es pieza rota/quemada, oscurecer ligeramente para distinguirla al vuelo
                if (Def.esRoto)
                {
                    foreach (var r in m.GetComponentsInChildren<Renderer>())
                    {
                        var mats = r.materials;
                        for (int i = 0; i < mats.Length; i++)
                            if (mats[i] && mats[i].HasProperty("_Color"))
                                mats[i].color = Color.Lerp(mats[i].color, new Color(0.28f, 0.2f, 0.18f), 0.55f);
                    }
                }
            }
            else if (Def.forma == ObjetoDef.Forma.Torre)
            {
                // torre de PC: caja alta + frontal oscuro
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, Def.escala.y / 2, 0), Def.escala, Def.color);
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, Def.escala.y * 0.55f, -Def.escala.z / 2 - 0.005f),
                    new Vector3(Def.escala.x * 0.7f, Def.escala.y * 0.6f, 0.01f), Color.Lerp(Def.color, Color.black, 0.6f));
            }
            else if (Def.forma == ObjetoDef.Forma.Ventilador)
            {
                // marco cuadrado + aspas (cilindro plano)
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, Def.escala.y / 2, 0), Def.escala, Color.Lerp(Def.color, Color.black, 0.5f));
                Paleta.Forma(PrimitiveType.Cylinder, transform, new Vector3(0, Def.escala.y + 0.005f, 0),
                    new Vector3(Def.escala.x * 0.85f, 0.01f, Def.escala.z * 0.85f), Def.color);
            }
            else if (Def.forma == ObjetoDef.Forma.Cilindro)
            {
                // extintor, bobina de cable...: cilindro de pie (escala.y = alto)
                Paleta.Forma(PrimitiveType.Cylinder, transform, new Vector3(0, Def.escala.y / 2, 0),
                    new Vector3(Def.escala.x, Def.escala.y / 2, Def.escala.z), Def.color);
            }
            else if (Def.forma == ObjetoDef.Forma.Escalera)
            {
                // escalera de tijera vista como bloque escalonado (en el suelo se puede subir)
                float a = Def.escala.y, an = Def.escala.x, f = Def.escala.z;
                for (int i = 0; i < 3; i++)
                    Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, a * (i + 0.5f) / 3f, -f / 2 + f * (i + 0.5f) / 3f * 0.9f),
                        new Vector3(an, a / 3f * 0.25f, f / 3f), Def.color);
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(-an / 2, a / 2, 0), new Vector3(0.04f, a, f), Color.Lerp(Def.color, Color.gray, 0.5f));
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(an / 2, a / 2, 0), new Vector3(0.04f, a, f), Color.Lerp(Def.color, Color.gray, 0.5f));
            }
            else if (Def.forma == ObjetoDef.Forma.Fregona)
            {
                Paleta.Forma(PrimitiveType.Cylinder, transform, new Vector3(0, Def.escala.y / 2, 0), new Vector3(0.04f, Def.escala.y / 2, 0.04f), new Color(0.6f, 0.45f, 0.3f));
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, 0.05f, 0), new Vector3(Def.escala.x, 0.1f, Def.escala.z), Def.color);
            }
            else if (Def.forma == ObjetoDef.Forma.Caja)
            {
                // caja de cartón con cinta
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, Def.escala.y / 2, 0), Def.escala, Def.color);
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, Def.escala.y + 0.003f, 0),
                    new Vector3(Def.escala.x * 0.2f, 0.01f, Def.escala.z * 1.01f), new Color(0.85f, 0.8f, 0.6f));
            }
            else
            {
                Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(0, Def.escala.y / 2, 0), Def.escala, Def.color);
            }
            Paleta.Etiqueta(transform, Def.nombre, new Vector3(0, Def.escala.y + 0.18f, 0), 0.045f);
        }

        /// <summary>Lo coloca en un punto (mano del jugador, encima de una mesa...).</summary>
        public void Colocar(Transform ancla, Vector3 desplazamiento = default)
        {
            transform.SetParent(ancla, false);
            transform.localPosition = desplazamiento;
            transform.localRotation = Quaternion.identity;
        }
    }
}
