using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Cambia las mesas de la escena por las modeladas en Arte/scripts/mesas.py, con los cajones del color de cada una,
    /// y coloca en los mostradores las piezas que quedan (una de verdad por cada unidad).
    /// Solo cambia lo que se ve: las colisiones, la altura del tablero (0,90 m) y el uso son los de siempre.
    /// </summary>
    public static class MuebleMesa
    {
        const string Taller = "Modelo Mesa_Trabajo", Estante = "Modelo Estanteria";
        // hueco útil del mostrador, visto desde el lado del jugador (-Z)
        const float Ancho = 0.88f, ZDelante = -0.33f, ZDetras = 0.43f, Fondo = 0.875f;

        /// <summary>Viste una estación. Devuelve el mueble (su -Z es el lado del jugador) o null si no lleva mesa.</summary>
        public static Transform Vestir(Estacion e)
        {
            bool piezas = e is Dispensador;
            var viejo = e.transform.Find(piezas ? Estante : Taller);
            if (!viejo) return null;
            var tapete = e.transform.Find("Tapete");
            Color c = e is Dispensador d && d.objeto ? d.objeto.color
                    : tapete ? tapete.GetComponent<Renderer>().sharedMaterial.color : new Color(0.33f, 0.35f, 0.41f);
            var m = Poner(viejo, piezas ? "Prop_MesaPiezas" : "Prop_MesaTaller", c);
            if (!m) return null;
            if (tapete) tapete.gameObject.SetActive(false);
            if (piezas) Rotulo(e, m);
            else if (e is Cafetera) Aparato(e, m, "Prop_Cafetera", "Cafetera", "Vaso");
            else if (e is Impresora) Aparato(e, m, "Prop_Impresora", "Carcasa", "Bandeja");
            return m;
        }

        /// <summary>Los bancos de adorno, que no son estaciones, también cambian.</summary>
        public static void VestirBancos()
        {
            foreach (var t in Object.FindObjectsByType<Transform>())
                if (t.name == Taller && !t.GetComponentInParent<Estacion>()) Poner(t, "Prop_MesaLarga", new Color(0.16f, 0.36f, 0.6f));
        }

        static Transform Poner(Transform viejo, string modelo, Color acento)
        {
            var go = Paleta.Prop(modelo, viejo.parent, viejo.localPosition);
            if (!go) return null;
            go.transform.localRotation = viejo.localRotation;
            viejo.gameObject.SetActive(false);
            // un poco apagado, para que destaquen las piezas y no el mueble
            var mat = Paleta.De(Color.Lerp(acento, new Color(0.2f, 0.22f, 0.26f), 0.3f));
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) if (ms[i] == Paleta.AcentoMesa) ms[i] = mat;
                r.sharedMaterials = ms;
            }
            return go.transform;
        }

        /// <summary>Pone el aparato modelado encima de la mesa en lugar de las cajas que lo representaban.</summary>
        static void Aparato(Estacion e, Transform mueble, string modelo, params string[] cajas)
        {
            if (!Paleta.Prop(modelo, mueble, new Vector3(0, 0.886f, 0.08f))) return;
            foreach (var n in cajas) { var t = e.transform.Find(n); if (t) t.gameObject.SetActive(false); }
        }

        /// <summary>El nombre de la pieza va en el atril; si el mostrador no mira al sur, por fuera del lado sur,
        /// que es el que se ve desde la cámara de arriba (el texto ya gira solo hacia la cámara).</summary>
        static void Rotulo(Estacion e, Transform mueble)
        {
            var et = e.transform.Find("Etiqueta");
            if (!et) return;
            bool alSur = Vector3.Dot(mueble.forward, Vector3.forward) > 0.9f;
            et.position = e.transform.position + (alSur ? new Vector3(0, 0.9f, -0.46f) : new Vector3(0, 0.97f, -0.53f));
        }

        // ------------------------------------------------------------------ piezas del mostrador
        /// <summary>Coloca n piezas ordenadas; la primera es la última que se gasta.</summary>
        public static GameObject[] Piezas(Transform mueble, ObjetoDef def, int n)
        {
            var (cols, filas, reclinada) = Orden(def);
            var res = new GameObject[n];
            float pasoX = Ancho / cols, pasoZ = (ZDetras - ZDelante) / filas;
            float altoCapa = 0;
            for (int i = 0; i < n; i++)
            {
                int col = i % cols, fila = i / cols % filas, capa = i / (cols * filas);
                var o = Objeto.Crear(def, mueble.position);
                o.enabled = false;
                var go = o.gameObject;
                go.name = "Hueco";
                var et = go.transform.Find("Etiqueta"); if (et) { et.gameObject.SetActive(false); Object.Destroy(et.gameObject); }
                Object.Destroy(o);   // es solo decorado: no cuenta como pieza de la partida
                go.transform.SetParent(mueble, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                var tam = Objeto.LimitesLocales(mueble, go).size;
                // tumbada, con el lado más fino hacia arriba, para que al reclinarla enseñe la cara y no el canto
                var tumbada = Quaternion.identity;
                if (reclinada && tam.x < tam.y && tam.x < tam.z) tumbada = Quaternion.Euler(0, 0, 90f);
                else if (reclinada && tam.z < tam.y && tam.z < tam.x) tumbada = Quaternion.Euler(90f, 0, 0);
                if (def.nombre.Contains("SSD")) tumbada = Quaternion.Euler(0, 0, 180f) * tumbada;   // la cara con los chips
                go.transform.localRotation = tumbada;
                tam = Objeto.LimitesLocales(mueble, go).size;
                float maxZ = reclinada ? 0.3f : pasoZ * 0.93f;
                go.transform.localScale = Vector3.one * Mathf.Min(1.15f, pasoX * 0.93f / Mathf.Max(0.01f, tam.x), maxZ / Mathf.Max(0.01f, tam.z));
                if (reclinada) go.transform.localRotation = Quaternion.Euler(-62f, 0, 0) * tumbada;
                var b = Objeto.LimitesLocales(mueble, go);
                if (i == 0) altoCapa = b.size.y;
                float x = -Ancho / 2 + pasoX * (col + 0.5f);
                // reclinadas: el canto de abajo, al principio de su fila; las demás, centradas en su hueco
                float z = reclinada ? ZDelante + pasoZ * fila + 0.015f - b.min.z : ZDelante + pasoZ * (fila + 0.5f) - b.center.z;
                go.transform.localPosition = new Vector3(x - b.center.x, Fondo - b.min.y + capa * altoCapa, z);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                res[i] = go;
            }
            if (reclinada)   // guía que sujeta cada fila
                for (int f = 0; f < filas; f++)
                    Paleta.Forma(PrimitiveType.Cube, mueble, new Vector3(0, Fondo + 0.012f, ZDelante + pasoZ * f), new Vector3(Ancho, 0.03f, 0.012f), new Color(0.55f, 0.57f, 0.6f)).name = "Guía";
            return res;
        }

        static (int cols, int filas, bool reclinada) Orden(ObjetoDef def)
        {
            string s = def.nombre.ToLowerInvariant();
            if (s.Contains("ram") || s.Contains("ssd") || s.Contains("ventilador")) return (2, 4, true);
            if (s.Contains("procesador")) return (3, 2, true);
            if (s.Contains("gráfica")) return (2, 3, false);
            if (s.Contains("disipador")) return (3, 2, false);
            if (s.Contains("usb")) return (4, 2, true);
            if (s.Contains("bebida")) return (3, 2, false);
            if (s.Contains("fuente")) return (4, 2, false);
            return (2, 2, false);   // bobinas, en dos pisos; patatas
        }
    }
}
