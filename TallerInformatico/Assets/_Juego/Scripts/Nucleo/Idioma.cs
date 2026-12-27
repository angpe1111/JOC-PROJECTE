using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Idiomas del juego. El texto se escribe en castellano en el código y se traduce al dibujarlo:
    /// primero se busca la frase entera; si no está, se prueba con las plantillas ("¡FUEGO en {0}! Trae el extintor"),
    /// traduciendo también lo que va dentro (nombres de piezas, averías...). Las líneas se traducen por separado.
    /// El árabe se une (formas de las letras) y se ordena de derecha a izquierda, porque la interfaz no lo hace sola.
    /// Las frases están en <see cref="Traducciones"/>.
    /// </summary>
    public static class Idioma
    {
        public static readonly string[] Codigos = { "es", "ca", "en", "uk", "ar" };
        public static readonly string[] NombresPropios = { "Castellano", "Català", "English", "Українська", "العربية" };

        /// <summary>Índice del idioma elegido (0 = castellano, por defecto).</summary>
        public static int Actual
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("Taller.op.idioma", 0), 0, Codigos.Length - 1);
            set
            {
                value = Mathf.Clamp(value, 0, Codigos.Length - 1);
                if (value == Actual) return;
                PlayerPrefs.SetInt("Taller.op.idioma", value); PlayerPrefs.Save();
                cache.Clear(); Version++;
            }
        }
        /// <summary>¿El idioma elegido se escribe de derecha a izquierda? (árabe)</summary>
        public static bool DerechaAIzquierda => Codigos[Actual] == "ar";

        /// <summary>Cambia cada vez que se elige otro idioma (los textos 3D se vuelven a traducir).</summary>
        public static int Version { get; private set; }

        static Dictionary<string, string[]> exactas;
        static List<(Regex rx, string[] fila, int args)> plantillas;
        static readonly Dictionary<string, string> cache = new Dictionary<string, string>();

        static void Preparar()
        {
            if (exactas != null) return;
            exactas = new Dictionary<string, string[]>();
            plantillas = new List<(Regex, string[], int)>();
            foreach (var f in Traducciones.Filas)
            {
                if (f[0].Contains("{0}"))
                {
                    int n = 0; while (f[0].Contains("{" + n + "}")) n++;
                    var patron = "^" + Regex.Escape(f[0]) + "$";
                    for (int i = n - 1; i >= 0; i--) patron = patron.Replace(Regex.Escape("{" + i + "}"), "(?<a" + i + ">.+?)");   // de mayor a menor: {10} antes que {1}
                    plantillas.Add((new Regex(patron, RegexOptions.Singleline | RegexOptions.CultureInvariant), f, n));
                }
                else exactas[f[0]] = f;
            }
            // primero las más concretas (más texto fijo)
            plantillas.Sort((a, b) => Fijo(b.fila[0]).CompareTo(Fijo(a.fila[0])));
        }
        static int Fijo(string s) => Regex.Replace(s, @"\{\d\}", "").Length;

        /// <summary>Texto en el idioma elegido (listo para dibujar).</summary>
        public static string T(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            int idioma = Actual;
            if (idioma == 0) return Arabe.Tiene(s) ? Arabe.Mostrar(s) : s;
            if (cache.TryGetValue(s, out var r)) return r;
            Preparar();
            r = Traducir(s, idioma, 0);
            if (Codigos[idioma] == "ar") r = Arabe.Mostrar(r);
            if (cache.Count > 4000) cache.Clear();   // los textos con números cambian mucho
            cache[s] = r;
            return r;
        }

        /// <summary>Lo que va antes de los dos puntos, ya traducido: «Subidón: quien repara...» se queda en «Subidón».</summary>
        public static string Titular(string s)
        {
            int idioma = Actual;
            if (idioma != 0) { Preparar(); s = Traducir(s, idioma, 0); }
            int c = s.IndexOf(':');
            if (c > 0) s = s.Substring(0, c);
            return Arabe.Tiene(s) ? Arabe.Mostrar(s) : s;
        }

        /// <summary>Con formato: T("Hola {0}", nombre).</summary>
        public static string T(string plantilla, params object[] args) => T(string.Format(plantilla, args));

        static string Traducir(string s, int idioma, int nivel)
        {
            if (string.IsNullOrEmpty(s) || nivel > 6) return s;
            if (exactas.TryGetValue(s, out var f)) return Elegir(f, idioma, s);
            // varias líneas: cada una por su lado
            if (s.IndexOf('\n') >= 0)
            {
                var lineas = s.Split('\n');
                for (int i = 0; i < lineas.Length; i++) lineas[i] = Traducir(lineas[i], idioma, nivel + 1);
                return string.Join("\n", lineas);
            }
            // espacios de los lados (frases que se pegan a otras)
            var limpio = s.Trim();
            if (limpio.Length != s.Length && limpio.Length > 0)
            {
                int ini = s.IndexOf(limpio[0]);
                return s.Substring(0, ini) + Traducir(limpio, idioma, nivel + 1) + s.Substring(ini + limpio.Length);
            }
            foreach (var (rx, fila, n) in plantillas)
            {
                var m = rx.Match(s);
                if (!m.Success) continue;
                var destino = Elegir(fila, idioma, fila[0]);
                var sb = new StringBuilder(destino);
                for (int i = n - 1; i >= 0; i--) sb.Replace("{" + i + "}", Traducir(m.Groups["a" + i].Value, idioma, nivel + 1));
                return sb.ToString();
            }
            return s;
        }

        static string Elegir(string[] fila, int idioma, string siFalta) =>
            idioma < fila.Length && !string.IsNullOrEmpty(fila[idioma]) ? fila[idioma] : siFalta;
    }

    /// <summary>
    /// Árabe para una interfaz que escribe de izquierda a derecha: cambia cada letra por su forma unida
    /// (inicial, media, final o aislada) y da la vuelta al texto, dejando números y letras latinas en su orden.
    /// </summary>
    public static class Arabe
    {
        // letra -> formas (aislada, final, inicial, media); con solo 2, no se une con la siguiente
        static readonly Dictionary<char, int[]> formas = new Dictionary<char, int[]>
        {
            { 'ء', new[] { 0xFE80 } },
            { 'آ', new[] { 0xFE81, 0xFE82 } }, { 'أ', new[] { 0xFE83, 0xFE84 } }, { 'ؤ', new[] { 0xFE85, 0xFE86 } },
            { 'إ', new[] { 0xFE87, 0xFE88 } }, { 'ئ', new[] { 0xFE89, 0xFE8A, 0xFE8B, 0xFE8C } }, { 'ا', new[] { 0xFE8D, 0xFE8E } },
            { 'ب', new[] { 0xFE8F, 0xFE90, 0xFE91, 0xFE92 } }, { 'ة', new[] { 0xFE93, 0xFE94 } },
            { 'ت', new[] { 0xFE95, 0xFE96, 0xFE97, 0xFE98 } }, { 'ث', new[] { 0xFE99, 0xFE9A, 0xFE9B, 0xFE9C } },
            { 'ج', new[] { 0xFE9D, 0xFE9E, 0xFE9F, 0xFEA0 } }, { 'ح', new[] { 0xFEA1, 0xFEA2, 0xFEA3, 0xFEA4 } },
            { 'خ', new[] { 0xFEA5, 0xFEA6, 0xFEA7, 0xFEA8 } }, { 'د', new[] { 0xFEA9, 0xFEAA } }, { 'ذ', new[] { 0xFEAB, 0xFEAC } },
            { 'ر', new[] { 0xFEAD, 0xFEAE } }, { 'ز', new[] { 0xFEAF, 0xFEB0 } },
            { 'س', new[] { 0xFEB1, 0xFEB2, 0xFEB3, 0xFEB4 } }, { 'ش', new[] { 0xFEB5, 0xFEB6, 0xFEB7, 0xFEB8 } },
            { 'ص', new[] { 0xFEB9, 0xFEBA, 0xFEBB, 0xFEBC } }, { 'ض', new[] { 0xFEBD, 0xFEBE, 0xFEBF, 0xFEC0 } },
            { 'ط', new[] { 0xFEC1, 0xFEC2, 0xFEC3, 0xFEC4 } }, { 'ظ', new[] { 0xFEC5, 0xFEC6, 0xFEC7, 0xFEC8 } },
            { 'ع', new[] { 0xFEC9, 0xFECA, 0xFECB, 0xFECC } }, { 'غ', new[] { 0xFECD, 0xFECE, 0xFECF, 0xFED0 } },
            { 'ـ', new[] { 0x0640, 0x0640, 0x0640, 0x0640 } },
            { 'ف', new[] { 0xFED1, 0xFED2, 0xFED3, 0xFED4 } }, { 'ق', new[] { 0xFED5, 0xFED6, 0xFED7, 0xFED8 } },
            { 'ك', new[] { 0xFED9, 0xFEDA, 0xFEDB, 0xFEDC } }, { 'ل', new[] { 0xFEDD, 0xFEDE, 0xFEDF, 0xFEE0 } },
            { 'م', new[] { 0xFEE1, 0xFEE2, 0xFEE3, 0xFEE4 } }, { 'ن', new[] { 0xFEE5, 0xFEE6, 0xFEE7, 0xFEE8 } },
            { 'ه', new[] { 0xFEE9, 0xFEEA, 0xFEEB, 0xFEEC } }, { 'و', new[] { 0xFEED, 0xFEEE } },
            { 'ى', new[] { 0xFEEF, 0xFEF0 } }, { 'ي', new[] { 0xFEF1, 0xFEF2, 0xFEF3, 0xFEF4 } },
        };
        static bool EsLetra(char c) => formas.ContainsKey(c);
        static bool Diacritico(char c) => c >= 'ً' && c <= 'ْ';
        static bool UneSiguiente(char c) => formas.TryGetValue(c, out var f) && f.Length == 4;
        static bool EsArabe(char c) => (c >= '؀' && c <= 'ۿ') || (c >= 'ﹰ' && c <= '﻿');

        public static bool Tiene(string s) { foreach (var c in s) if (c >= '؀' && c <= 'ۿ') return true; return false; }

        /// <summary>¿Queda alguna letra por unir? Un texto que ya ha pasado por aquí solo conserva sus tildes y signos, y no hay que darle la vuelta otra vez.</summary>
        static bool SinUnir(string s) { foreach (var c in s) if (c != 'ـ' && EsLetra(c)) return true; return false; }

        /// <summary>Formas unidas y orden visual, línea a línea.</summary>
        public static string Mostrar(string s)
        {
            if (string.IsNullOrEmpty(s) || !Tiene(s) || !SinUnir(s)) return s;
            var lineas = s.Split('\n');
            for (int i = 0; i < lineas.Length; i++) lineas[i] = Ordenar(Unir(lineas[i]));
            return string.Join("\n", lineas);
        }

        static string Unir(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!EsLetra(c)) { sb.Append(c); continue; }
                int a = i - 1; while (a >= 0 && Diacritico(s[a])) a--;
                bool antes = a >= 0 && UneSiguiente(s[a]);
                int d = i + 1; while (d < s.Length && Diacritico(s[d])) d++;
                char sig = d < s.Length ? s[d] : '\0';
                // lam + alef: ligadura
                if (c == 'ل' && (sig == 'ا' || sig == 'أ' || sig == 'إ' || sig == 'آ'))
                {
                    int bas = sig == 'آ' ? 0xFEF5 : sig == 'أ' ? 0xFEF7 : sig == 'إ' ? 0xFEF9 : 0xFEFB;
                    sb.Append((char)(antes ? bas + 1 : bas));
                    i = d;
                    continue;
                }
                bool despues = EsLetra(sig) && sig != 'ء';
                var f = formas[c];
                int forma;
                if (f.Length == 1) forma = 0;
                else if (f.Length == 2) forma = antes ? 1 : 0;
                else forma = antes && despues ? 3 : antes ? 1 : despues ? 2 : 0;
                sb.Append((char)f[forma]);
            }
            return sb.ToString();
        }

        /// <summary>Da la vuelta a la línea; los tramos de números o letras latinas se quedan como están.</summary>
        static string Ordenar(string s)
        {
            var tramos = new List<string>();
            int i = 0;
            while (i < s.Length)
            {
                bool ltr = char.IsLetterOrDigit(s[i]) && !EsArabe(s[i]);
                int j = i;
                if (ltr)
                {
                    // un tramo latino puede llevar dentro espacios, puntos, guiones... si sigue habiendo latino después
                    while (j < s.Length && !EsArabe(s[j]))
                    {
                        if (!char.IsLetterOrDigit(s[j]))
                        {
                            // solo se siguen por signos que van dentro de nombres y números (no paréntesis)
                            if (" .,-:/%×_'+".IndexOf(s[j]) < 0) break;
                            int k = j; while (k < s.Length && " .,-:/%×_'+".IndexOf(s[k]) >= 0) k++;
                            if (k >= s.Length || !char.IsLetterOrDigit(s[k]) || EsArabe(s[k])) break;
                        }
                        j++;
                    }
                    tramos.Add(s.Substring(i, j - i));
                }
                else
                {
                    while (j < s.Length && !(char.IsLetterOrDigit(s[j]) && !EsArabe(s[j]))) j++;
                    var c = s.Substring(i, j - i).ToCharArray();
                    System.Array.Reverse(c);
                    for (int k = 0; k < c.Length; k++)
                        c[k] = c[k] == '(' ? ')' : c[k] == ')' ? '(' : c[k] == '[' ? ']' : c[k] == ']' ? '[' : c[k] == '«' ? '»' : c[k] == '»' ? '«' : c[k];
                    tramos.Add(new string(c));
                }
                i = j;
            }
            tramos.Reverse();
            return string.Concat(tramos);
        }
    }
}
