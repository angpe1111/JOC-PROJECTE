// musica x --afina: mide cuánto se desvía cada instrumento de su nota, en centésimas de semitono.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using static Musica.Ins;

namespace Musica;

public static class Afina
{
    static double Fuerza(float[] x, int a, int b, double f) { double w = 2 * PI * f / Dsp.SR, c = 0, s = 0; for (int i = a; i < b; i++) { double h = 0.5 - 0.5 * Cos(2 * PI * (i - a) / (b - a)); c += x[i] * h * Cos(w * i); s += x[i] * h * Sin(w * i); } return Sqrt(c * c + s * s); }
    static double Error(float[] x, double f)
    {
        int a = (int)(0.12 * Dsp.SR), b = Min(x.Length, (int)(0.62 * Dsp.SR)); double mejor = -1, donde = 0;
        for (int c = -90; c <= 90; c += 3) { double g = f * Pow(2, c / 1200.0), s = 0; for (int k = 1; k <= 4; k++) if (g * k < 12000) s += Fuerza(x, a, b, g * k) / Sqrt(k); if (s > mejor) { mejor = s; donde = c; } }
        return donde;
    }
    public static void Todo()
    {
        Az = new Random(5); var l = new List<(string, Func<double, double, double, float[]>, int[])>
        {
            ("cuerda banjo", Cuerda(0.82, 0.55, 0.12, 0.15), new[] { 55, 62, 69, 76 }), ("cuerda ukelele", Cuerda(0.55, 0.6, 0.18, 0.5), new[] { 60, 67, 72 }), ("cuerda nylon", Cuerda(0.66, 1.3, 0.13, 0.22, 0.05), new[] { 40, 52, 64, 76 }), ("twang", Cuerda(0.72, 2.6, 0.11, 0.25), new[] { 52, 59, 71 }), ("balalaica", Cuerda(0.78, 0.7, 0.13, 0.15, 0.05), new[] { 69, 74, 82 }),
            ("bajo dedo", BajoDedo(), new[] { 33, 40, 48 }), ("contrabajo", Contrabajo(), new[] { 36, 43, 50 }), ("tuba", Tuba, new[] { 31, 38, 43 }), ("bajo sinte", BajoSinte(), new[] { 33, 38, 50 }),
            ("piano", Piano, new[] { 57, 69, 81 }), ("piano eléctrico", PianoElectrico, new[] { 57, 64, 72 }), ("órgano", Organo(), new[] { 57, 69 }), ("marimba", Marimba, new[] { 65, 77 }), ("campanita", Campanita, new[] { 76, 88 }), ("cristal", Cristal, new[] { 65, 77 }),
            ("metal", Metal(), new[] { 55, 67, 76 }), ("sordina", Sordina, new[] { 67, 76 }), ("acordeón", Acordeon, new[] { 62, 74 }), ("tenora", Cobla(1100, 0.01), new[] { 65, 77 }), ("flabiol", Flabiol, new[] { 84, 89 }), ("saxo", Saxo, new[] { 57, 64, 69, 76 }),
            ("chip", Chip(), new[] { 60, 76 }), ("robot", Robot("oa"), new[] { 53, 62 }), ("pellizco", Pellizco(1200, 6500, 0.3, 1.5, 0.8), new[] { 64, 76 }),
        };
        foreach (var (n, i, ms) in l) Console.WriteLine($"{n,-16} " + string.Join("  ", ms.Select(m => { double e = Error(i(Dsp.Frec(m), 0.75, 1), Dsp.Frec(m)); return $"{m}:{e,4:0}{(Abs(e) > 12 ? " <<<" : "")}"; })));
        double[] F(double m, int k) => Enumerable.Repeat(Dsp.Frec(m), k).ToArray(); int nn = (int)(0.75 * Dsp.SR); var uno = Enumerable.Repeat(1.0, nn).ToArray(); var q = Enumerable.Range(0, nn).Select(i => i / (double)Dsp.SR).ToArray();
        foreach (var (n, v, ms) in new (string, Func<double[], double[], double[], float[]>, int[])[] { ("silbido", Silbido(), new[] { 72, 84 }), ("uau", Uau(_ => 900), new[] { 40, 60 }), ("808", Ocho(), new[] { 29, 36 }), ("solista", Solista(), new[] { 64, 77 }) })
            Console.WriteLine($"{n,-16} " + string.Join("  ", ms.Select(m => { double e = Error(v(F(m, nn), uno, q), Dsp.Frec(m)); return $"{m}:{e,4:0}{(Abs(e) > 12 ? " <<<" : "")}"; })));
        var ss = Supersierra()(new List<double> { 69 }, 0.7, 1, 0); Console.WriteLine($"supersierra      69:{Error(ss.Item1, 440),4:0}");
    }
}
