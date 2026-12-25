// Lo básico: notas, acordes, osciladores sin dientes de sierra digitales, filtros y medida de sonoridad.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static System.Math;

namespace Musica;

public static class Dsp
{
    public const int SR = 44100;
    public static double Frec(double midi) => 440 * Pow(2, (midi - 69) / 12);
    public static double Db(double d) => Pow(10, d / 20);
    public static double EnDb(double a) => 20 * Log10(Max(a, 1e-9));
    public static double Frac(double x) => x - Floor(x);
    public static double Mezcla(double a, double b, double k) => a + (b - a) * k;
    public static double Suave(double k) { k = Clamp(k, 0, 1); return k * k * (3 - 2 * k); }
    /// Interpola una curva dada como parejas x, y.
    public static double Curva(double x, params double[] p)
    {
        if (x <= p[0]) return p[1];
        for (int i = 2; i < p.Length; i += 2) if (x <= p[i]) return Mezcla(p[i - 1], p[i + 1], (x - p[i - 2]) / Max(1e-9, p[i] - p[i - 2]));
        return p[^1];
    }

    static readonly int[] Grado = { 9, 11, 0, 2, 4, 5, 7 };   // A B C D E F G
    static int Clase(string s, ref int i)
    {
        int n = Grado[char.ToUpperInvariant(s[i++]) - 'A'];
        while (i < s.Length && (s[i] == '#' || s[i] == 'b')) n += s[i++] == '#' ? 1 : -1;
        return n;
    }
    /// "F#4" → 66
    public static double Midi(string s) { int i = 0; int n = Clase(s, ref i); return n + 12 * (int.Parse(s.Substring(i)) + 1); }

    static readonly Dictionary<string, int[]> Tipos = new()
    {
        [""] = new[] { 0, 4, 7 }, ["m"] = new[] { 0, 3, 7 }, ["7"] = new[] { 0, 4, 7, 10 }, ["m7"] = new[] { 0, 3, 7, 10 }, ["maj7"] = new[] { 0, 4, 7, 11 },
        ["6"] = new[] { 0, 4, 7, 9 }, ["m6"] = new[] { 0, 3, 7, 9 }, ["9"] = new[] { 0, 4, 10, 14 }, ["m9"] = new[] { 0, 3, 10, 14 }, ["maj9"] = new[] { 0, 4, 11, 14 },
        ["sus4"] = new[] { 0, 5, 7 }, ["sus2"] = new[] { 0, 2, 7 }, ["add9"] = new[] { 0, 4, 7, 14 }, ["dim"] = new[] { 0, 3, 6 },
        ["7#9"] = new[] { 0, 4, 10, 15 }, ["7#5"] = new[] { 0, 4, 8, 10 }, ["7b9"] = new[] { 0, 4, 10, 13 }, ["13"] = new[] { 0, 4, 10, 21 }, ["5"] = new[] { 0, 7 },
    };
    /// Notas de un acorde metidas en la octava que empieza en «bajo»: así las voces apenas se mueven de un acorde a otro.
    public static List<double> Acorde(string s, double bajo)
    {
        int i = 0, raiz = Clase(s, ref i); var r = new List<double>();
        foreach (var iv in Tipos[s.Substring(i)])
        {
            double n = raiz + iv;
            while (n < bajo) n += 12;
            while (n >= bajo + 12) n -= 12;
            r.Add(n);
        }
        r.Sort(); return r;
    }

    // ---- osciladores (con el escalón redondeado, para que no chirríen arriba) ----
    static double Blep(double t, double dt)
    {
        if (t < dt) { t /= dt; return t + t - t * t - 1; }
        if (t > 1 - dt) { t = (t - 1) / dt; return t * t + t + t + 1; }
        return 0;
    }
    public static double Sierra(double ph, double dt) => 2 * ph - 1 - Blep(ph, dt);
    public static double Pulso(double ph, double dt, double w) => (ph < w ? 1 : -1) + Blep(ph, dt) - Blep(Frac(ph + 1 - w), dt) - (2 * w - 1);
    public static double Tri(double ph) => ph < 0.5 ? 4 * ph - 1 : 3 - 4 * ph;

    /// Lee un bucle en una posición con decimales.
    public static double Lee(float[] x, double p)
    {
        int n = x.Length; double f = Floor(p); int i = (int)(((long)f % n + n) % n); double k = p - f;
        return x[i] * (1 - k) + x[i + 1 == n ? 0 : i + 1] * k;
    }
}

/// Filtro de estado variable: aguanta que se le mueva el corte.
public struct Svf
{
    double a, b;
    public double Lp, Bp, Hp;
    public void Paso(double x, double fc, double q)
    {
        x += 1e-18;   // en silencio, los números casi cero hacen que el procesador vaya cien veces más lento
        double g = Tan(PI * Clamp(fc, 10, Dsp.SR * 0.45) / Dsp.SR), k = 1 / q, a1 = 1 / (1 + g * (g + k)), a2 = g * a1, a3 = g * a2;
        double v3 = x - b, v1 = a1 * a + a2 * v3, v2 = b + a2 * a + a3 * v3;
        a = 2 * v1 - a; b = 2 * v2 - b; Lp = v2; Bp = v1 * k; Hp = x - k * v1 - v2;
    }
}

public struct Biquad
{
    double b0, b1, b2, a1, a2, z1, z2;
    public double Paso(double x) { x += 1e-18; double y = b0 * x + z1; z1 = b1 * x - a1 * y + z2; z2 = b2 * x - a2 * y; return y; }
    static Biquad De(double b0, double b1, double b2, double a0, double a1, double a2) => new() { b0 = b0 / a0, b1 = b1 / a0, b2 = b2 / a0, a1 = a1 / a0, a2 = a2 / a0 };
    static void W(double f, double q, out double c, out double al) { double w = 2 * PI * Min(f, Dsp.SR * 0.48) / Dsp.SR; c = Cos(w); al = Sin(w) / (2 * q); }
    public static Biquad Lp(double f, double q = 0.7071) { W(f, q, out double c, out double al); return De((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + al, -2 * c, 1 - al); }
    public static Biquad Hp(double f, double q = 0.7071) { W(f, q, out double c, out double al); return De((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + al, -2 * c, 1 - al); }
    public static Biquad Bp(double f, double q) { W(f, q, out double c, out double al); return De(al, 0, -al, 1 + al, -2 * c, 1 - al); }
    public static Biquad Pico(double f, double q, double db) { W(f, q, out double c, out double al); double A = Pow(10, db / 40); return De(1 + al * A, -2 * c, 1 - al * A, 1 + al / A, -2 * c, 1 - al / A); }
    public static Biquad Alto(double f, double db)
    {
        W(f, 0.7071, out double c, out double al); double A = Pow(10, db / 40), s = 2 * Sqrt(A) * al;
        return De(A * (A + 1 + (A - 1) * c + s), -2 * A * (A - 1 + (A + 1) * c), A * (A + 1 + (A - 1) * c - s), A + 1 - (A - 1) * c + s, 2 * (A - 1 - (A + 1) * c), A + 1 - (A - 1) * c - s);
    }
    public static Biquad Bajo(double f, double db)
    {
        W(f, 0.7071, out double c, out double al); double A = Pow(10, db / 40), s = 2 * Sqrt(A) * al;
        return De(A * (A + 1 - (A - 1) * c + s), 2 * A * (A - 1 - (A + 1) * c), A * (A + 1 - (A - 1) * c - s), A + 1 + (A - 1) * c + s, -2 * (A - 1 + (A + 1) * c), A + 1 + (A - 1) * c - s);
    }
}

/// Sonoridad según la ITU-R BS.1770 (la que usan las radios), en un bucle cerrado.
public static class Medir
{
    public static double Lufs(float[] L, float[] R)
    {
        int n = L.Length, SR = Dsp.SR; var e = new double[n];
        foreach (var x in new[] { L, R })
        {
            var a = Biquad.Alto(1500, 4); var b = Biquad.Hp(38, 0.5);
            for (int i = Max(0, n - SR); i < n; i++) b.Paso(a.Paso(x[i]));   // los filtros llegan con el final del bucle ya dentro
            for (int i = 0; i < n; i++) { double y = b.Paso(a.Paso(x[i])); e[i] += y * y; }
        }
        int bl = (int)(0.4 * SR), paso = bl / 4; var m = new List<double>(); var ac = new double[n + 1];
        for (int i = 0; i < n; i++) ac[i + 1] = ac[i] + e[i];
        for (int i = 0; i < n; i += paso) { int f = i + bl; m.Add((f <= n ? ac[f] - ac[i] : ac[n] - ac[i] + ac[f - n]) / bl); }
        double Lk(double p) => -0.691 + 10 * Log10(p + 1e-15);
        var v = m.Where(p => Lk(p) > -70).ToList(); if (v.Count == 0) return -99;
        double um = Lk(v.Average()) - 10; v = v.Where(p => Lk(p) > um).ToList();
        return Lk(v.Average());
    }
    /// Reparto por bandas en dB respecto al total: <60, 60-250, 250-500, 500-2k, 2-6k, >6k
    public static double[] Bandas(float[] L, float[] R)
    {
        double[] f = { 60, 250, 500, 2000, 6000 }; var s = new double[6];
        foreach (var x in new[] { L, R })
        {
            var a = new Biquad[5]; var b = new Biquad[5];
            for (int k = 0; k < 5; k++) { a[k] = Biquad.Lp(f[k], 0.541); b[k] = Biquad.Lp(f[k], 1.307); }
            for (int i = 0; i < x.Length; i++)
            {
                double ant = 0;
                for (int k = 0; k < 5; k++) { double y = b[k].Paso(a[k].Paso(x[i])), d = y - ant; s[k] += d * d; ant = y; }
                double r = x[i] - ant; s[5] += r * r;
            }
        }
        double t = s.Sum(); return s.Select(v => 10 * Log10(v / t + 1e-12)).ToArray();
    }
}

public static class Wav
{
    public static void Escribe(string ruta, float[] l, float[] r)
    {
        using var w = new BinaryWriter(File.Create(ruta)); int n = l.Length, by = n * 6; var az = new Random(7);
        w.Write("RIFF"u8); w.Write(36 + by); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)2);
        w.Write(Dsp.SR); w.Write(Dsp.SR * 6); w.Write((short)6); w.Write((short)24); w.Write("data"u8); w.Write(by);
        for (int i = 0; i < n; i++) { Muestra(w, l[i], az); Muestra(w, r[i], az); }
    }
    static void Muestra(BinaryWriter w, float x, Random az)
    {
        int v = (int)Clamp(Round(x * 8388607.0 + az.NextDouble() - az.NextDouble()), -8388608, 8388607);
        w.Write((byte)v); w.Write((byte)(v >> 8)); w.Write((byte)(v >> 16));
    }
}
