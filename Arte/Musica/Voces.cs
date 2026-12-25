// Voces (por formantes), líneas continuas, efectos y platos de DJ.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;

namespace Musica;

public static partial class Ins
{
    // ------------------------------------------------------------------ gargantas
    static (double, double, double) Vocal(char c) => c switch { 'a' => (760, 1220, 2550), 'e' => (520, 1850, 2550), 'i' => (300, 2300, 3050), 'o' => (500, 880, 2500), 'u' => (320, 800, 2350), 'l' => (380, 1250, 2750), _ => (500, 1500, 2500) };
    /// tono(t) en Hz; boca: qué vocal en cada momento; h: segundos de soplido al empezar; talla: >1 voz más pequeña.
    public static float[] Voz(double seg, Func<double, double> tono, (double t, char v)[] boca, double h = 0, double aire = 0.05, double talla = 1, Func<double, double> vol = null)
    {
        double p = Az.NextDouble(); Svf a = new(), b = new(), c = new(); var hp = Biquad.Hp(130); var lp = Biquad.Lp(7000);
        vol ??= t => Min(1, t / 0.015) * Dsp.Suave((seg - t) / (seg * 0.35));
        return Iguala(Hace(seg, t =>
        {
            int i = 0; while (i + 1 < boca.Length && t >= boca[i + 1].t) i++;
            var (x1, x2, x3) = Vocal(boca[i].v); if (i + 1 < boca.Length) { var (y1, y2, y3) = Vocal(boca[i + 1].v); double k = Dsp.Suave((t - boca[i].t) / Max(1e-3, boca[i + 1].t - boca[i].t)); x1 = Dsp.Mezcla(x1, y1, k); x2 = Dsp.Mezcla(x2, y2, k); x3 = Dsp.Mezcla(x3, y3, k); }
            double d = tono(t) / SR; p = Dsp.Frac(p + d); double voz = Dsp.Suave((t - h) / 0.02 + 0.5), s = Dsp.Sierra(p, d) * voz + Ruido() * (aire + 0.5 * (1 - voz));
            a.Paso(s, x1 * talla, 6); b.Paso(s, x2 * talla, 11); c.Paso(s, x3 * talla, 14);
            return lp.Paso(hp.Paso(a.Bp + 0.62 * b.Bp + 0.34 * c.Bp + 0.05 * s)) * vol(t);
        }), 1);
    }
    /// Un grupo gritando a la vez. que: "hey", "ole", "oh"
    public static (float[], float[]) Grito(string que = "hey", int gente = 11, double v = 1, double seg = 0.34)
    {
        var r = new List<(float[], double, double, double)>();
        for (int i = 0; i < gente; i++)
        {
            double f = (i % 3 == 0 ? 285 : 165) * Var(0.16), t = i % 3 == 0 ? 1.14 * Var(0.05) : 1.0 * Var(0.06), s = seg * Var(0.12); Func<double, double> tono = u => f * (1 + 0.22 * Exp(-Pow((u - s * 0.35) / (s * 0.3), 2)) - 0.12 * u / s);
            (double, char)[] boca = que == "ole" ? new[] { (0.0, 'o'), (s * 0.36, 'o'), (s * 0.46, 'l'), (s * 0.55, 'e'), (s, 'e') } : que == "oh" ? new[] { (0.0, 'o'), (s, 'o') } : new[] { (0.0, 'e'), (s * 0.4, 'e'), (s * 0.85, 'i') };
            r.Add((Voz(s, tono, boca, que == "hey" ? 0.05 : 0, 0.12, t), Az.NextDouble() * 0.024, v / Sqrt(gente) * 1.3, 1.7 * (Az.NextDouble() - 0.5)));
        }
        return Junta(r.ToArray());
    }
    /// Rumor de público, para el fondo.
    public static float[] Publico(double seg, Func<double, double> vol) { var a = Biquad.Bp(900, 0.6); var b = Biquad.Bp(2100, 0.8); double m = 0; return Hace(seg, t => { double r = Ruido(); m += (Ruido() - m) * 0.0006; return (a.Paso(r) + 0.5 * b.Paso(r)) * vol(t) * (1 + 14 * m); }); }
    /// Voz de robot: siempre el mismo tono y la boca a saltos.
    public static Func<double, double, double, float[]> Robot(string vocales = "oa") => (f, dur, v) =>
    {
        double p = 0, q = 0; Svf a = new(), b = new(), c = new(); int n = vocales.Length;
        return Iguala(Hace(dur + 0.02, t =>
        {
            double u = Clamp(t / dur, 0, 0.999) * n; int i = (int)u; var (x1, x2, x3) = Vocal(vocales[i]); double k = i + 1 < n ? Dsp.Suave((u - i - 0.7) / 0.3) : 0; if (k > 0) { var (y1, y2, y3) = Vocal(vocales[i + 1]); x1 = Dsp.Mezcla(x1, y1, k); x2 = Dsp.Mezcla(x2, y2, k); x3 = Dsp.Mezcla(x3, y3, k); }
            double d = f / SR, d2 = f * 1.006 / SR; p = Dsp.Frac(p + d); q = Dsp.Frac(q + d2); double s = Dsp.Sierra(p, d) + 0.7 * Dsp.Pulso(q, d2, 0.2) + 0.12 * Ruido();
            a.Paso(s, x1, 7); b.Paso(s, x2, 11); c.Paso(s, x3, 12); return (a.Bp + 0.75 * b.Bp + 0.5 * c.Bp) * Env(t, dur, 0.006, 0.3, 0.85, 0.02);
        }), v);
    };
    /// Cacareo afinado: un «co» corto, o un «cooo» que sube si la nota es larga.
    public static float[] Cacareo(double f, double dur, double v)
    {
        bool largo = dur > 0.3; double s = largo ? Min(dur, 0.5) : Min(dur, 0.13);
        var x = Voz(s, t => largo ? f * Dsp.Curva(t / s, 0, 0.72, 0.18, 1, 0.55, 1.03, 1, 0.8) * (1 + 0.03 * Sin(2 * PI * 15 * t) * Dsp.Suave(t / s * 2 - 0.4)) : f * Dsp.Curva(t / s, 0, 0.8, 0.3, 1.04, 1, 0.82),
            largo ? new[] { (0.0, 'o'), (s * 0.3, 'a'), (s, 'e') } : new[] { (0.0, 'o'), (s, 'o') }, 0.004, 0.1, 1.55, t => Min(1, t / 0.004) * Dsp.Suave((s - t) / (s * 0.6)));
        var h = Biquad.Bp(2600, 1.5); for (int i = 0; i < Min(x.Length, 700); i++) x[i] += (float)(h.Paso(Ruido()) * 1.6 * Exp(-i / 130.0));   // la «c»
        for (int i = 0; i < x.Length; i++) x[i] *= (float)v; return x;
    }
    public static float[] Relincho(double v) => Array.ConvertAll(Voz(0.95, t => 900 * Dsp.Curva(t / 0.95, 0, 0.75, 0.12, 1.25, 0.4, 1.05, 1, 0.42) * (1 + 0.09 * Sin(2 * PI * (13 - 4 * t) * t)), new[] { (0.0, 'i'), (0.3, 'e'), (0.95, 'u') }, 0.02, 0.3, 1.3, t => Min(1, t / 0.03) * Dsp.Suave((0.95 - t) / 0.4) * (0.72 + 0.28 * Sin(2 * PI * (13 - 4 * t) * t))), s => s * (float)v);

    // ------------------------------------------------------------------ líneas continuas: frecuencia, volumen y segundos desde el ataque
    static Func<double[], double[], double[], float[]> Sigue(Func<Func<double, double, double, double>> hace) => (f, a, q) => { var g = hace(); var x = new float[f.Length]; for (int i = 0; i < x.Length; i++) x[i] = (float)g(f[i], a[i], q[i]); return x; };
    public static Func<double[], double[], double[], float[]> Silbido(double vib = 0.011) => Sigue(() =>
    {
        double p = 0, r = 0, n = 0; Svf b = new();
        return (f, a, q) => { r += 5.6 / SR; double g = f * (1 + vib * Dsp.Suave((q - 0.1) / 0.18) * Sin(2 * PI * r)); p += g / SR; b.Paso(Ruido(), g, 14); n += (Ruido() - n) * 0.003; return a * (Sin(2 * PI * p) * (1 + 1.2 * n) + 0.05 * Sin(4 * PI * p) + b.Bp * 0.5); };
    });
    /// Bajo que resbala, con la boca de un sintetizador que hace «uau». boca(tiempo en segundos) = corte
    public static Func<double[], double[], double[], float[]> Uau(Func<double, double> corte, double q0 = 3.2, double fuerza = 1.8) => Sigue(() =>
    {
        double p = 0, p2 = 0, s = 0; long i = 0; Svf a = new(), b = new();
        return (f, v, q) => { double d = f / SR; p = Dsp.Frac(p + d); p2 = Dsp.Frac(p2 + d * 1.004); s += d; double fc = corte(i++ / (double)SR); a.Paso(0.6 * Dsp.Sierra(p, d) + 0.4 * Dsp.Pulso(p2, d, 0.4), fc, q0); b.Paso(a.Lp, fc * 1.6, 0.8); return v * Tanh(fuerza * (b.Lp * 0.8 + 0.6 * Sin(2 * PI * s))) * 0.8; };
    });
    /// El 808: seno largo con pegada, saturado para que se oiga también en altavoces pequeños.
    public static Func<double[], double[], double[], float[]> Ocho(double cola = 0.75, double fuerza = 2.4) => Sigue(() => { double p = 0; return (f, a, q) => { p += f * (1 + 1.6 * Exp(-q / 0.012)) / SR; double e = a * (q < 0.05 ? 1 : Exp(-(q - 0.05) / cola)); return Tanh(fuerza * Sin(2 * PI * p) * e) * 0.9 + 0.12 * Sin(4 * PI * p) * e; }; });
    /// Solista de sintetizador con vibrato.
    public static Func<double[], double[], double[], float[]> Solista(double corte = 3200, double cuadrada = 0.5, double vib = 0.008, double env = 1500) => Sigue(() =>
    {
        double p = 0, p2 = 0, r = 0; Svf a = new(), b = new();
        return (f, v, q) => { r += 5.7 / SR; double d = f * (1 + vib * Dsp.Suave((q - 0.16) / 0.2) * Sin(2 * PI * r)) / SR; p = Dsp.Frac(p + d); p2 = Dsp.Frac(p2 + d * 1.005); double fc = corte + env * Exp(-q / 0.1); a.Paso((1 - cuadrada) * Dsp.Sierra(p, d) + cuadrada * Dsp.Pulso(p2, d * 1.005, 0.42), fc, 0.9); b.Paso(a.Lp, fc * 1.2, 0.7); return v * b.Lp * 0.7; };
    });

    // ------------------------------------------------------------------ efectos
    /// Aire que pasa: banda de ruido que va de una frecuencia a otra. forma: dónde está el máximo (0-1).
    public static float[] Aire(double seg, double de, double a, double pico = 0.5, double q = 1.4, double v = 1) { Svf b = new(), c = new(); return Hace(seg, t => { double k = t / seg, f = de * Pow(a / de, k), e = k < pico ? Pow(k / pico, 1.6) : Pow((1 - k) / (1 - pico), 1.3); b.Paso(Ruido(), f, q); c.Paso(b.Bp, f, q * 0.6); return v * 3 * c.Bp * e; }); }
    /// Subida antes de un golpe: ruido y un tono que trepan juntos.
    public static float[] Subida(double seg, double v = 1, double desde = 300, double hasta = 7000, double tono = 0.25) { Svf b = new(); double p = 0; var hp = Biquad.Hp(250); return Hace(seg, t => { double k = t / seg, f = desde * Pow(hasta / desde, k); b.Paso(Ruido(), f, 1.2); double d = 110 * Pow(8, k) / SR; p = Dsp.Frac(p + d); return v * hp.Paso(2.2 * b.Bp + tono * Dsp.Sierra(p, d)) * k * k; }); }
    public static float[] Zap(double seg, double de, double a, double v = 1) { double p = 0; return Hace(seg, t => { double k = t / seg; p += a + (de - a) * Exp(-k * 6); return v * (Sin(2 * PI * p / SR) + 0.35 * Sin(4 * PI * p / SR)) * Exp(-k * 3.2) * Min(1, t / 0.001); }); }
    /// Calambrazo: 100 Hz rotos y chispas.
    public static float[] Calambre(double seg, double v = 1) { double p = 0, g = 1, hasta = 0; var hp = Biquad.Hp(900); var bp = Biquad.Bp(2600, 0.8); return Hace(seg, t => { if (t > hasta) { hasta = t + 0.006 + 0.022 * Az.NextDouble(); g = Az.NextDouble() < 0.68 ? 0.4 + 0.6 * Az.NextDouble() : 0.05; } double d = 100.0 / SR; p = Dsp.Frac(p + d); return v * g * (0.55 * Tanh(2 * hp.Paso(Dsp.Sierra(p, d) * 2)) + 0.9 * bp.Paso(Ruido() * (Az.NextDouble() > 0.8 ? 2.5 : 0.4))) * Min(1, t / 0.002) * Dsp.Suave((seg - t) / 0.05); }); }
    /// Motorcito de robot: zumbido que cambia de vueltas.
    public static float[] Servo(double seg, double de, double a, double v = 1) { double p = 0; var b = Biquad.Bp(1500, 0.8); return Hace(seg, t => { double k = t / seg, d = Dsp.Mezcla(de, a, Dsp.Suave(k)) / SR; p = Dsp.Frac(p + d); return v * b.Paso(Dsp.Pulso(p, d, 0.3) * (0.75 + 0.25 * Sin(2 * PI * 62 * t))) * Env(t, seg * 0.86, 0.008, 1, 1, seg * 0.12); }); }
    public static float[] Latigo(double v = 1) { var h = Biquad.Hp(1800); Svf b = new(); return Hace(0.5, t => { b.Paso(Ruido(), 500 + 5200 * Pow(Min(1, t / 0.2), 2), 1.5); double sube = t < 0.2 ? b.Bp * 0.7 * Pow(t / 0.2, 2.5) : 0, c = t >= 0.2 ? h.Paso(Ruido()) * (1.7 * Exp(-(t - 0.2) / 0.007) + 0.35 * Exp(-(t - 0.2) / 0.05)) : 0; return v * (sube + c); }); }
    /// Muelle: rebota de tono mientras se apaga.
    public static float[] Muelle(double f, double v = 1, double seg = 0.42) { double p = 0; return Hace(seg, t => { double w = f * (1 + 0.55 * Exp(-t / 0.05) + 0.16 * Exp(-t / 0.16) * Sin(2 * PI * (17 + 22 * t) * t)); p += w / SR; return v * (Sin(2 * PI * p + 1.7 * Exp(-t / 0.09) * Sin(6 * PI * p))) * Exp(-t / 0.13) * Min(1, t / 0.002); }); }
    /// Tirón de goma: chirría hacia arriba.
    public static float[] Tiron(double seg, double de, double a, double v = 1) { double p = 0; var b = Biquad.Pico(1600, 3, 10); return Hace(seg, t => { double k = t / seg, d = de * Pow(a / de, k) * (1 + 0.03 * Sin(2 * PI * 31 * t)) / SR; p = Dsp.Frac(p + d); return v * 0.6 * b.Paso(Dsp.Sierra(p, d) * (0.6 + 0.4 * Sign(Sin(2 * PI * (22 + 30 * k) * t)))) * Pow(k, 0.5) * Dsp.Suave((1 - k) / 0.12); }); }
    public static float[] Tapon(double v = 1) { double p = 0; return Hace(0.16, t => { p += (260 + 900 * Min(1, t / 0.03)) / SR; return v * (Sin(2 * PI * p) * Exp(-t / 0.022) + Ruido() * 0.6 * Exp(-t / 0.002)); }); }
    /// Vinilo gastado.
    public static float[] Surcos(double seg, double v = 1) { var b = Biquad.Hp(1200); var l = Biquad.Lp(6500); double c = 0; return Hace(seg, t => { if (Az.NextDouble() < 9.0 / SR) c = (0.4 + Az.NextDouble()) * (Az.Next(2) * 2 - 1); c *= 0.9; return v * (l.Paso(b.Paso(c * 2)) + 0.02 * b.Paso(Ruido())); }); }

    /// Plato de DJ: mueve una muestra adelante y atrás con la mano. tiempos en segundos; de y a, dónde está la aguja (en segundos de la muestra).
    public static float[] Rasca(float[] muestra, params (double dur, double de, double a)[] gestos)
    {
        var r = new List<float>(); var lp = Biquad.Lp(9000);
        foreach (var (dur, de, a) in gestos)
        {
            int n = (int)(dur * SR);
            for (int i = 0; i < n; i++)
            {
                double k = i / (double)n, p = Dsp.Mezcla(de, a, 0.5 - 0.5 * Cos(PI * k)) * SR, vel = Sin(PI * k); int j = (int)p;
                double x = j >= 0 && j + 1 < muestra.Length ? Dsp.Mezcla(muestra[j], muestra[j + 1], p - j) : 0;
                r.Add((float)lp.Paso((x + Ruido() * 0.05) * Min(1, vel * 2.5)));
            }
        }
        return Cola(r.ToArray());
    }
    /// Frenazo o acelerón de cinta sobre la mezcla: entre dos momentos (segundos), la velocidad pasa de v0 a v1. Lo de alrededor se queda igual.
    public static Action<Grupo> Cinta(double desde, double hasta, double v0, double v1, double curva = 1) => g =>
    {
        int a = (int)(desde * SR), b = (int)(hasta * SR); double p = a; var o = g.Copia();
        for (int i = a; i < b; i++) { double k = Pow((i - a) / (double)(b - a), curva), vel = Dsp.Mezcla(v0, v1, k); g.L[i] = (float)(Dsp.Lee(o.L, p) * Min(1, vel * 3)); g.R[i] = (float)(Dsp.Lee(o.R, p) * Min(1, vel * 3)); p += vel; }
    };
}
