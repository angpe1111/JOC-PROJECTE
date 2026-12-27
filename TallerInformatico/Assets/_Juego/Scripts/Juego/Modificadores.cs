using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Reglas raras que cambian un turno: las lleva siempre el reto del día y, si se quiere, una al azar en los turnos normales.
    /// Las decide el anfitrión y viajan en la foto de la partida (un bit cada una).
    /// </summary>
    public static class Modificadores
    {
        [System.Flags] public enum M : byte { Nada = 0, Noche = 1, Goteras = 2, Prisas = 4, Pesado = 8, SinMapa = 16, Cables = 32, Apagones = 64, Doble = 128 }
        public static readonly (M m, string nombre, string icono, string efecto)[] Todos =
        {
            (M.Noche, "Turno de noche", "ayuda", "Turno de noche: la sala, casi a oscuras"),
            (M.Goteras, "Goteras", "gota", "Goteras: hay fugas de agua cada dos por tres"),
            (M.Prisas, "Con prisas", "reloj", "Con prisas: se rompe todo más deprisa, pero cada arreglo da un 25 % más"),
            (M.Pesado, "Piezas de plomo", "caja", "Piezas de plomo: con algo en las manos se anda más despacio"),
            (M.SinMapa, "Sin mapa", "mapa", "Sin mapa: hoy no hay minimapa"),
            (M.Cables, "Cables por el suelo", "red", "Cables por el suelo: mira por dónde pisas"),
            (M.Apagones, "La luz va y viene", "rayo", "La luz va y viene: apagones a menudo"),
            (M.Doble, "Doble o nada", "moneda", "Doble o nada: puntos dobles, pero la sala aguanta la mitad"),
        };
        public static M Activos;
        public static bool Hay(M m) => (Activos & m) != 0;

        /// <summary>Uno al azar en los turnos normales (lo elige el anfitrión).</summary>
        public static bool Sorpresa { get => PlayerPrefs.GetInt("Taller.op.sorpresa", 0) == 1; set => PlayerPrefs.SetInt("Taller.op.sorpresa", value ? 1 : 0); }

        public static float FactorPuntos => (Hay(M.Doble) ? 2f : 1f) * (Hay(M.Prisas) ? 1.25f : 1f);
        public static float FactorCaida => Hay(M.Doble) ? 2f : 1f;
        public static float RitmoCargado => Hay(M.Pesado) ? 0.78f : 1f;
        public static float Luz(NivelDef n) => Hay(M.Noche) ? Mathf.Min(n.luz, 0.42f) : n.luz;

        /// <summary>El turno con las reglas puestas (una copia: el de verdad no se toca).</summary>
        public static NivelDef Aplicar(NivelDef n)
        {
            if (Activos == M.Nada) return n;
            var c = Object.Instantiate(n); c.hideFlags = HideFlags.HideAndDontSave;
            c.luz = Luz(n);
            if (Hay(M.Goteras)) c.intervaloFuga = Entre(c.intervaloFuga, 24f);
            if (Hay(M.Cables)) c.intervaloCables = Entre(c.intervaloCables, 16f);
            if (Hay(M.Apagones)) c.intervaloApagon = Entre(c.intervaloApagon, 65f);
            if (Hay(M.Prisas)) { c.intervaloInicial *= 0.75f; c.intervaloFinal *= 0.75f; c.maxSimultaneas += 2; }
            return c;
        }
        static float Entre(float tiene, float quiero) => tiene > 0 ? Mathf.Min(tiene, quiero) : quiero;

        public static M AlAzar(System.Random r, int cuantos)
        {
            var m = M.Nada; int puestos = 0;
            while (puestos < cuantos) { var x = Todos[r.Next(Todos.Length)].m; if ((m & x) == 0) { m |= x; puestos++; } }
            return m;
        }
        public static string Texto(M cuales)
        {
            var l = new List<string>(); foreach (var x in Todos) if ((cuales & x.m) != 0) l.Add(x.efecto);
            return string.Join("\n", l);
        }
    }

    public partial class GestorPartida
    {
        // ------------------------------------------------------------------ los turnos que no están en la lista
        public const int IndiceInfinito = 103, IndiceReto = 104, IndiceRelajado = 105;
        static NivelDef nivelInfinito, nivelReto, nivelRelajado;
        static int diaReto;

        static NivelDef Especial(string nombre, string descripcion)
        {
            var n = ScriptableObject.CreateInstance<NivelDef>();
            n.hideFlags = HideFlags.HideAndDontSave; n.name = n.nombre = nombre; n.descripcion = descripcion;
            return n;
        }

        public static NivelDef NivelInfinito
        {
            get
            {
                if (nivelInfinito) return nivelInfinito;
                var n = nivelInfinito = Especial("Turno infinito", "Sin hora de salida: se acaba cuando la sala no puede más.");
                n.novedades = "No hay reloj que valga: el turno sigue hasta que la sala llega a 0 %. Cada minuto se rompe todo un poco más deprisa.";
                n.duracion = 36000; n.intervaloInicial = 8f; n.intervaloFinal = 1.9f; n.maxSimultaneas = 12;
                n.intervaloApagon = 110; n.intervaloFuga = 60; n.intervaloCables = 55; n.intervaloMisiones = 40;
                n.examen = n.pizarra = false;
                n.estrella1 = 1500; n.estrella2 = 3500; n.estrella3 = 6000;
                return n;
            }
        }
        public static NivelDef NivelRelajado
        {
            get
            {
                if (nivelRelajado) return nivelRelajado;
                var n = nivelRelajado = Especial("Turno tranquilo", "Pocas averías y la sala no se cae nunca. Da la mitad de dinero.");
                n.duracion = 480; n.intervaloInicial = 15f; n.intervaloFinal = 10f; n.maxSimultaneas = 4; n.intervaloMisiones = 60;
                n.jefe = n.examen = n.simulacro = n.pizarra = false;
                n.estrella1 = 500; n.estrella2 = 900; n.estrella3 = 1400;
                return n;
            }
        }
        /// <summary>Hoy, contado en días (hora universal: cambia a la vez para todo el mundo).</summary>
        public static int Hoy => (int)(System.DateTime.UtcNow.Date - new System.DateTime(2026, 1, 1)).TotalDays;
        /// <summary>El reto de ese día: el mismo turno y las mismas reglas para todos los que jueguen.</summary>
        public static NivelDef NivelReto(int dia)
        {
            if (nivelReto && diaReto == dia) return nivelReto;
            if (!nivelReto) nivelReto = Especial("Reto del día", "El mismo para todo el mundo, solo hoy: dos reglas raras y un récord.");
            diaReto = dia;
            var r = new System.Random(dia * 7919 + 13); var n = nivelReto;
            n.duracion = 240 + 60 * r.Next(0, 3);
            n.intervaloInicial = 6f + r.Next(0, 4); n.intervaloFinal = 2.8f + r.Next(0, 4) * 0.3f; n.maxSimultaneas = 7 + r.Next(0, 4);
            n.intervaloApagon = r.Next(2) == 0 ? 0 : 100; n.intervaloFuga = r.Next(2) == 0 ? 0 : 55; n.intervaloCables = r.Next(2) == 0 ? 0 : 45;
            n.profe = r.Next(2) == 0; n.impresora = r.Next(2) == 0; n.examen = r.Next(2) == 0; n.simulacro = false; n.pizarra = false; n.becario = r.Next(2) == 0;
            // como en los turnos de siempre (unos 3, 4,5 y 6 puntos por segundo), contando lo que dan de más las reglas
            var reglas = ReglasDelDia(dia); float da = ((reglas & Modificadores.M.Doble) != 0 ? 2f : 1f) * ((reglas & Modificadores.M.Prisas) != 0 ? 1.25f : 1f);
            int Meta(float porSegundo) => Mathf.RoundToInt(n.duracion * porSegundo * da / 50f) * 50;
            n.estrella1 = Meta(3f); n.estrella2 = Meta(4.5f); n.estrella3 = Meta(6f);
            n.novedades = Modificadores.Texto(reglas);
            return n;
        }
        public static Modificadores.M ReglasDelDia(int dia) => Modificadores.AlAzar(new System.Random(dia * 104729 + 7), 2);

        /// <summary>El reparto por la ciudad, con la furgoneta y contra el reloj. Lo lleva <see cref="Reparto"/>.</summary>
        public const int IndiceReparto = 106;
        static NivelDef nivelReparto;
        public static NivelDef NivelReparto
        {
            get
            {
                if (nivelReparto) return nivelReparto;
                var n = nivelReparto = Especial("Reparto loco", "Con la furgoneta por la ciudad: reparte piezas y arregla averías antes de que se acabe el tiempo.");
                n.duracion = Reparto.Empieza; n.intervaloMisiones = 0;
                n.jefe = n.profe = n.impresora = n.examen = n.simulacro = n.pizarra = n.becario = false;
                return n;
            }
        }
        public bool EsReparto => NivelActual && NivelActual == nivelReparto;
        public bool EsInfinito => NivelActual && NivelActual == nivelInfinito;
        public bool EsReto => NivelActual && NivelActual == nivelReto;
        public bool EsRelajado => NivelActual && NivelActual == nivelRelajado;
        static string ClaveReto(int dia) => "Reto " + dia;
        public static int RecordReto => Progreso.Record(ClaveReto(Hoy));
        public static int EstrellasReto => Progreso.Estrellas(ClaveReto(Hoy));
        /// <summary>El récord de lo que se está jugando y lo que se cobra.</summary>
        public int RecordActual => EsReto ? Progreso.Record(ClaveReto(diaReto)) : NivelActual ? Progreso.Record(NivelActual.nombre) : 0;
        public int Cobrado => EsRelajado ? Puntos / 2 : Puntos;
        public static int RecordInfinito => PlayerPrefs.GetInt("Taller.infinito.segundos", 0);

        /// <summary>Lo ganado en el turno, guardado en este ordenador (lo hacen igual el anfitrión y los demás). Devuelve si es récord.</summary>
        bool GuardarFin()
        {
            bool record;
            if (EsContrarreloj) record = Progreso.GuardarContrarreloj(DificultadPartida, Aguantado, Puntos, EstrellasFinales);
            else if (EsTutorial || EsPropHunt || EsReparto || !NivelActual) return false;
            else if (EsInfinito)
            {
                Progreso.GuardarResultado(NivelActual.nombre, Puntos, 0);
                int s = Mathf.FloorToInt(Aguantado);
                record = s > RecordInfinito; if (record) PlayerPrefs.SetInt("Taller.infinito.segundos", s);
                if (s >= 600) Logros.Conseguir(Logros.Id.Aguante);
            }
            else if (EsReto) record = Progreso.GuardarResultado(ClaveReto(diaReto), Puntos, EstrellasFinales);
            else if (EsRelajado) record = Progreso.GuardarResultado(NivelActual.nombre, Puntos / 2, EstrellasFinales);
            else record = Progreso.GuardarResultado(NivelActual.nombre, Puntos, EstrellasFinales);
            Retos.AlAcabar(this);
            return record;
        }
    }
}
