// Todos los sonidos salen de aquí, calculados muestra a muestra: ni samples ni grabaciones de nadie.
// Los de percusión son fuerza → sonido; los de notas, (frecuencia, segundos, fuerza) → sonido; las voces continuas las usa Tema.Linea.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;

namespace Musica;

public static partial class Ins
{
    const int SR = Dsp.SR;
    [ThreadStatic] public static Random Az;
    static double Ruido() => Az.NextDouble() * 2 - 1;
    static double Var(double k) => 1 + (Az.NextDouble() - 0.5) * 2 * k;

    static float[] Hace(double seg, Func<double, double> f)
    {
        int n = Max(64, (int)(seg * SR)); var x = new float[n];
        for (int i = 0; i < n; i++) x[i] = (float)f(i / (double)SR);
        return Cola(x);
    }
    static float[] Cola(float[] x, double seg = 0.006) { int n = Min(x.Length, (int)(seg * SR)); for (int i = 0; i < n; i++) x[x.Length - 1 - i] *= i / (float)n; return x; }
    static float[] Iguala(float[] x, double v) { float p = 1e-6f; foreach (var s in x) p = Max(p, Abs(s)); float k = (float)(v / p); for (int i = 0; i < x.Length; i++) x[i] *= k; return x; }
    static float[] Filtra(float[] x, params Biquad[] fs) { for (int k = 0; k < fs.Length; k++) { var b = fs[k]; for (int i = 0; i < x.Length; i++) x[i] = (float)b.Paso(x[i]); } return x; }
    /// Ataque, caída hasta lo que se sostiene y suelta.
    public static double Env(double t, double dur, double a, double d, double s, double r)
    {
        double V(double u) => u < a ? u / a : s + (1 - s) * Exp(-(u - a) / (d / 3));
        return t <= dur ? V(t) : V(dur) * Exp(-(t - dur) / (r / 3));
    }

    // ------------------------------------------------------------------ percusión
    public static Func<double, float[]> Bombo(double f = 50, double alto = 180, double cae = 0.026, double dura = 0.28, double clic = 0.3, double fuerza = 1.5) => v =>
    {
        double ph = 0, ant = 0, n = 1 / Tanh(fuerza);
        return Hace(dura * 1.7 + 0.03, t =>
        {
            ph += (f + alto * Exp(-t / cae)) / SR; double e = t < 0.025 ? 1 : Exp(-(t - 0.025) / (dura * 0.4)), r = Ruido(), c = (r - ant) * Exp(-t / 0.0022) * clic; ant = r;
            return v * (Tanh(fuerza * Sin(2 * PI * ph) * e) * n + c);
        });
    };
    public static Func<double, float[]> Caja(double tono = 185, double cola = 0.16, double ruido = 0.75, double agudo = 4200) => v =>
    {
        double p1 = 0, p2 = 0, k = Var(0.015); var hp = Biquad.Hp(700); var pk = Biquad.Pico(agudo, 0.8, 5); var lp = Biquad.Lp(11500);
        return Hace(cola * 2.4 + 0.05, t =>
        {
            double g = tono * k * (1 + 0.55 * Exp(-t / 0.011)); p1 += g / SR; p2 += g * 1.79 / SR;
            double cuerpo = Sin(2 * PI * p1) * Exp(-t / 0.055) * 0.95 + Sin(2 * PI * p2) * Exp(-t / 0.032) * 0.4;
            double r = lp.Paso(pk.Paso(hp.Paso(Ruido()))) * (Exp(-t / (cola * 0.42)) + 0.5 * Exp(-t / 0.012)) * ruido;
            return v * Tanh(1.3 * (cuerpo + r)) * 0.85;
        });
    };
    /// Palmada (con la carrerilla de las cajas de ritmo). tono: agudo o sordo.
    public static Func<double, float[]> Palmada(double tono = 1250, double cola = 0.11, int golpes = 4, double q = 0.9) => v =>
    {
        var bp = Biquad.Bp(tono * Var(0.05), q); var b2 = Biquad.Bp(tono * 2.3, 1.1); double sep = 0.0105 * Var(0.1);
        return Hace(cola * 3 + golpes * sep, t =>
        {
            double e = 0; for (int i = 0; i < golpes; i++) { double u = t - i * sep; if (u >= 0) e = Max(e, Exp(-u / (i == golpes - 1 ? cola * 0.45 : 0.0035))); }
            double r = Ruido(); return v * (bp.Paso(r) * 2.4 + b2.Paso(r) * 1.1) * e;
        });
    };
    public static Func<double, float[]> Chasquido(double tono = 2300) => v =>
    {
        var a = Biquad.Bp(tono * Var(0.04), 4); var b = Biquad.Bp(tono * 0.56, 5); var c = Biquad.Hp(3500);
        return Hace(0.12, t => { double r = Ruido(), e = (t < 0.007 ? 0.35 * Exp(-t / 0.002) : 0) + (t >= 0.007 ? Exp(-(t - 0.007) / 0.014) : 0); return v * (a.Paso(r) * 4 + b.Paso(r) * 2.4 + c.Paso(r) * 0.25) * e; });
    };
    static readonly double[] Metalico = { 1, 1.4827, 1.8003, 2.5460, 2.6303, 3.8967 };
    /// Charles. cola 0.03 cerrado, 0.25 abierto.
    public static Func<double, float[]> Charles(double cola = 0.035, double corte = 7200, double metal = 0.55) => v =>
    {
        var hp = Biquad.Hp(corte, 0.9); var h2 = Biquad.Hp(corte * 0.8); var ph = Metalico.Select(_ => Az.NextDouble()).ToArray(); double f0 = 330 * Var(0.02), c = cola * Var(0.12);
        return Hace(c * 4 + 0.01, t =>
        {
            double m = 0; for (int i = 0; i < 6; i++) { double dt = f0 * Metalico[i] / SR; ph[i] = Dsp.Frac(ph[i] + dt); m += Dsp.Pulso(ph[i], dt, 0.5); }
            return v * h2.Paso(hp.Paso(m / 3 * metal + Ruido() * (1 - metal))) * Exp(-t / c) * Min(1, t / 0.0006);
        });
    };
    public static Func<double, float[]> Plato(double cola = 0.9, double corte = 3600) => v =>
    {
        var hp = Biquad.Hp(corte); var pk = Biquad.Pico(6500, 0.7, 4); var f = Enumerable.Range(0, 14).Select(_ => 2600 + 8500 * Az.NextDouble()).ToArray(); var p = f.Select(_ => Az.NextDouble() * 6.28).ToArray();
        return Hace(cola * 3.2, t => { double m = 0; for (int i = 0; i < f.Length; i++) m += Sin(p[i] + 2 * PI * f[i] * t); return v * pk.Paso(hp.Paso(Ruido() * 0.75 + m * 0.07)) * (0.45 * Exp(-t / cola) + 0.55 * Exp(-t / (cola * 0.18))) * Min(1, t / 0.001); });
    };
    /// Plato al revés: crece hasta el golpe.
    public static Func<double, float[]> PlatoReves(double seg = 0.9) => v => { var x = Plato(seg * 0.5)(v); var y = new float[(int)(seg * SR)]; for (int i = 0; i < y.Length; i++) y[y.Length - 1 - i] = x[Min(i, x.Length - 1)]; return Cola(y, 0.004); };
    public static Func<double, float[]> Maraca(double cola = 0.045, double tono = 6800, double ataque = 0.012) => v => { var b = Biquad.Bp(tono, 0.8); var h = Biquad.Hp(3000); return Hace(cola * 4 + ataque, t => v * h.Paso(b.Paso(Ruido())) * 2 * (t < ataque ? t / ataque : Exp(-(t - ataque) / cola))); };
    public static Func<double, float[]> Pandereta(double cola = 0.07) => v =>
    {
        var f = Enumerable.Range(0, 9).Select(_ => 4800 + 6500 * Az.NextDouble()).ToArray(); var h = Biquad.Hp(4200);
        return Hace(cola * 4, t => { double m = 0; foreach (var g in f) m += Sin(2 * PI * g * t); double e = Exp(-t / cola) + 0.7 * (t > 0.016 ? Exp(-(t - 0.016) / (cola * 0.7)) : 0); return v * (m * 0.1 + h.Paso(Ruido()) * 0.5) * e * Min(1, t / 0.002); });
    };
    public static Func<double, float[]> Tom(double f, double cola = 0.2, double ruido = 0.12) => v => { double ph = 0; var lp = Biquad.Lp(2600); return Hace(cola * 3, t => { ph += f * (1 + 0.6 * Exp(-t / 0.03)) / SR; return v * (Sin(2 * PI * ph) * Exp(-t / cola) + lp.Paso(Ruido()) * ruido * 3 * Exp(-t / 0.02)); }); };
    public static Func<double, float[]> Conga(double f, bool seca = false) => v => { double ph = 0; var b = Biquad.Bp(f * 5.5, 1.4); double c = seca ? 0.035 : 0.13; return Hace(c * 5, t => { ph += f * (1 + 0.12 * Exp(-t / 0.012)) / SR; return v * (Sin(2 * PI * ph) * Exp(-t / c) + 0.35 * Sin(2 * PI * ph * 1.62) * Exp(-t / (c * 0.4)) + b.Paso(Ruido()) * (seca ? 2.6 : 0.9) * Exp(-t / 0.008)); }); };
    public static Func<double, float[]> CajonGrave() => v => { double ph = 0; var lp = Biquad.Lp(900); return Hace(0.42, t => { ph += (62 + 46 * Exp(-t / 0.018)) / SR; return v * (Sin(2 * PI * ph) * Exp(-t / 0.095) + lp.Paso(Ruido()) * 1.3 * Exp(-t / 0.011)); }); };
    public static Func<double, float[]> CajonAgudo() => v => { double ph = 0; var b = Biquad.Bp(2400, 0.7); var h = Biquad.Hp(3200); return Hace(0.24, t => { ph += (215 + 60 * Exp(-t / 0.01)) / SR; double r = Ruido(); return v * (Sin(2 * PI * ph) * 0.55 * Exp(-t / 0.03) + b.Paso(r) * 1.5 * Exp(-t / 0.013) + h.Paso(r) * 0.5 * Exp(-t / 0.05)); }); };
    public static Func<double, float[]> Cencerro(double f = 562) => v => { double a = 0, b = 0; var bp = Biquad.Bp(f * 3.1, 0.9); return Hace(0.4, t => { double d1 = f / SR, d2 = f * 1.483 / SR; a = Dsp.Frac(a + d1); b = Dsp.Frac(b + d2); return v * bp.Paso(Dsp.Pulso(a, d1, 0.5) + Dsp.Pulso(b, d2, 0.5)) * (0.6 * Exp(-t / 0.018) + 0.4 * Exp(-t / 0.085)); }); };
    public static Func<double, float[]> Madera(double f = 1150, double cola = 0.022) => v => { double k = Var(0.01); var b = Biquad.Bp(f * 2.2, 2); return Hace(cola * 6, t => v * (Sin(2 * PI * f * k * t) * Exp(-t / cola) + 0.45 * Sin(2 * PI * f * 2.41 * k * t) * Exp(-t / (cola * 0.5)) + b.Paso(Ruido()) * Exp(-t / 0.003))); };
    public static Func<double, float[]> Castanuela() => v => { double f = 1750 * Var(0.06); var a = Biquad.Bp(f, 6); var b = Biquad.Bp(f * 1.75, 6); return Hace(0.07, t => { double r = Ruido(); return v * (a.Paso(r) * 5 + b.Paso(r) * 3.4) * (Exp(-t / 0.006) + (t > 0.009 ? 0.6 * Exp(-(t - 0.009) / 0.007) : 0)); }); };
    /// Taconazo en un tablao: madera hueca, golpe grave y chasquido del clavo.
    public static Func<double, float[]> Tacon(bool punta = false) => v => { double ph = 0, f = punta ? 170 : 112; var b = Biquad.Bp(punta ? 1500 : 850, 1.2); var h = Biquad.Hp(3000); return Hace(0.22, t => { ph += f * (1 + 0.5 * Exp(-t / 0.008)) / SR; double r = Ruido(); return v * (Sin(2 * PI * ph) * Exp(-t / 0.035) + b.Paso(r) * 2.6 * Exp(-t / 0.014) + h.Paso(r) * 0.5 * Exp(-t / 0.003)); }); };
    public static Func<double, float[]> Tambori() => v => { double ph = 0; var h = Biquad.Hp(2400); return Hace(0.22, t => { ph += (392 + 130 * Exp(-t / 0.007)) / SR; return v * (Sin(2 * PI * ph) * Exp(-t / 0.042) + 0.4 * Sin(2 * PI * ph * 1.59) * Exp(-t / 0.02) + h.Paso(Ruido()) * 0.7 * Exp(-t / 0.004)); }); };
    public static Func<double, float[]> Timbal(double f) => v => { double p = 0; var lp = Biquad.Lp(900); return Hace(1.4, t => { p += f * (1 + 0.03 * Exp(-t / 0.05)) / SR; return v * (Sin(2 * PI * p) * Exp(-t / 0.42) + 0.5 * Sin(2 * PI * p * 1.5) * Exp(-t / 0.26) + 0.28 * Sin(2 * PI * p * 1.99) * Exp(-t / 0.16) + lp.Paso(Ruido()) * 0.9 * Exp(-t / 0.012)); }); };

    // ------------------------------------------------------------------ bajos
    public static Func<double, double, double, float[]> BajoSinte(double corte = 420, double env = 1500, double cae = 0.16, double q = 1.3, double fuerza = 1.5, double sub = 0.6, double cuadrada = 0.4, double suelta = 0.05) => (f, dur, v) =>
    {
        Svf a = new(), b = new(); double p = Az.NextDouble(), p2 = Az.NextDouble(), ps = 0, n = 1 / Tanh(fuerza);
        return Hace(dur + suelta * 2, t =>
        {
            double d = f / SR, d2 = f * 1.0035 / SR; p = Dsp.Frac(p + d); p2 = Dsp.Frac(p2 + d2); ps += d;
            double x = (1 - cuadrada) * Dsp.Sierra(p, d) + cuadrada * Dsp.Pulso(p2, d2, 0.5), fc = corte + env * v * Exp(-t / cae);
            a.Paso(x, fc, 0.7); b.Paso(a.Lp, fc, q);
            return v * Tanh(fuerza * (b.Lp * 0.75 + sub * Sin(2 * PI * ps))) * n * Env(t, dur, 0.003, 0.3, 0.8, suelta);
        });
    };
    /// Cuerda pulsada (Karplus-Strong afinado). brillo 0-1, cola = segundos que tarda en apagarse, pua = dónde se pulsa.
    public static Func<double, double, double, float[]> Cuerda(double brillo = 0.5, double cola = 2, double pua = 0.2, double blando = 0.4, double tapa = 0.09) => (f, dur, v) =>
    {
        double D = SR / f, s = 0.5 * (1 - brillo), total = D - s; int m = (int)Floor(total - 0.3); double fr = total - m, c = (1 - fr) / (1 + fr);
        int n = (int)((dur + tapa * 1.2) * SR); var y = new float[Max(n, 64)]; var ex = new double[(int)D + 2]; double lp = 0, k = Clamp(blando - 0.25 * (v - 1), 0, 0.92);
        for (int i = 0; i < ex.Length; i++) { lp += (Ruido() - lp) * (1 - k); ex[i] = lp; }
        int off = Max(1, (int)(D * pua)); double med = 0; var e2 = new double[ex.Length]; for (int i = 0; i < ex.Length; i++) { e2[i] = ex[i] - ex[(i - off + ex.Length) % ex.Length]; med += e2[i]; } med /= ex.Length;
        double r1 = Pow(10, -3 / (f * cola)), r2 = Pow(10, -3 / (f * tapa)), ax = 0, ay = 0, ant = 0; var d = new double[m + 1]; int w = 0;
        for (int i = 0; i < y.Length; i++)
        {
            double o = d[w], z = c * o + ax - c * ay; ax = o; ay = z;                       // retardo con decimales
            double g = (i < dur * SR ? r1 : r2) * ((1 - s) * z + s * ant); ant = z;         // lo que pierde en cada vuelta
            double x = g + (i < e2.Length ? e2[i] - med : 0); d[w] = x; if (++w >= m) w = 0; y[i] = (float)x;
        }
        return Cola(Iguala(y, v));
    };
    /// Bajo eléctrico con los dedos: cuerda más el grave firme.
    public static Func<double, double, double, float[]> BajoDedo(double brillo = 0.45, double cola = 2.2) => (f, dur, v) =>
    {
        var x = Filtra(Cuerda(brillo, cola, 0.24, 0.72, 0.07)(f, dur, v), Biquad.Lp(2300)); double p = 0;
        for (int i = 0; i < x.Length; i++) { double t = i / (double)SR; p += f / SR; x[i] = (float)Tanh(x[i] * 0.85 + 0.55 * v * Sin(2 * PI * p) * Env(t, dur, 0.006, 1.2, 0.45, 0.07)); }
        return Cola(x);
    };
    public static Func<double, double, double, float[]> Contrabajo(double cola = 0.9) => (f, dur, v) =>
    {
        var x = Filtra(Cuerda(0.25, cola, 0.3, 0.82, 0.08)(f, dur, v), Biquad.Lp(1400), Biquad.Pico(180, 1, 3)); double p = 0; var lp = Biquad.Lp(1100);
        for (int i = 0; i < x.Length; i++) { double t = i / (double)SR; p += f * (1 + 0.012 * Exp(-t / 0.05)) / SR; x[i] = (float)(x[i] * 0.7 + v * (0.8 * Sin(2 * PI * p) * Exp(-t / (cola * 0.35)) * Env(t, dur, 0.004, 1, 0.8, 0.08) + lp.Paso(Ruido()) * 0.22 * Exp(-t / 0.012))); }
        return Cola(x);
    };
    public static float[] Tuba(double f, double dur, double v)
    {
        double[] p = new double[9]; var lp = Biquad.Lp(1500);
        return Hace(dur + 0.09, t =>
        {
            double e = Env(t, dur, 0.028, 0.25, 0.72, 0.08), x = 0;
            for (int k = 1; k <= 8; k++) { p[k] += f * k * (1 - 0.03 * Exp(-t / 0.02)) / SR; x += Sin(2 * PI * p[k]) * Pow(k, -0.55 - 1.1 * (1 - e)) * (k == 1 ? 0.8 : 1); }
            return v * lp.Paso(Tanh(x * 0.55) + Ruido() * 0.05 * Exp(-t / 0.03)) * e;
        });
    }

    // ------------------------------------------------------------------ teclas y láminas
    public static float[] PianoElectrico(double f, double dur, double v) => Hace(dur + 0.12, t =>
    {
        double w = 2 * PI * f * t, e = Env(t, dur, 0.002, 1.8, 0.12, 0.12), m = 0.9 * v * Exp(-t / 0.35) + 0.12, tin = Sin(w * 14) * Exp(-t / 0.05) * 0.55 * v;
        return v * e * (0.8 * Sin(w + m * Sin(w)) + 0.22 * Sin(w + tin) + 0.1 * Sin(2 * w) * Exp(-t / 0.25)) * 0.8;
    });
    public static float[] Piano(double f, double dur, double v)
    {
        int np = (int)Min(14, 15000 / f); var fr = new double[np + 1]; var a = new double[np + 1]; var tau = new double[np + 1]; var hb = Biquad.Bp(Min(f * 6, 3800), 0.6);
        for (int k = 1; k <= np; k++) { fr[k] = f * k * Sqrt(1 + 0.00035 * k * k); a[k] = Pow(k, -0.85 - 0.5 * (1.2 - v)) * Abs(Sin(PI * k * 0.121)) * 2.4; tau[k] = 1.5 * Pow(261 / f, 0.5) / (1 + 0.32 * k); }
        return Hace(dur + 0.14, t =>
        {
            double x = 0; for (int k = 1; k <= np; k++) x += a[k] * (Sin(2 * PI * fr[k] * t) + 0.8 * Sin(2 * PI * fr[k] * 1.0007 * t + k)) * (0.6 * Exp(-t / (tau[k] * 0.35)) + 0.4 * Exp(-t / tau[k]));
            return v * (x * 0.3 + hb.Paso(Ruido()) * 0.5 * Exp(-t / 0.006)) * Min(1, t / 0.0015) * (t < dur ? 1 : Exp(-(t - dur) / 0.045));
        });
    }
    /// barras: 16', 5 1/3', 8', 4', 2 2/3', 2', 1 1/3', 1'
    public static Func<double, double, double, float[]> Organo(string barras = "88640040") { double[] r = { 0.5, 1.5, 1, 2, 3, 4, 6, 8 }; return (f, dur, v) => { double c = Az.NextDouble(); return Hace(dur + 0.03, t => { double x = 0; for (int i = 0; i < 8; i++) if (barras[i] > '0' && f * r[i] < 12000) x += Pow(2, (barras[i] - '8') / 2.0) * Sin(2 * PI * (f * r[i] * t + c * i)); return v * (x * 0.3 + Ruido() * 0.12 * Exp(-t / 0.003)) * Env(t, dur, 0.004, 1, 1, 0.025); }); }; }
    public static float[] Marimba(double f, double dur, double v) { var lp = Biquad.Lp(1500); double b = 0.36 * Pow(330 / f, 0.55); return Hace(Max(0.35, b * 3.2), t => v * (Sin(2 * PI * f * t) * Exp(-t / b) + 0.32 * v * Sin(2 * PI * f * 3.93 * t) * Exp(-t / (b * 0.28)) + 0.11 * v * Sin(2 * PI * f * 9.4 * t) * Exp(-t / (b * 0.1)) + lp.Paso(Ruido()) * 0.25 * Exp(-t / 0.004)) * Min(1, t / 0.0008)); }
    public static float[] Campanita(double f, double dur, double v) => Hace(1.5, t => v * 0.8 * (Sin(2 * PI * f * t) * Exp(-t / 0.42) + 0.42 * Sin(2 * PI * f * 2.756 * t) * Exp(-t / 0.2) + 0.16 * Sin(2 * PI * f * 5.404 * t) * Exp(-t / 0.07)) * Min(1, t / 0.0006));
    /// Cristal: FM con la moduladora alta que se apaga enseguida.
    public static float[] Cristal(double f, double dur, double v) => Hace(Max(dur, 0.25) + 0.7, t => { double w = 2 * PI * f * t; return v * 0.8 * (Sin(w + 1.6 * v * Exp(-t / 0.12) * Sin(w * 3.0)) * Exp(-t / 0.33) + 0.3 * Sin(w * 2 + 0.8 * Exp(-t / 0.05) * Sin(w * 7)) * Exp(-t / 0.16)) * Min(1, t / 0.0012); });

    // ------------------------------------------------------------------ vientos y lengüetas
    /// Metal: se abre con el ataque, como si soplara de verdad.
    public static Func<double, double, double, float[]> Metal(double abre = 7, double ataque = 0.03, double vib = 0.006, double tope = 6500) => (f, dur, v) =>
    {
        double[] p = { Az.NextDouble(), Az.NextDouble() }, des = { 1 - 0.0022, 1 + 0.0024 }; Svf a = new(), b = new(); var fo = Biquad.Pico(1300, 1, 4); var hp = Biquad.Hp(140);
        return Hace(dur + 0.09, t =>
        {
            double e = Env(t, dur, ataque, 0.16, 0.74, 0.07), afi = 1 - 0.028 * Exp(-t / 0.022) + vib * Dsp.Suave((t - 0.18) / 0.2) * Sin(2 * PI * 5.4 * t), x = 0;
            for (int i = 0; i < 2; i++) { double d = f * afi * des[i] / SR; p[i] = Dsp.Frac(p[i] + d); x += Dsp.Sierra(p[i], d); }
            double fc = Min(tope, f * (1.2 + abre * v * e * e * (1 + 0.5 * Exp(-t / 0.05)))); a.Paso(x * 0.5 + Ruido() * 0.02, fc, 0.8); b.Paso(a.Lp, fc * 1.3, 0.7);
            return v * hp.Paso(fo.Paso(b.Lp)) * e;
        });
    };
    /// Trompeta con sordina: la misma, metida en una lata.
    public static float[] Sordina(double f, double dur, double v) => Iguala(Filtra(Metal(9, 0.02, 0.008, 7500)(f, dur, 1), Biquad.Hp(700), Biquad.Pico(1900, 2.2, 11), Biquad.Pico(3300, 3, 5)), v);
    public static float[] Acordeon(double f, double dur, double v)
    {
        double[] p = { Az.NextDouble(), Az.NextDouble(), Az.NextDouble() }, r = { 1, 1.0052, 0.5 }, g = { 0.5, 0.5, 0.3 }; var lp = Biquad.Lp(4300); var pk = Biquad.Pico(1700, 0.9, 4); var hp = Biquad.Hp(170);
        return Hace(dur + 0.06, t => { double x = 0; for (int i = 0; i < 3; i++) { double d = f * r[i] / SR; p[i] = Dsp.Frac(p[i] + d); x += g[i] * (0.55 * Dsp.Pulso(p[i], d, 0.28) + 0.45 * Dsp.Sierra(p[i], d)); } return v * hp.Paso(pk.Paso(lp.Paso(x))) * Env(t, dur, 0.022, 0.2, 0.85, 0.045) * 0.8; });
    }
    /// Tenora y tible: caña doble, nasales y con mucho vibrato.
    public static Func<double, double, double, float[]> Cobla(double formante = 1150, double vib = 0.009) => (f, dur, v) =>
    {
        double p = Az.NextDouble(); var a = Biquad.Pico(formante, 2.4, 11); var b = Biquad.Pico(formante * 2.35, 3, 8); var lp = Biquad.Lp(6200); var hp = Biquad.Hp(280);
        return Iguala(Hace(dur + 0.07, t => { double af = 1 - 0.02 * Exp(-t / 0.018) + vib * Dsp.Suave((t - 0.09) / 0.12) * Sin(2 * PI * 5.8 * t), d = f * af / SR; p = Dsp.Frac(p + d); return lp.Paso(b.Paso(a.Paso(hp.Paso(Dsp.Pulso(p, d, 0.17) + Ruido() * 0.03)))) * Env(t, dur, 0.02, 0.14, 0.8, 0.055); }), v);
    };
    public static float[] Flabiol(double f, double dur, double v) { double p = 0; var b = Biquad.Bp(f * 1.02, 6); return Hace(dur + 0.05, t => { p += f * (1 + 0.012 * Exp(-t / 0.012) + 0.004 * Sin(2 * PI * 6 * t)) / SR; return v * (Sin(2 * PI * p) + 0.28 * Sin(4 * PI * p) + 0.12 * Sin(6 * PI * p) + b.Paso(Ruido()) * (0.25 + 1.4 * Exp(-t / 0.012))) * Env(t, dur, 0.012, 0.1, 0.8, 0.04) * 0.7; }); }
    public static float[] Saxo(double f, double dur, double v)
    {
        double p = Az.NextDouble(), g = 0; Svf a = new(); var f1 = Biquad.Pico(620, 1.6, 7); var f2 = Biquad.Pico(1550, 2, 7); var f3 = Biquad.Pico(2900, 2.5, 5); var hp = Biquad.Hp(130);
        return Hace(dur + 0.07, t =>
        {
            double e = Env(t, dur, 0.022, 0.2, 0.8, 0.06), af = 1 - 0.055 * Exp(-t / 0.03) + 0.007 * Dsp.Suave((t - 0.15) / 0.15) * Sin(2 * PI * 5.2 * t), d = f * af / SR; p = Dsp.Frac(p + d);
            g += (Ruido() - g) * 0.02; double gr = 1 + 0.35 * (v - 0.6) * Sin(2 * PI * 88 * t) + g;   // el gruñido
            a.Paso(0.6 * Dsp.Sierra(p, d) + 0.4 * Dsp.Pulso(p, d, 0.3) + Ruido() * 0.05, Min(6500, 700 + f * 5.5 * v * e), 0.9);
            return v * 0.55 * Tanh(1.3 * hp.Paso(f3.Paso(f2.Paso(f1.Paso(a.Lp))))) * e * gr;
        });
    }

    // ------------------------------------------------------------------ sintetizadores
    public static Func<double, double, double, float[]> Chip(double ancho = 0.25, double cae = 0.22, double queda = 0.45, double vib = 0.006) => (f, dur, v) =>
    { double p = 0; return Hace(dur + 0.01, t => { double d = f * (1 + vib * Dsp.Suave((t - 0.12) / 0.1) * Sin(2 * PI * 6.5 * t)) / SR; p = Dsp.Frac(p + d); double e = Round(15 * Env(t, dur, 0.001, cae, queda, 0.008)) / 15; return v * 0.6 * Dsp.Pulso(p, d, ancho) * e; }); };
    public static float[] ChipBajo(double f, double dur, double v) { double p = 0; return Hace(dur + 0.006, t => { p = Dsp.Frac(p + f / SR); return v * Round(Dsp.Tri(p) * 7.5) / 7.5 * (t < dur ? 1 : 0); }); }
    public static Func<double, float[]> ChipRuido(double cola, int salto) => v => { double s = 0; int k = 0; return Hace(cola * 4, t => { if (k++ % salto == 0) s = Az.Next(2) * 2 - 1; return v * s * 0.6 * Round(15 * Exp(-t / cola)) / 15; }); };
    /// Pellizco de sintetizador (sierra con el filtro que se cierra).
    public static Func<double, double, double, float[]> Pellizco(double corte = 500, double env = 4500, double cae = 0.09, double q = 1.4, double cola = 0.3) => (f, dur, v) =>
    { Svf a = new(), b = new(); double p = Az.NextDouble(), p2 = Az.NextDouble(); return Hace(Min(dur, cola * 2) + 0.08, t => { double d = f * 1.003 / SR, d2 = f * 0.997 / SR; p = Dsp.Frac(p + d); p2 = Dsp.Frac(p2 + d2); double fc = corte + env * v * Exp(-t / cae); a.Paso(0.5 * (Dsp.Sierra(p, d) + Dsp.Sierra(p2, d2)), fc, 0.8); b.Paso(a.Lp, fc, q); return v * b.Lp * Env(t, Min(dur, cola * 2), 0.002, cola * 2, 0.1, 0.07); }); };

    /// Junta varias notas en estéreo: cada una con su retraso, su volumen y su sitio.
    public static (float[], float[]) Junta(params (float[] x, double seg, double gan, double pan)[] v)
    {
        int n = v.Max(a => a.x.Length + (int)(a.seg * SR)); float[] l = new float[n], r = new float[n];
        foreach (var a in v) { int o = (int)(a.seg * SR); double g = (Clamp(a.pan, -1, 1) + 1) * PI / 4; float gl = (float)(a.gan * Cos(g) * 1.4142), gr = (float)(a.gan * Sin(g) * 1.4142); for (int i = 0; i < a.x.Length; i++) { l[o + i] += a.x[i] * gl; r[o + i] += a.x[i] * gr; } }
        return (l, r);
    }
    /// Acorde entero de golpe con el instrumento que sea, abierto en estéreo.
    public static Func<List<double>, double, double, int, (float[], float[])> Bloque(Func<double, double, double, float[]> ins, double abre = 0.4) =>
        (ns, dur, v, _) => Junta(ns.Select((m, i) => (ins(Dsp.Frec(m), dur, v), 0.0, 1 / Sqrt(ns.Count), ns.Count < 2 ? 0 : abre * (2.0 * i / (ns.Count - 1) - 1))).ToArray());
    /// Rasgueo: los golpes fuertes bajan y los flojos suben. Dobla la nota de arriba una octava por debajo si hace falta cuerpo.
    public static Func<List<double>, double, double, int, (float[], float[])> Rasgueo(Func<double, double, double, float[]> cuerda, double ms = 11, double abre = 0.35, bool grave = false) => (ns, dur, v, _) =>
    {
        var m = new List<double>(ns); if (grave) m.Insert(0, ns[0] - 12); m.Add(ns[0] + 12); if (v < 0.9) m = m.Skip(m.Count / 3).Reverse().ToList();
        return Junta(m.Select((x, i) => (cuerda(Dsp.Frec(x), dur, v * Var(0.1)), i * ms / 1000 * Var(0.2), 0.55, abre * (2.0 * i / Max(1, m.Count - 1) - 1))).ToArray());
    };
    /// Siete sierras desafinadas por nota.
    public static Func<List<double>, double, double, int, (float[], float[])> Supersierra(double corte = 1200, double env = 5000, double cae = 0.25, double ataque = 0.004, double queda = 0.8, double suelta = 0.1, double abre = 0.14) => (ns, dur, v, _) =>
    {
        int n = (int)((dur + suelta * 1.6) * SR); float[] L = new float[n], R = new float[n]; double[] des = { -1, -0.62, -0.28, 0, 0.3, 0.6, 1 }; int m = ns.Count * 7; double[] d = new double[m], p = new double[m], gl = new double[m], gr = new double[m];
        for (int i = 0; i < m; i++) { d[i] = Dsp.Frec(ns[i / 7] + des[i % 7] * abre) / SR; p[i] = Az.NextDouble(); double a = (des[(i * 3 + i / 7) % 7] * 0.85 + 1) * PI / 4; gl[i] = Cos(a) * (i % 7 == 3 ? 1 : 0.7); gr[i] = Sin(a) * (i % 7 == 3 ? 1 : 0.7); }
        Svf l1 = new(), l2 = new(), r1 = new(), r2 = new(); double k = v * 0.5 / Sqrt(m);
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)SR, x = 0, y = 0; for (int j = 0; j < m; j++) { p[j] += d[j]; if (p[j] >= 1) p[j] -= 1; double s = Dsp.Sierra(p[j], d[j]); x += s * gl[j]; y += s * gr[j]; }
            double fc = corte + env * Exp(-t / cae), e = Env(t, dur, ataque, cae * 2, queda, suelta) * k; l1.Paso(x, fc, 0.75); l2.Paso(l1.Lp, fc, 0.8); r1.Paso(y, fc, 0.75); r2.Paso(r1.Lp, fc, 0.8);
            L[i] = (float)(l2.Lp * e); R[i] = (float)(r2.Lp * e);
        }
        return (Cola(L), Cola(R));
    };
    /// Colchón de cuerdas: entra y sale despacio.
    public static Func<List<double>, double, double, int, (float[], float[])> Colchon(double corte = 1500, double ataque = 0.25, double suelta = 0.4, double abre = 0.1) => Supersierra(corte, 0, 1, ataque, 1, suelta, abre);
}
