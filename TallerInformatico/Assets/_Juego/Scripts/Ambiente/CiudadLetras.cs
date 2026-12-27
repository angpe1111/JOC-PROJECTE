// Hecho por Arte/Ciudad/hazlo.py: dónde está cada cosa en CiudadLetras.png
using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Iconos y carteles de la ciudad: su trozo de la imagen (x, y, ancho y alto, de 0 a 1).</summary>
    public static class CiudadLetras
    {
        static readonly string[] iconos = { "ajustes", "aviso", "ayuda", "bateria", "cafe", "caja", "candado", "carro", "casa", "clon", "corona", "cruz", "escalera", "escudo", "estrella", "flecha", "furgoneta", "gente", "gota", "hackear", "hecho", "impresora", "jugar", "libro", "llama", "llave", "mando", "mano", "mapa", "meter", "moneda", "mover", "nota", "papel", "pausa", "persona", "pulso", "raton", "raton2", "rayo", "reciclar", "red", "reloj", "repetir", "salir", "senalar", "sistema", "soltar", "tareas", "telefono", "termometro", "tienda", "trofeo", "ventilador", "zapatilla", "p", "taxi", "bus", "stop", "farmacia", "helado", "pan", "uno", "nueve" };
        static readonly Dictionary<string, Rect> huecos = new Dictionary<string, Rect>
        {
            ["taller"] = new Rect(0.00048828125f, 0.65673828125f, 0.4990234375f, 0.0927734375f),
            ["centro"] = new Rect(0.00048828125f, 0.56298828125f, 0.4990234375f, 0.0927734375f),
            ["reparto"] = new Rect(0.00048828125f, 0.46923828125f, 0.4990234375f, 0.0927734375f),
            ["mercado"] = new Rect(0.00048828125f, 0.40673828125f, 0.2490234375f, 0.0615234375f),
            ["parking"] = new Rect(0.25048828125f, 0.40673828125f, 0.2490234375f, 0.0615234375f),
            ["obras"] = new Rect(0.00048828125f, 0.34423828125f, 0.2490234375f, 0.0615234375f),
            ["playa"] = new Rect(0.25048828125f, 0.34423828125f, 0.2490234375f, 0.0615234375f),
            ["v_raul"] = new Rect(0.00048828125f, 0.21923828125f, 0.2490234375f, 0.1240234375f),
            ["v_albert"] = new Rect(0.25048828125f, 0.21923828125f, 0.2490234375f, 0.1240234375f),
            ["v_artem"] = new Rect(0.00048828125f, 0.09423828125f, 0.2490234375f, 0.1240234375f),
            ["v_clemente"] = new Rect(0.25048828125f, 0.09423828125f, 0.2490234375f, 0.1240234375f),
            ["v_joan"] = new Rect(0.50048828125f, 0.62548828125f, 0.2490234375f, 0.1240234375f),
            ["v_rumanos"] = new Rect(0.75048828125f, 0.62548828125f, 0.2490234375f, 0.1240234375f),
            ["v_patata"] = new Rect(0.50048828125f, 0.50048828125f, 0.2490234375f, 0.1240234375f),
            ["v_9life"] = new Rect(0.75048828125f, 0.50048828125f, 0.2490234375f, 0.1240234375f),
            ["v_wifi"] = new Rect(0.50048828125f, 0.37548828125f, 0.2490234375f, 0.1240234375f),
            ["v_cafe"] = new Rect(0.75048828125f, 0.37548828125f, 0.2490234375f, 0.1240234375f),
            ["furgo"] = new Rect(0.50048828125f, 0.25048828125f, 0.2490234375f, 0.1240234375f),
            ["bsod"] = new Rect(0.75048828125f, 0.25048828125f, 0.2490234375f, 0.1240234375f),
            ["meta"] = new Rect(0.50048828125f, 0.18798828125f, 0.2490234375f, 0.0615234375f),
            ["matricula"] = new Rect(0.75048828125f, 0.21923828125f, 0.1240234375f, 0.0302734375f),
            ["peligro"] = new Rect(0.75048828125f, 0.18798828125f, 0.2490234375f, 0.0302734375f),
            ["helados"] = new Rect(0.50048828125f, 0.12548828125f, 0.2490234375f, 0.0615234375f),
            ["salida"] = new Rect(0.75048828125f, 0.12548828125f, 0.2490234375f, 0.0615234375f),
        };
        static CiudadLetras()
        {
            for (int i = 0; i < iconos.Length; i++) huecos["i_" + iconos[i]] = new Rect((i % 16 + 0.03f) / 16f, 1 - (i / 16 + 0.97f) / 16f, 0.94f / 16f, 0.94f / 16f);
        }
        public static Rect Icono(string n) => huecos.TryGetValue("i_" + n, out var r) ? r : huecos["i_aviso"];
        public static Rect Cartel(string n) => huecos.TryGetValue(n, out var r) ? r : huecos["taller"];
    }
}
