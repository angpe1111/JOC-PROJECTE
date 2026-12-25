// Los efectos con memoria recorren el bucle dos veces y se quedan con la segunda: la cola del final ya está al principio.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;

namespace Musica;

/// Un grupo de instrumentos. «Lufs» es la sonoridad con la que entra en la mezcla: se mide y se ajusta sola.
public sealed class Grupo
{
    public string Nombre;
    public readonly float[] L, R;
    public double Lufs, Rev, Eco, Agacha;
    public readonly List<Action<Grupo>> Efectos = new();
    public int N => L.Length;
    public Grupo(string n, int largo, double lufs = 0) { Nombre = n; L = new float[largo]; R = new float[largo]; Lufs = lufs; }
    public Grupo Con(params Action<Grupo>[] e) { Efectos.AddRange(e); return this; }
    public void Pasa(Func<double, double, int, (double, double)> f)
    {
        // la primera pasada solo carga la memoria del efecto; con los últimos segundos basta
        for (int i = Math.Max(0, N - 5 * Dsp.SR); i < N; i++) f(L[i], R[i], i);
        for (int i = 0; i < N; i++) { var (l, r) = f(L[i], R[i], i); L[i] = (float)l; R[i] = (float)r; }
    }
    public Grupo Copia() { var g = new Grupo(Nombre, N, Lufs); Array.Copy(L, g.L, N); Array.Copy(R, g.R, N); return g; }
    public double Pico() { double p = 0; for (int i = 0; i < N; i++) p = Max(p, Max(Abs(L[i]), Abs(R[i]))); return p; }
    public void Sube(double db) { float k = (float)Dsp.Db(db); for (int i = 0; i < N; i++) { L[i] *= k; R[i] *= k; } }
}

public static class Fx
{
    const int SR = Dsp.SR;
    static Action<Grupo> Filtro(Func<Biquad> b) => g => { var a = b(); var c = b(); g.Pasa((l, r, _) => (a.Paso(l), c.Paso(r))); };
    public static Action<Grupo> Hp(double f, double q = 0.7071) => Filtro(() => Biquad.Hp(f, q));
    public static Action<Grupo> Lp(double f, double q = 0.7071) => Filtro(() => Biquad.Lp(f, q));
    public static Action<Grupo> Pico(double f, double q, double db) => Filtro(() => Biquad.Pico(f, q, db));
    public static Action<Grupo> Alto(double f, double db) => Filtro(() => Biquad.Alto(f, db));
    public static Action<Grupo> Bajo(double f, double db) => Filtro(() => Biquad.Bajo(f, db));

    /// Filtro que se mueve: el corte depende del pulso. l = graves, h = agudos, b = banda.
    public static Action<Grupo> Barrido(Tema t, Func<double, double> corte, double q = 1, char tipo = 'l') => g =>
    {
        var a = new Svf(); var b = new Svf(); double fc = corte(0);
        g.Pasa((l, r, i) =>
        {
            if ((i & 15) == 0) fc = corte(i / t.Ppb);
            a.Paso(l, fc, q); b.Paso(r, fc, q);
            return tipo == 'l' ? (a.Lp, b.Lp) : tipo == 'h' ? (a.Hp, b.Hp) : (a.Bp, b.Bp);
        });
    };
    public static Action<Grupo> Satura(double fuerza, double mezcla = 1) => g =>
    {
        double p = Max(1e-6, g.Pico()), k = fuerza / (p * 0.7), n = p / Tanh(fuerza / 0.7);
        g.Pasa((l, r, _) => (Dsp.Mezcla(l, Tanh(l * k) * n, mezcla), Dsp.Mezcla(r, Tanh(r * k) * n, mezcla)));
    };
    /// Un oscilador lento tiene que dar vueltas enteras en el bucle, para que cierre.
    static double Giro(Grupo g, double hz) => Max(1, Round(hz * g.N / SR)) * 2 * PI / g.N;
    public static Action<Grupo> Coro(double ms = 14, double hondo = 3.5, double hz = 0.7, double mezcla = 0.5) => g =>
    {
        double w = Giro(g, hz); var o = g.Copia();
        for (int i = 0; i < g.N; i++)
        {
            g.L[i] = (float)(o.L[i] * (1 - mezcla * 0.5) + mezcla * Dsp.Lee(o.L, i - (ms + hondo * Sin(w * i)) * SR / 1000));
            g.R[i] = (float)(o.R[i] * (1 - mezcla * 0.5) + mezcla * Dsp.Lee(o.R, i - (ms * 1.13 + hondo * Cos(w * i)) * SR / 1000));
        }
    };
    public static Action<Grupo> Tremolo(double hz, double hondo, bool ancho = false) => g =>
    {
        double w = Giro(g, hz);
        for (int i = 0; i < g.N; i++) { double s = 0.5 + 0.5 * Sin(w * i), c = ancho ? 1 - s : s; g.L[i] *= (float)(1 - hondo * s); g.R[i] *= (float)(1 - hondo * c); }
    };
    public static Action<Grupo> Fase(double hz, double grave = 300, double agudo = 2600, double mezcla = 0.6, double vuelta = 0.45) => g =>
    {
        double w = Giro(g, hz); var z = new double[2, 6]; double fl = 0, fr = 0;
        g.Pasa((l, r, i) =>
        {
            double f = grave * Pow(agudo / grave, 0.5 + 0.5 * Sin(w * i)), t = Tan(PI * f / SR), a = (t - 1) / (t + 1), x = l + fl * vuelta, y = r + fr * vuelta;
            for (int k = 0; k < 6; k++)
            {
                double o = a * x + z[0, k]; z[0, k] = x - a * o; x = o;
                o = a * y + z[1, k]; z[1, k] = y - a * o; y = o;
            }
            fl = x; fr = y; return (l + mezcla * x, r + mezcla * y);
        });
    };
    /// Paneo que se mueve con el pulso: -1 izquierda, 1 derecha.
    public static Action<Grupo> Paneo(Tema t, Func<double, double> donde) => g =>
    {
        for (int i = 0; i < g.N; i++)
        {
            double a = (Clamp(donde(i / t.Ppb), -1, 1) + 1) * PI / 4, m = (g.L[i] + g.R[i]) * 0.7071;
            g.L[i] = (float)(m * Cos(a)); g.R[i] = (float)(m * Sin(a));
        }
    };
    public static Action<Grupo> Volumen(Tema t, Func<double, double> v) => g => { for (int i = 0; i < g.N; i++) { float k = (float)v(i / t.Ppb); g.L[i] *= k; g.R[i] *= k; } };
    public static Action<Grupo> Ancho(double k) => g => { for (int i = 0; i < g.N; i++) { float m = (g.L[i] + g.R[i]) / 2, s = (g.L[i] - g.R[i]) / 2 * (float)k; g.L[i] = m + s; g.R[i] = m - s; } };
    /// Compresor. El umbral va en dB sobre la sonoridad media del grupo.
    public static Action<Grupo> Comprime(double sobre = 0, double razon = 3, double ataque = 0.008, double suelta = 0.12) => g =>
    {
        double um = Medir.Lufs(g.L, g.R) + sobre, ka = Exp(-1 / (ataque * SR)), ks = Exp(-1 / (suelta * SR)), e = 0;
        g.Pasa((l, r, _) =>
        {
            double x = Max(l * l, r * r); e = x + (x > e ? ka : ks) * (e - x);
            double d = 10 * Log10(e + 1e-12) - um, k = d > 0 ? Dsp.Db(-d * (1 - 1 / razon)) : 1;
            return (l * k, r * k);
        });
    };
    /// La caja de los 80: reverberación grande que se corta de golpe.
    public static Action<Grupo> Puerta(double nivel, double seg) => g =>
    {
        var h = g.Copia(); Placa.Pon(h, 0.86, 7000, 0.004, 1.1);
        var env = new double[g.N]; double e = 0, abre = 0, p = g.Pico(); int queda = 0;
        for (int i = 0; i < 2 * g.N; i++) { int k = i % g.N; e = Max(Max(Abs(g.L[k]), Abs(g.R[k])), e * Exp(-1 / (0.02 * SR))); env[k] = e; }
        for (int i = 0; i < 2 * g.N; i++)
        {
            int k = i % g.N; queda = env[k] > p * 0.35 ? (int)(seg * SR) : queda - 1;
            abre += ((queda > 0 ? 1 : 0) - abre) * (queda > 0 ? 0.01 : 0.004);
            if (i >= g.N) { g.L[k] += (float)(h.L[k] * abre * nivel); g.R[k] += (float)(h.R[k] * abre * nivel); }
        }
    };
}

/// Reverberación de placa (el esquema de Dattorro).
public static class Placa
{
    sealed class Linea
    {
        readonly double[] b; readonly int m; int p;
        public Linea(double n) { int k = 16; while (k < n + 8) k *= 2; b = new double[k]; m = k - 1; }
        public void Mete(double x) { b[p] = x; p = (p + 1) & m; }
        public double Saca(double atras) { double q = p - atras + b.Length; int i = (int)q; double k = q - i; return b[i & m] * (1 - k) + b[(i + 1) & m] * k; }
    }
    public static void Pon(Grupo g, double cola, double brillo, double antes, double talla)
    {
        double e = Dsp.SR / 29761.0 * talla;
        double[] di = { 142 * e, 107 * e, 379 * e, 277 * e }, gi = { 0.75, 0.75, 0.625, 0.625 }, d1 = { 672 * e, 908 * e }, n1 = { 4453 * e, 4217 * e }, d2 = { 1800 * e, 2656 * e }, n2 = { 3720 * e, 3163 * e };
        var dif = di.Select(x => new Linea(x)).ToArray(); var pre = new Linea(antes * Dsp.SR + 2);
        var ap1 = d1.Select(x => new Linea(x + 40)).ToArray(); var de1 = n1.Select(x => new Linea(x)).ToArray();
        var ap2 = d2.Select(x => new Linea(x)).ToArray(); var de2 = n2.Select(x => new Linea(x)).ToArray();
        double[] lp = new double[2], sale = new double[2]; double kd = Exp(-2 * PI * brillo / Dsp.SR), w = Max(1, Round(0.9 * g.N / Dsp.SR)) * 2 * PI / g.N;
        double pa = antes * Dsp.SR + 1;
        g.Pasa((l, r, i) =>
        {
            pre.Mete((l + r) * 0.5 + 1e-18); double x = pre.Saca(pa);
            for (int k = 0; k < 4; k++) { double z = dif[k].Saca(di[k]), v = x - gi[k] * z; dif[k].Mete(v); x = z + gi[k] * v; }
            double a0 = sale[0], a1 = sale[1];
            for (int s = 0; s < 2; s++)
            {
                double v = x + (s == 0 ? a1 : a0) * cola, mod = 12 * Sin(w * i + s * 1.7);
                double z = ap1[s].Saca(d1[s] + 14 + mod), u = v + 0.7 * z; ap1[s].Mete(u); v = z - 0.7 * u;
                de1[s].Mete(v); v = de1[s].Saca(n1[s]);
                lp[s] = v + kd * (lp[s] - v); v = lp[s] * cola;
                z = ap2[s].Saca(d2[s]); u = v - 0.5 * z; ap2[s].Mete(u); v = z + 0.5 * u;
                de2[s].Mete(v); sale[s] = de2[s].Saca(n2[s]);
            }
            double sl = de1[1].Saca(266 * e) + de1[1].Saca(2974 * e) - ap2[1].Saca(1913 * e) + de2[1].Saca(1996 * e) - de1[0].Saca(1990 * e) - ap2[0].Saca(187 * e) - de2[0].Saca(1066 * e);
            double sr = de1[0].Saca(353 * e) + de1[0].Saca(3627 * e) - ap2[0].Saca(1228 * e) + de2[0].Saca(2673 * e) - de1[1].Saca(2111 * e) - ap2[1].Saca(335 * e) - de2[1].Saca(121 * e);
            return (sl * 0.6, sr * 0.6);
        });
    }
}
