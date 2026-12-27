using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Procesador, disipador y tarjeta gráfica: las piezas, sus averías, sus mostradores del almacén y sus cajas del pedido.
    /// No están entre los datos del proyecto: se crean aquí al empezar (igual en todos los ordenadores, para que la red sepa
    /// qué son) y se añaden al final de los catálogos. Así la escena no cambia. Salen a partir del segundo turno.
    /// </summary>
    public static class AveriasNuevas
    {
        public static ObjetoDef Procesador, Disipador, Grafica;
        static ObjetoDef procesadorRoto, disipadorRoto, graficaRota;
        static readonly List<ObjetoDef> cajas = new List<ObjetoDef>();
        public static AveriaDef ProcesadorQuemado, DisipadorRoto, GraficaFrita;
        static readonly int[] precios = { 14, 10, 16 };

        /// <summary>¿Tocan ya en este turno? (en el primero no, para no agobiar)</summary>
        public static bool Activas { get { var gp = GestorPartida.Instancia; return gp && gp.NivelActual && (gp.niveles.IndexOf(gp.NivelActual) > 0 || gp.EsInfinito || gp.EsReto); } }
        public static bool Es(AveriaDef a) => a && (a == ProcesadorQuemado || a == DisipadorRoto || a == GraficaFrita || conLoQueHay.Contains(a));
        /// <summary>Averías nuevas que se arreglan con piezas que ya estaban (o con las manos).</summary>
        static readonly List<AveriaDef> conLoQueHay = new List<AveriaDef>();

        /// <summary>Lo que se añade al cartel de "nuevo en este turno" (los datos del turno no se tocan).</summary>
        public static string Novedades(GestorPartida gp)
        {
            int i = gp.niveles.IndexOf(gp.NivelActual);
            return i == 1 ? "Piezas nuevas en la pared oeste del almacén: procesador, disipador y tarjeta gráfica. Y ojo: una avería que se cae puede romper otra."
                : i > 0 && i == gp.niveles.Count - 1 ? "En los últimos dos minutos llega el ciberataque total: ten preparados varios USB de seguridad." : null;
        }

        static ObjetoDef Pieza(string nombre, Color c, Vector3 tam, bool rota = false)
        {
            var o = ScriptableObject.CreateInstance<ObjetoDef>();
            o.name = "Pieza " + nombre; o.nombre = nombre; o.color = c; o.escala = tam; o.esRoto = rota; o.forma = ObjetoDef.Forma.Pieza;
            return o;
        }

        static AveriaDef Averia(string nombre, ObjetoDef pieza, ObjetoDef rota, float reparar, float limite, int puntos, float probabilidad)
        {
            var a = ScriptableObject.CreateInstance<AveriaDef>();
            a.name = "Avería " + nombre; a.nombre = nombre; a.dispositivo = TipoDispositivo.Servidor; a.pieza = pieza; a.piezaRota = rota;
            a.tiempoReparacion = reparar; a.tiempoLimite = limite; a.puntos = puntos; a.probabilidad = probabilidad;
            return a;
        }

        static void Crear()
        {
            if (Procesador) return;
            Color roto = new Color(0.2f, 0.17f, 0.15f);
            Procesador = Pieza("Procesador", new Color(0.15f, 0.72f, 0.42f), new Vector3(0.24f, 0.05f, 0.24f));
            Disipador = Pieza("Disipador", new Color(0.12f, 0.78f, 0.88f), new Vector3(0.22f, 0.29f, 0.15f));
            Grafica = Pieza("Tarjeta gráfica", new Color(0.62f, 0.36f, 1f), new Vector3(0.41f, 0.1f, 0.2f));
            procesadorRoto = Pieza("Procesador quemado", roto, Procesador.escala, true);
            disipadorRoto = Pieza("Disipador roto", roto, Disipador.escala, true);
            graficaRota = Pieza("Tarjeta gráfica frita", roto, Grafica.escala, true);
            cajas.Clear();
            foreach (var p in new[] { Procesador, Disipador, Grafica })
            {
                var c = Pieza("Caja de " + p.nombre, new Color(0.72f, 0.55f, 0.34f), new Vector3(0.45f, 0.32f, 0.38f));
                c.forma = ObjetoDef.Forma.Caja; c.contenidoCaja = p; c.unidadesCaja = 3; c.velocidadAlLlevar = 0.8f;
                cajas.Add(c);
            }
            ProcesadorQuemado = Averia("Procesador quemado", Procesador, procesadorRoto, 3.5f, 55f, 30, 0.45f);
            DisipadorRoto = Averia("Disipador roto", Disipador, disipadorRoto, 2.5f, 40f, 20, 0.6f);
            GraficaFrita = Averia("Gráfica frita", Grafica, graficaRota, 3f, 55f, 25, 0.5f);
            // las piezas de estas se ponen en Preparar, cuando ya se conoce el catálogo
            conLoQueHay.Clear();
            conLoQueHay.Add(Averia("Actualización a medias", null, null, 3f, 45f, 16, 0.45f));
            conLoQueHay.Add(Averia("Bucle de red", null, null, 2.5f, 30f, 16, 0.4f)); conLoQueHay[1].dispositivo = TipoDispositivo.Switch;
            conLoQueHay.Add(Averia("Un ratón en los cables", null, null, 2f, 35f, 22, 0.3f));
            conLoQueHay.Add(Averia("Copia de seguridad corrupta", null, null, 3f, 60f, 30, 0.25f));
            conLoQueHay.Add(Averia("Minero de criptomonedas", null, null, 2f, 20f, 70, 0.06f));   // rara, con prisa y muy bien pagada
        }

        /// <summary>Lo llama GestorPartida nada más despertar, antes que las estaciones.</summary>
        public static void Preparar(GestorPartida gp)
        {
            Crear();
            foreach (var o in new[] { Procesador, Disipador, Grafica, procesadorRoto, disipadorRoto, graficaRota }) if (!gp.catalogoObjetos.Contains(o)) gp.catalogoObjetos.Add(o);
            foreach (var o in cajas) if (!gp.catalogoObjetos.Contains(o)) gp.catalogoObjetos.Add(o);
            foreach (var a in new[] { ProcesadorQuemado, DisipadorRoto, GraficaFrita }) if (!gp.catalogoAverias.Contains(a)) gp.catalogoAverias.Add(a);
            ObjetoDef Hay(string nombre) => gp.catalogoObjetos.Find(o => o && o.nombre == nombre);
            conLoQueHay[2].pieza = Hay("Cable RJ45"); conLoQueHay[2].piezaRota = Hay("Cable roto");
            conLoQueHay[3].pieza = Hay("SSD con SO");
            var virus = gp.catalogoAverias.Find(a => a && a.nombre == "Virus");
            if (virus) { conLoQueHay[4].pieza = virus.pieza; conLoQueHay[4].herramienta = true; }
            foreach (var a in conLoQueHay) if (!gp.catalogoAverias.Contains(a)) gp.catalogoAverias.Add(a);
            var pv = Object.FindAnyObjectByType<PuestoVendedor>();
            if (pv) for (int i = 0; i < cajas.Count; i++) if (!pv.catalogo.Contains(cajas[i])) { pv.catalogo.Add(cajas[i]); pv.precios.Add(precios[i]); }
            Mostradores();
        }

        /// <summary>Lo llama GestorAverias al despertar.</summary>
        public static void Anadir(List<AveriaDef> averias)
        {
            Crear();
            foreach (var a in new[] { ProcesadorQuemado, DisipadorRoto, GraficaFrita }) if (!averias.Contains(a)) averias.Add(a);
            foreach (var a in conLoQueHay) if (!averias.Contains(a)) averias.Add(a);
        }

        /// <summary>Tres mostradores más, contra la pared oeste del almacén (ahí no había nada): copias del de RAM.</summary>
        static void Mostradores()
        {
            Dispensador modelo = null;
            foreach (var d in Object.FindObjectsByType<Dispensador>())
            {
                if (!d.objeto || d.esDecoradoPared) continue;
                if (d.objeto == Procesador) return;
                if (d.objeto.nombre == "RAM") modelo = d;
            }
            if (!modelo) return;
            var apagado = new GameObject("Montaje"); apagado.SetActive(false);   // colgando de algo apagado, la copia no despierta hasta tener su pieza
            var piezas = new[] { Procesador, Disipador, Grafica };
            for (int i = 0; i < piezas.Length; i++)
            {
                var c = Object.Instantiate(modelo, apagado.transform);
                c.name = "Dispensador " + piezas[i].nombre;
                c.objeto = piezas[i]; c.existencias = 3; c.maximo = 6; c.frente = Vector3.right;
                c.transform.SetPositionAndRotation(new Vector3(-14.4f, 0, -3.7f - i * 1.25f), Quaternion.Euler(0, -90, 0));
                foreach (Transform h in c.transform)
                    if (h.name == "Tapete" && h.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = Paleta.De(Color.Lerp(piezas[i].color, Color.white, 0.2f));
                c.transform.SetParent(modelo.transform.parent, true);
            }
            Object.Destroy(apagado);
        }
    }
}
