using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Cable tirado por el suelo. Si pasas corriendo por encima con algo en la mano, tropiezas y se te cae.
    /// Se recoge con E (manos vacías) y da unos puntos.
    /// </summary>
    public class CableSuelo : Estacion
    {
        public static CableSuelo Crear(Vector3 pos, float rotY)
        {
            var go = new GameObject("Cable por el suelo");
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rotY, 0));
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.4f, 0.06f, 0.3f);
            col.center = new Vector3(0, 0.03f, 0);
            col.isTrigger = true;
            return go.AddComponent<CableSuelo>();
        }

        protected override void Awake()
        {
            altoMesa = 0.04f;
            base.Awake();
            var colores = new[] { new Color(1f, 0.6f, 0.1f), new Color(0.2f, 0.5f, 1f) };
            for (int i = 0; i < 6; i++)   // tramos en zigzag
            {
                var t = Paleta.Forma(PrimitiveType.Cube, transform, new Vector3(-0.6f + i * 0.24f, 0.02f, (i % 2 == 0 ? 0.06f : -0.06f)),
                    new Vector3(0.28f, 0.035f, 0.035f), colores[i / 3]).transform;
                t.localRotation = Quaternion.Euler(0, i % 2 == 0 ? 25 : -25, 0);
            }
        }

        void LateUpdate()   // al final del fotograma, cuando el jugador ya se ha movido
        {
            if (!Red.Simula) return;
            for (int i = Jugador.Todos.Count - 1; i >= 0; i--)
            {
                var j = Jugador.Todos[i];
                if (!j || j.Aturdido > 0) continue;
                var local = transform.InverseTransformPoint(j.transform.position);
                bool encima = Mathf.Abs(local.x) < 0.75f && Mathf.Abs(local.z) < 0.3f && local.y < 0.3f;
                if (encima && j.VelocidadActual > 4.3f && j.Lleva) j.Tropezar();
            }
        }

        public override void Pulsar(Jugador j)
        {
            if (j.Lleva && !j.ConCarrito) { GestorPartida.Instancia?.Aviso("Suelta lo que llevas para recoger el cable"); return; }
            int pts = GestorPartida.Instancia ? GestorPartida.Instancia.Sumar(3) : 3;
            GestorPartida.Instancia?.Aviso($"Cable recogido  +{pts}");
            GestorSonido.Instancia?.Tocar(GestorSonido.Sonido.Coger, transform.position);
            Destroy(gameObject);
        }

        public override bool Acepta(ObjetoDef def) => false;
        public override Vector3 PuntoDeUso => transform.position + transform.rotation * Vector3.back * 1.1f;
    }
}
