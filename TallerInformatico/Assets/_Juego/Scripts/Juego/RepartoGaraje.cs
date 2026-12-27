using System.Collections.Generic;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Lo que queda de un reparto para el siguiente: las mejoras de la furgoneta (se pagan con el dinero del juego), el nivel de repartidor
    /// con lo que va desbloqueando para tunearla, y los tres retos que hay siempre en marcha. Todo se guarda en este ordenador;
    /// en red, cada uno enseña su furgoneta y las mejoras que cuentan son las mejores del equipo.
    /// </summary>
    public static class RepartoGaraje
    {
        // ================================================================ mejoras
        public const int Motor = 0, Turbo = 1, Ruedas = 2, Parachoques = 3, Mejoras = 4, Tope = 5;
        public static readonly string[] Nombres = { "Motor", "Depósito de turbo", "Ruedas", "Parachoques" };
        public static readonly string[] Iconos = { "rayo", "turbo", "derrape", "escudo" };
        public static readonly string[] Que = { "Más velocidad y mejor salida", "Caben más turbos y se llenan antes", "Gira mejor y derrapar da más turbo", "Aguanta golpes sin perder la cadena" };
        static readonly int[] precios = { 200, 400, 700, 1100, 1600 };
        public static int Nivel(int m) => Mathf.Clamp(PlayerPrefs.GetInt("Taller.reparto.mejora." + m, 0), 0, Tope);
        /// <summary>Lo que cuesta la siguiente (0 = ya está al máximo).</summary>
        public static int Precio(int m) { int n = Nivel(m); return n >= Tope ? 0 : precios[n]; }
        public static bool Comprar(int m)
        {
            int p = Precio(m); if (p == 0 || Progreso.Dinero < p) return false; Progreso.Dinero -= p; PlayerPrefs.SetInt("Taller.reparto.mejora." + m, Nivel(m) + 1); PlayerPrefs.Save(); return true;
        }

        // ================================================================ nivel de repartidor
        public static int Xp => PlayerPrefs.GetInt("Taller.reparto.xp", 0);
        static int Pide(int nivel) => nivel == 1 ? 140 : 160 + 90 * nivel;
        public static int NivelCon(int xp, out float parte) { int n = 1; while (xp >= Pide(n)) { xp -= Pide(n); n++; } parte = xp / (float)Pide(n); return n; }
        public static int MiNivel => NivelCon(Xp, out _);
        public static void SumarXp(int n) { PlayerPrefs.SetInt("Taller.reparto.xp", Xp + Mathf.Max(0, n)); }

        // ================================================================ lo que se le pone
        public class Adorno { public int clase, cual, nivel; public string nombre, icono; public Color color; }
        public const int Techo = 0, Humo = 1, Claxon = 2;
        static Color H(int h) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f);
        public static readonly Adorno[] Adornos =
        {
            new Adorno { clase = Techo, cual = 0, nivel = 1, nombre = "Sin nada", icono = "cruz", color = H(0x9FB0B5) },
            new Adorno { clase = Techo, cual = 1, nivel = 2, nombre = "Sirena", icono = "sirena", color = H(0xE8412F) },
            new Adorno { clase = Techo, cual = 2, nivel = 4, nombre = "Patito de goma", icono = "pato", color = H(0xFFC83C) },
            new Adorno { clase = Techo, cual = 3, nivel = 6, nombre = "Tabla de surf", icono = "surf", color = H(0x5CC1EE) },
            new Adorno { clase = Techo, cual = 4, nivel = 8, nombre = "Cuernos", icono = "cuernos", color = H(0xF0673A) },
            new Adorno { clase = Techo, cual = 5, nivel = 11, nombre = "Cohete", icono = "cohete", color = H(0x7FE7FF) },
            new Adorno { clase = Techo, cual = 6, nivel = 14, nombre = "Patata gigante", icono = "patata", color = H(0xC79A5C) },
            new Adorno { clase = Techo, cual = 7, nivel = 18, nombre = "Corona", icono = "corona", color = H(0xFFD75E) },
            new Adorno { clase = Humo, cual = 0, nivel = 1, nombre = "Humo gris", icono = "humo", color = H(0xD8D8D6) },
            new Adorno { clase = Humo, cual = 1, nivel = 3, nombre = "Humo naranja", icono = "humo", color = H(0xFF8A2A) },
            new Adorno { clase = Humo, cual = 2, nivel = 5, nombre = "Humo azul", icono = "humo", color = H(0x4CA8FF) },
            new Adorno { clase = Humo, cual = 3, nivel = 9, nombre = "Humo verde", icono = "humo", color = H(0x5BE08A) },
            new Adorno { clase = Humo, cual = 4, nivel = 13, nombre = "Humo de colores", icono = "humo", color = H(0xF27FA6) },
            new Adorno { clase = Claxon, cual = 0, nivel = 1, nombre = "Bocina", icono = "bocina", color = H(0xF7F0DC) },
            new Adorno { clase = Claxon, cual = 1, nivel = 2, nombre = "Pato", icono = "pato", color = H(0xFFC83C) },
            new Adorno { clase = Claxon, cual = 2, nivel = 7, nombre = "Trombón", icono = "bocina", color = H(0xE0A84A) },
            new Adorno { clase = Claxon, cual = 3, nivel = 12, nombre = "Alarma", icono = "sirena", color = H(0xE8412F) },
        };
        static readonly GestorSonido.Sonido[] claxons = { GestorSonido.Sonido.Bocina, GestorSonido.Sonido.Cuac, GestorSonido.Sonido.Trombon, GestorSonido.Sonido.Alarma };
        public static GestorSonido.Sonido SonidoClaxon(int n) => claxons[Mathf.Clamp(n, 0, claxons.Length - 1)];
        public static bool Abierto(Adorno a) => MiNivel >= a.nivel;
        public static int Puesto(int clase) => PlayerPrefs.GetInt("Taller.reparto.adorno." + clase, 0);
        public static void Poner(Adorno a) { if (Abierto(a)) { PlayerPrefs.SetInt("Taller.reparto.adorno." + a.clase, a.cual); PlayerPrefs.Save(); } }
        /// <summary>Lo que se abre justo al llegar a un nivel.</summary>
        public static IEnumerable<Adorno> AlLlegar(int nivel) { foreach (var a in Adornos) if (a.nivel == nivel && nivel > 1) yield return a; }

        // ================================================================ en la furgoneta (y por la red)
        /// <summary>Niveles y adornos en un número: es lo que viaja a los demás.</summary>
        public static int Paquete() { int p = 0; for (int i = 0; i < Mejoras; i++) p |= Nivel(i) << i * 3; return p | Mathf.Clamp(Puesto(Techo), 0, 15) << 12 | Mathf.Clamp(Puesto(Humo), 0, 7) << 16 | Mathf.Clamp(Puesto(Claxon), 0, 7) << 19; }
        public static int NivelEn(int paquete, int m) => Mathf.Min(Tope, paquete >> m * 3 & 7);
        public static void Vestir(Furgo f, int paquete)
        {
            f.PonTecho(paquete >> 12 & 15); int h = paquete >> 16 & 7, c = paquete >> 19 & 7; f.HumoDeColores = h == 4; foreach (var a in Adornos) if (a.clase == Humo && a.cual == h) f.ColorHumo = new Color(a.color.r, a.color.g, a.color.b, h == 0 ? 0.42f : 0.55f); f.Claxon = claxons[Mathf.Clamp(c, 0, claxons.Length - 1)];
        }
        /// <summary>Lo que hace cada mejora. 'n' son los niveles del equipo.</summary>
        public static void Trucar(Furgo f, int motor, int turbo, int ruedas, int parachoques)
        {
            f.motorMas = 1 + 0.032f * motor; f.Deposito = 2 + (turbo + 1) / 2; f.recarga = 1 - 0.08f * turbo; f.giroMas = 1 + 0.03f * ruedas; f.agarraTurbo = 1 + 0.14f * ruedas; f.aguante = 6 + 1.7f * parachoques; f.carga = Mathf.Min(f.carga, f.Deposito);
        }

        // ================================================================ los tres retos
        public enum R { Entregas, Coches, Cadena, Loco, Rival, Derrape, Aire, Monedas, Romper, Rapidas, Averias, Centro, Euros, Bombas, Fragiles, Oro, Tiempo, Roces, Trompos, Poderes }
        class Def { public R que; public string texto, icono; public int[] metas; public bool deUna; }
        /// <summary>'deUna': cuenta lo mejor de un solo reparto; los demás van sumando de uno a otro.</summary>
        static readonly Def[] defs =
        {
            D(R.Entregas, "Haz {0} entregas", "caja", false, 10, 25, 50), D(R.Coches, "Manda a volar {0} coches", "turbo", false, 12, 35, 80), D(R.Cadena, "Encadena {0} trucos seguidos", "estrella", true, 8, 16, 28), D(R.Loco, "Entra {0} veces en modo loco", "llama", false, 2, 6, 14),
            D(R.Rival, "Embiste {0} veces a la competencia", "patata", false, 3, 8, 18), D(R.Derrape, "Derrapa {0} segundos en total", "derrape", false, 30, 80, 180), D(R.Aire, "Pasa {0} segundos en el aire", "salto", false, 10, 25, 60), D(R.Monedas, "Coge {0} monedas", "moneda", false, 60, 160, 350),
            D(R.Romper, "Rompe {0} cosas de la calle", "reciclar", false, 60, 150, 300), D(R.Rapidas, "Haz {0} entregas rapidísimas", "rayo", false, 6, 16, 35), D(R.Averias, "Arregla {0} averías", "llave", false, 3, 8, 18), D(R.Centro, "Levanta {0} veces el centro de datos", "servidor", false, 2, 4, 8),
            D(R.Euros, "Gana {0} € en un reparto", "moneda", true, 500, 900, 1500), D(R.Bombas, "Entrega {0} baterías hinchadas", "bateria", false, 2, 5, 12), D(R.Fragiles, "Entrega {0} paquetes frágiles sin un golpe", "fragil", false, 2, 5, 12), D(R.Oro, "Revienta {0} furgones de oro", "corona", false, 2, 4, 9),
            D(R.Tiempo, "Aguanta {0} segundos en un reparto", "reloj", true, 180, 300, 420), D(R.Roces, "Roza {0} coches sin tocarlos", "roce", false, 8, 24, 60), D(R.Trompos, "Haz {0} trompos en el aire", "repetir", false, 2, 6, 15), D(R.Poderes, "Coge {0} potenciadores", "rayo", false, 6, 15, 35),
        };
        static Def D(R q, string t, string i, bool una, params int[] m) => new Def { que = q, texto = t, icono = i, deUna = una, metas = m };
        public class Reto { public string texto, icono; public int va, meta, premio; public float Parte => Mathf.Clamp01(va / (float)meta); }
        const int Huecos = 3;
        static int Codigo(int i) { int c = PlayerPrefs.GetInt("Taller.reparto.reto." + i, -1); if (c >= 0 && c / 3 < defs.Length) return c; return Nuevo(i, 0); }
        static int Nuevo(int i, int grado)
        {
            // ninguno repetido, y al empezar, los más fáciles
            for (int k = 0; k < 60; k++) { int d = Random.Range(0, defs.Length); bool esta = false; for (int j = 0; j < Huecos; j++) { int c = PlayerPrefs.GetInt("Taller.reparto.reto." + j, -1); if (c >= 0 && c / 3 == d) esta = true; } if (esta) continue; int q = d * 3 + Mathf.Clamp(grado, 0, 2); PlayerPrefs.SetInt("Taller.reparto.reto." + i, q); PlayerPrefs.SetInt("Taller.reparto.va." + i, 0); return q; }
            return 0;
        }
        static int Premio(int grado) => grado == 0 ? 100 : grado == 1 ? 220 : 450;
        public static Reto Leer(int i) { int c = Codigo(i); var d = defs[c / 3]; int m = d.metas[c % 3]; return new Reto { texto = Idioma.T(d.texto, m), icono = d.icono, meta = m, va = Mathf.Min(m, PlayerPrefs.GetInt("Taller.reparto.va." + i, 0)), premio = Premio(c % 3) }; }
        /// <summary>Lo último que ha avanzado, para enseñarlo un momento al jugar.</summary>
        public static Reto Ultimo { get; private set; } public static float CuandoUltimo { get; private set; } = -99;
        /// <summary>Lo que se ha conseguido en este reparto.</summary>
        public static readonly List<Reto> Hechos = new List<Reto>();
        public static System.Action<Reto> AlConseguir;
        public static void Anotar(R que, int n = 1)
        {
            if (n <= 0) return;
            for (int i = 0; i < Huecos; i++)
            {
                int c = Codigo(i); var d = defs[c / 3]; if (d.que != que) continue; int va = PlayerPrefs.GetInt("Taller.reparto.va." + i, 0), nu = d.deUna ? Mathf.Max(va, n) : va + n, meta = d.metas[c % 3]; if (nu == va) continue; PlayerPrefs.SetInt("Taller.reparto.va." + i, nu);
                // se enseña de cuarto en cuarto, no a cada moneda
                if (nu < meta) { if (nu * 4 / meta != va * 4 / meta || meta <= 8) { Ultimo = Leer(i); CuandoUltimo = Time.time; } continue; }
                var r = Leer(i); r.va = r.meta; Hechos.Add(r); Progreso.Dinero += r.premio; SumarXp(60 + r.premio / 3); int hechos = PlayerPrefs.GetInt("Taller.reparto.retos", 0) + 1; PlayerPrefs.SetInt("Taller.reparto.retos", hechos); Nuevo(i, hechos < 4 ? 0 : hechos < 10 ? Random.Range(0, 2) : Random.Range(0, 3)); AlConseguir?.Invoke(r);
            }
        }
    }
}
