using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TallerInformatico
{
    /// <summary>
    /// El aspecto de un equipo de la sala (modelos de Arte/scripts/equipos.py) y lo que se mueve en él: la tira de
    /// estado, las lucecitas de actividad, los ventiladores y el indicador de cinco barras (carga del SAI o temperatura).
    /// Solo cambia lo que se ve: las colisiones y el uso son los de siempre, y no viaja nada por la red.
    /// </summary>
    public class EquipoSala : MonoBehaviour
    {
        Servidor equipo;
        Renderer estado;
        readonly Renderer[] actividad = new Renderer[2];
        readonly Renderer[] nivel = new Renderer[5];
        readonly List<(Transform t, Vector3 eje)> giros = new List<(Transform, Vector3)>();
        float giro, cambio;
        int fase;

        static Material matPlaca, pintura;
        /// <summary>Un solo material para todos: cada modelo trae sus colores en los vértices, y así cuesta mucho menos dibujarlos.</summary>
        public static Material Pintura
        {
            get
            {
                if (!pintura) { var sh = Resources.Load<Shader>("Shaders/ColorVertices"); if (sh) pintura = new Material(sh) { enableInstancing = true }; }
                return pintura;
            }
        }
        static readonly string[] Viejos = { "Modelo Rack_Armario", "Bandejas", "Modelo Switch_Armario", "Modelo SAI", "Modelo Clima_CRAC" };

        /// <summary>Viste el equipo. Devuelve null si ese tipo no tiene modelo nuevo: se queda como estaba.</summary>
        public static EquipoSala Vestir(Servidor s)
        {
            if (s.discreto || s.empiezaVacio) return null;
            string modelo = Modelo(s);
            var go = modelo == null ? null : Paleta.Prop(modelo, s.transform, Vector3.zero);
            if (!go) return null;
            foreach (var n in Viejos) { var v = s.transform.Find(n); if (v) v.gameObject.SetActive(false); }
            var e = go.AddComponent<EquipoSala>();
            e.Preparar(s);
            return e;
        }

        static string Modelo(Servidor s)
        {
            switch (s.tipo)
            {
                case TipoDispositivo.Servidor:   // tres racks distintos, siempre el mismo para cada nombre
                    int n = 0;
                    foreach (char c in s.nombreServidor) n += c;
                    return "Eq_Rack" + n % 3;
                case TipoDispositivo.Switch: return "Eq_Red";
                case TipoDispositivo.SAI: return "Eq_SAI";
                case TipoDispositivo.Climatizacion: return "Eq_Clima";
                default: return null;
            }
        }

        void Preparar(Servidor s)
        {
            equipo = s;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                string n = r.name;
                if ((n == "Cuerpo" || n.StartsWith("Giro_")) && Pintura) r.sharedMaterial = Pintura;
                if (n == "Cuerpo") continue;
                r.shadowCastingMode = ShadowCastingMode.Off;   // piezas pequeñas: su sombra no se nota
                if (n == "Estado") estado = r;
                else if (n == "Act_A") actividad[0] = r;
                else if (n == "Act_B") actividad[1] = r;
                else if (n.StartsWith("Nivel_")) nivel[n[6] - '0'] = r;
                else if (n.StartsWith("Giro_")) giros.Add((r.transform, r.transform.InverseTransformDirection(n[5] == 'Z' ? s.transform.up : -s.transform.forward)));
            }
            cambio = Random.value;
            Placa();
        }

        /// <summary>El número del equipo, pintado en la chapa del techo: se lee desde la cámara de arriba.</summary>
        void Placa()
        {
            if (!matPlaca)
            {
                var sh = Resources.Load<Shader>("Shaders/TextoPintado");
                var f = Tema.Fuente ? Tema.Fuente : Paleta.Fuente;
                if (!sh || !f) return;
                matPlaca = new Material(sh) { mainTexture = f.material.mainTexture };
            }
            bool deLado = Mathf.Abs(equipo.transform.forward.x) > 0.5f;   // los de la pared este: la chapa queda a lo alto
            string texto = equipo.nombreServidor.Replace("SRV-", "");
            if (texto.Length > 5) return;
            if (deLado) texto = texto.Replace("-", "\n");
            var go = new GameObject("Placa");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(equipo.tipo == TipoDispositivo.Climatizacion ? -0.365f : 0.015f, equipo.altura + 0.016f, -0.2f);
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.font = Tema.Fuente ? Tema.Fuente : Paleta.Fuente;
            tm.fontStyle = FontStyle.Bold;
            tm.fontSize = 96;
            tm.characterSize = deLado ? 0.018f : 0.026f;
            tm.lineSpacing = 0.8f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.08f, 0.1f, 0.14f);
            tm.text = texto;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = matPlaca;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Lo llama el equipo cada fotograma con el color de sus luces.</summary>
        public void Poner(Material luz, bool conCorriente)
        {
            if (estado) estado.sharedMaterial = luz;
            bool bien = conCorriente && equipo.Estado == Servidor.EstadoServidor.Funcionando;

            // lucecitas: van a su aire mientras funciona; averiado casi no hay actividad y, caído, ninguna
            if (Time.time > cambio)
            {
                cambio = Time.time + (bien ? Random.Range(0.06f, 0.3f) : 0.5f);
                fase = !conCorriente || equipo.Estado == Servidor.EstadoServidor.Caido ? 0 : bien ? Random.Range(1, 4) : fase == 0 ? 1 : 0;
                for (int i = 0; i < 2; i++) if (actividad[i]) actividad[i].enabled = (fase & (1 << i)) != 0;
            }

            // ventiladores: cogen velocidad y se paran poco a poco
            giro = Mathf.MoveTowards(giro, bien ? 420f : equipo.Estado == Servidor.EstadoServidor.Averiado && conCorriente ? 70f : 0f, 260f * Time.deltaTime);
            if (giro > 0) foreach (var (t, eje) in giros) t.Rotate(eje, giro * Time.deltaTime, Space.Self);

            if (nivel[0]) Barras(conCorriente);
        }

        void Barras(bool conCorriente)
        {
            float v;
            Color c;
            if (equipo.tipo == TipoDispositivo.SAI)
            {
                var ge = GestorEnergia.Instancia;
                v = equipo.Roto ? 0.1f : ge ? ge.CargaSAI / 100f : 1f;
                c = v > 0.5f ? new Color(0.1f, 0.8f, 0.35f) : v > 0.25f ? new Color(1f, 0.75f, 0.1f) : new Color(1f, 0.15f, 0.1f);
                conCorriente = true;   // tiene su propia batería
            }
            else
            {
                var ga = GestorAverias.Instancia;
                v = Mathf.InverseLerp(14f, 40f, ga ? ga.Temperatura : 21f);
                c = v < 0.45f ? new Color(0.3f, 0.75f, 1f) : v < 0.7f ? new Color(1f, 0.75f, 0.1f) : new Color(1f, 0.15f, 0.1f);
            }
            int n = conCorriente ? Mathf.CeilToInt(v * 5f - 0.01f) : 0;
            var si = Paleta.Luz(c, 1.1f);
            var no = Paleta.De(new Color(0.12f, 0.14f, 0.17f));
            for (int i = 0; i < 5; i++) if (nivel[i]) nivel[i].sharedMaterial = i < n ? si : no;
        }
    }
}
