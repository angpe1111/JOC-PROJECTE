using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Guía de objetos del menú (principal y pausa): qué es cada cosa, de dónde sale y para qué sirve.
    /// El color sale del propio objeto (el mismo que en la partida), para reconocerlo de un vistazo.
    /// </summary>
    public static class GuiaObjetos
    {
        /// <summary>objeto = nombre exacto del ObjetoDef (para coger su color) o null si no es un objeto que se lleve.</summary>
        public readonly struct Ficha
        {
            public readonly string nombre, texto, objeto;
            public readonly Color color;
            public Ficha(string nombre, string texto, string objeto, Color color) { this.nombre = nombre; this.texto = texto; this.objeto = objeto; this.color = color; }
        }

        static Ficha F(string nombre, string texto) => new Ficha(nombre, texto, nombre, Color.gray);

        public static readonly Ficha[] Fichas =
        {
            F("RAM", "Del almacén. Arregla la RAM dañada."),
            F("Ventilador", "Del almacén. Arregla el sobrecalentamiento."),
            F("Fuente", "Del almacén. Arregla fuentes quemadas y cortocircuitos."),
            F("Disipador", "Del almacén, pared oeste. Arregla el disipador roto; si se deja, se quema el procesador."),
            F("Procesador", "Del almacén, pared oeste. Arregla el procesador quemado."),
            F("Tarjeta gráfica", "Del almacén, pared oeste. Arregla la gráfica frita."),
            F("SSD vacío", "Del almacén. Así no sirve: llévalo a Clonar SO."),
            F("SSD con SO", "Sale de Clonar SO. Arregla el disco roto."),
            F("USB vacío", "Del almacén. Llévalo a Grabar USB."),
            F("USB de seguridad", "Sale de Grabar USB. Quita virus, hackeos y parches: tenlo en la mano al reparar. No se gasta."),
            F("Bobina de cable", "Del almacén. Llévala a la crimpadora y mantén Reparar."),
            F("Cable RJ45", "Sale de la crimpadora. Arregla los puertos caídos de los switches."),
            F("Extintor", "De la pared. Apaga el fuego; después hay que reparar el equipo."),
            F("Bebida energética", "De la mesa del pasillo. Con ella en la mano, pulsa Reparar: corres mucho más durante 12 segundos."),
            F("Patata PC", "De la mesa del pasillo. Vale por cualquier pieza o USB, pero se gasta y hay pocas. No apaga fuegos."),
            new Ficha("Pieza rota", "Sale al cambiar una pieza. Llévala al reciclaje.", "RAM rota", Color.gray),
            new Ficha("Caja del pedido", "Llega en la furgoneta. Vacíala en el hueco de esa pieza.", null, new Color(0.72f, 0.55f, 0.34f)),
            new Ficha("Carrito", "Lleva varias piezas a la vez. Con él no se puede correr.", null, new Color(0.55f, 0.58f, 0.62f)),
            new Ficha("Café", "De la máquina del pasillo. Vas más rápido durante 10 segundos.", null, new Color(0.45f, 0.28f, 0.16f)),
        };

        /// <summary>Qué significa cada dibujo de los carteles, las teclas y el minimapa.</summary>
        public static readonly (string icono, Color color, string nombre, string texto)[] Iconos =
        {
            ("llave", Tema.Acento, "Reparar", "Mantén la tecla, o el clic izquierdo, hasta que se cierre el aro."),
            ("reloj", Tema.Ok, "El aro", "Se vacía con el tiempo que queda. En azul, lo que llevas reparado."),
            ("mano", Tema.Tinta, "Coger", "Coge lo que se ve al lado del dibujo."),
            ("meter", Tema.Tinta, "Meter o dejar", "Pon la pieza en el equipo, la mesa o la estantería."),
            ("soltar", Tema.Tinta, "Soltar", "Deja en el suelo lo que llevas."),
            ("gente", Tema.Info, "Hacen falta dos", "Esa avería se repara entre dos a la vez."),
            ("escalera", Tema.Crema, "Está en alto", "Trae la escalera y súbete para llegar."),
            ("llama", Tema.Hex(0xFF8A2A), "Fuego", "Apágalo con el extintor antes de reparar."),
            ("aviso", Tema.Peligro, "Caído", "Se ha acabado el tiempo: arréglalo cuanto antes."),
            ("tienda", Tema.Peligro, "No quedan", "Pídelas al encargado del muelle."),
            ("caja", Tema.Hex(0xD9A25C), "Caja del pedido", "Vacíala en la estantería de la pieza que enseña."),
            ("cruz", Tema.Peligro, "Pieza rota", "Ya no sirve: tírala al reciclaje."),
            ("sistema", Tema.Info, "SSD con SO", "El disco que ya ha pasado por la clonadora."),
            ("escudo", Tema.Ok, "USB de seguridad", "El USB que ya está grabado."),
            ("rayo", Tema.Acento, "Corriente", "Rearma el cuadro eléctrico cuando se va la luz."),
            ("hackear", Tema.Tinta, "A distancia", "Raúl arregla un equipo sin ir hasta él."),
            ("senalar", Tema.Tinta, "Señalar", "Enseña un sitio a tus compañeros."),
            ("corona", Tema.Acento, "Cliente VIP", "Ese equipo vale más: que no se caiga."),
        };

        /// <summary>El objeto de la ficha, para su foto (null si no es algo que se lleve).</summary>
        public static ObjetoDef DefDe(Ficha f)
        {
            var gp = GestorPartida.Instancia;
            if (f.objeto == null || !gp) return null;
            foreach (var d in gp.catalogoObjetos) if (d && d.nombre == f.objeto) return d;
            return null;
        }

        static Dictionary<string, Color> colores;
        public static Color ColorDe(Ficha f)
        {
            if (f.objeto == null) return f.color;
            if (colores == null)
            {
                var gp = GestorPartida.Instancia;
                if (!gp) return f.color;
                colores = new Dictionary<string, Color>();
                foreach (var d in gp.catalogoObjetos) if (d) colores[d.nombre] = d.color;
            }
            return colores.TryGetValue(f.objeto, out var c) ? c : f.color;
        }
    }
}
