// Una pista: un bucle exacto (en muestras) donde todo da la vuelta, así que no hay costura al repetir.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using static System.Math;

namespace Musica;

public sealed class Tema
{
    public readonly string Clip; public readonly int N; public readonly double Ppb, Pulsos, Vuelta;
    public readonly Random Az; public readonly List<Grupo> Grupos = new(); public readonly List<double> Bombos = new();
    public double EcoPulsos = 0.75, EcoVuelta = 0.38, EcoLp = 3200, RevCola = 0.5, RevBrillo = 5200, RevAntes = 0.018, RevTalla = 1, Meta = -14;
    /// Retoques sobre la mezcla entera, antes del masterizado (frenazos de cinta, cortes...).
    public Action<Grupo> AlFinal;
    public string Informe = "";
    /// Pista con entrada: se corta en el pulso «Fin» y la vuelta empieza en «VuelveA». Lo que sobra detrás solo está para que las colas no caigan al principio.
    public double Fin = 0, VuelveA = 0;

    /// fotogramas: los que dura la animación, a 30 por segundo. vueltas: las que caben en la pista.
    public Tema(string clip, int fotogramas, int vueltas, double pulsosPorVuelta, int semilla)
    {
        Clip = clip; N = fotogramas * vueltas * (Dsp.SR / 30); Vuelta = pulsosPorVuelta; Pulsos = vueltas * pulsosPorVuelta;
        Ppb = N / Pulsos; Az = Ins.Az = new Random(semilla);
    }
    public double Seg(double pulsos) => pulsos * Ppb / Dsp.SR;
    public double Pul(double seg) => seg * Dsp.SR / Ppb;
    /// lufs: sonoridad en la mezcla. rev y eco: cuánto se manda a cada uno. agacha: cuánto baja con cada bombo.
    public Grupo G(string n, double lufs, double rev = 0, double eco = 0, double agacha = 0) { var g = new Grupo(n, N, lufs) { Rev = rev, Eco = eco, Agacha = agacha }; Grupos.Add(g); return g; }

    long Sitio(double pulso) { long k = (long)Round(pulso * Ppb); return (k % N + N) % N; }
    public void Pon(Grupo g, float[] x, double pulso, double gan = 1, double pan = 0)
    {
        double a = (Clamp(pan, -1, 1) + 1) * PI / 4; float gl = (float)(gan * Cos(a) * 1.4142), gr = (float)(gan * Sin(a) * 1.4142); long k = Sitio(pulso);
        for (int i = 0; i < x.Length; i++) { g.L[k] += x[i] * gl; g.R[k] += x[i] * gr; if (++k == N) k = 0; }
    }
    public void Pon(Grupo g, (float[] l, float[] r) x, double pulso, double gan = 1)
    {
        long k = Sitio(pulso);
        for (int i = 0; i < x.l.Length; i++) { g.L[k] += x.l[i] * (float)gan; g.R[k] += x.r[i] * (float)gan; if (++k == N) k = 0; }
    }

    static double Golpe(char c) => c switch { 'X' => 1.2, 'x' => 1, 'o' => 0.68, '-' => 0.36, _ => c >= '1' && c <= '9' ? (c - '0') / 9.0 : 0 };
    static string Limpia(string p) => p.Replace(" ", "").Replace("|", "");
    /// Patrón de percusión: X fuerte, x normal, o flojo, - fantasma, 1-9 volumen, . nada. Se repite hasta «hasta».
    public void Bat(Grupo g, Func<double, float[]> son, string patron, double paso = 0.25, double desde = 0, double hasta = -1, double gan = 1, double pan = 0, double swing = 0, double hum = 0.003, bool bombo = false)
    {
        patron = Limpia(patron); if (hasta < 0) hasta = Pulsos;
        for (int i = 0; ; i++)
        {
            double b = desde + i * paso; if (b >= hasta - 1e-6) break;
            double f = Golpe(patron[i % patron.Length]); if (f <= 0) continue;
            if ((i & 1) == 1) b += swing * paso;
            if (bombo) Bombos.Add(b);
            Pon(g, son(f * (1 + (Az.NextDouble() - 0.5) * 0.12)), b + Pul((Az.NextDouble() - 0.5) * 2 * hum), gan, pan);
        }
    }

    public readonly record struct Nota(double Pulso, double Dura, double Midi, double Fuerza, bool Liga);
    static double Num(string s) { var q = s.Split('/'); double d = double.Parse(q[0], CultureInfo.InvariantCulture); return q.Length > 1 ? d / double.Parse(q[1], CultureInfo.InvariantCulture) : d; }
    static string[] Trozos(string s) => s.Split(new[] { ' ', '\n', '\r', '\t', '|' }, StringSplitOptions.RemoveEmptyEntries);
    /// "E5:.5 G5!:1 -:.5 >A5:1/3 C4+E4:2": nota:pulsos; - silencio, ! fuerte, ? floja, > ligada con la anterior, + a la vez.
    /// Sin duración vale la de antes.
    public static List<Nota> Leer(string s, double desde = 0, double sube = 0)
    {
        var r = new List<Nota>(); double b = desde, d = 1;
        foreach (var tk in Trozos(s))
        {
            var p = tk.Split(':'); string n = p[0]; if (p.Length > 1) d = Num(p[1]);
            if (n != "-")
            {
                bool liga = n[0] == '>'; if (liga) n = n.Substring(1);
                double f = n.EndsWith('!') ? 1.2 : n.EndsWith('?') ? 0.62 : 0.95; n = n.TrimEnd('!', '?');
                foreach (var u in n.Split('+')) r.Add(new Nota(b, d, Dsp.Midi(u) + sube, f, liga));
            }
            b += d;
        }
        return r;
    }
    public static double Largo(string s) { double b = 0, d = 1; foreach (var tk in Trozos(s)) { var p = tk.Split(':'); if (p.Length > 1) d = Num(p[1]); b += d; } return b; }
    void Cuadra(Grupo g, string que, double tiene, double espera) { if (espera > 0 && Abs(tiene - espera) > 1e-6) throw new Exception($"{Clip}/{g.Nombre}: {que} dura {tiene:0.###} pulsos y tenían que ser {espera}"); }

    /// Toca una frase nota a nota: ins(frecuencia, segundos, fuerza). «espera» comprueba que la partitura cuadra.
    public void Mel(Grupo g, string s, Func<double, double, double, float[]> ins, double desde = 0, double gan = 1, double pan = 0, double sube = 0, double largo = 0.92, double hum = 0.004, double swing = 0, double espera = -1)
    {
        Cuadra(g, "la frase", Largo(s), espera);
        foreach (var n in Leer(s, desde, sube))
        {
            double b = n.Pulso; if (swing > 0 && Abs(Dsp.Frac(b) - 0.5) < 1e-3) b += swing;
            Pon(g, ins(Dsp.Frec(n.Midi), Seg(n.Dura * largo), n.Fuerza * (1 + (Az.NextDouble() - 0.5) * 0.1)), b + Pul((Az.NextDouble() - 0.5) * 2 * hum), gan, pan);
        }
    }

    /// Frase continua (silbidos, bajos que resbalan): calcula frecuencia, volumen y tiempo desde el ataque en cada muestra, y «voz» pone el timbre.
    public void Linea(Grupo g, string s, Func<double[], double[], double[], float[]> voz, double desde = 0, double gan = 1, double pan = 0, double sube = 0, double resbala = 0.045, double ataque = 0.02, double suelta = 0.05, double largo = 0.94, double espera = -1)
    {
        double total = Largo(s); Cuadra(g, "la línea", total, espera);
        var ns = Leer(s, 0, sube); int n = (int)(total * Ppb + Dsp.SR * (suelta * 6 + 0.1)), k = 0; double[] f = new double[n], a = new double[n], q = new double[n];
        double m = ns[0].Midi, e = 0, dn = 0, kr = 1 - Exp(-1 / (resbala / 3 * Dsp.SR)), ka = 1 - Exp(-1 / (ataque / 3 * Dsp.SR)), ks = 1 - Exp(-1 / (suelta / 3 * Dsp.SR));
        for (int i = 0; i < n; i++)
        {
            double b = i / Ppb;
            if (k + 1 < ns.Count && b >= ns[k + 1].Pulso) { k++; if (!ns[k].Liga) { dn = 0; if (e < 0.05) m = ns[k].Midi; } }
            var nt = ns[k]; bool sigue = k + 1 < ns.Count && ns[k + 1].Liga && Abs(ns[k + 1].Pulso - nt.Pulso - nt.Dura) < 1e-6;
            bool on = b >= nt.Pulso && b < nt.Pulso + nt.Dura * (sigue ? 1 : largo);
            m += (nt.Midi - m) * kr; e += on ? (nt.Fuerza - e) * ka : -e * ks;
            f[i] = Dsp.Frec(m); a[i] = e; q[i] = dn; dn += 1.0 / Dsp.SR;
        }
        Pon(g, voz(f, a, q), desde, gan, pan);
    }

    /// Acordes con ritmo: "Dm7:4 G7:4" y un patrón que se repite cada «paso». ins(notas, segundos, fuerza, golpe nº).
    public void Aco(Grupo g, string prog, string ritmo, double paso, double bajo, Func<List<double>, double, double, int, (float[], float[])> ins, double desde = 0, double largo = 0.9, double gan = 1, double hum = 0.004, double swing = 0, double espera = -1)
    {
        ritmo = Limpia(ritmo); double b = desde; int golpe = 0;
        foreach (var tk in Trozos(prog))
        {
            var p = tk.Split(':'); double d = Num(p[1]); var ac = Dsp.Acorde(p[0], bajo); int pasos = (int)Round(d / paso);
            for (int j = 0; j < pasos; j++)
            {
                double x = b + j * paso; int i = (int)Round((x - desde) / paso); double f = Golpe(ritmo[i % ritmo.Length]); if (f <= 0) continue;
                int sig = 1; while (j + sig < pasos && Golpe(ritmo[(i + sig) % ritmo.Length]) <= 0) sig++;
                if (swing > 0 && (i & 1) == 1) x += swing * paso;
                Pon(g, ins(ac, Seg(sig * paso * largo), f, golpe++), x + Pul((Az.NextDouble() - 0.5) * 2 * hum), gan);
            }
            b += d;
        }
        Cuadra(g, "la rueda de acordes", b - desde, espera);
    }

    /// Arpegio: cada cifra es una nota del acorde (0 la más grave; si no hay tantas, sigue una octava arriba) y . es silencio.
    public void Arp(Grupo g, string prog, string patron, double paso, double bajo, Func<double, double, double, float[]> ins, double desde = 0, double gan = 1, double pan = 0, double largo = 0.9, double hum = 0.003, double swing = 0, double espera = -1, Func<double, double> donde = null)
    {
        patron = Limpia(patron); double b = desde; int i = 0;
        foreach (var tk in Trozos(prog))
        {
            var p = tk.Split(':'); double d = Num(p[1]); var ac = Dsp.Acorde(p[0], bajo); int pasos = (int)Round(d / paso);
            for (int j = 0; j < pasos; j++, i++)
            {
                char c = patron[i % patron.Length]; if (c == '.') continue; int n = c - '0'; double x = b + j * paso; if (swing > 0 && (i & 1) == 1) x += swing * paso;
                Pon(g, ins(Dsp.Frec(ac[n % ac.Count] + 12 * (n / ac.Count)), Seg(paso * largo), (i % 4 == 0 ? 1 : 0.82) * (1 + (Az.NextDouble() - 0.5) * 0.12)), x + Pul((Az.NextDouble() - 0.5) * 2 * hum), gan, donde != null ? donde(x) : pan);
            }
            b += d;
        }
        Cuadra(g, "el arpegio", b - desde, espera);
    }

    // ------------------------------------------------------------------ mezcla y masterizado
    public (float[], float[]) Mezclar(string carpeta = null)
    {
        Grupo mix = new("mezcla", N), rev = new("rev", N), eco = new("eco", N);
        var tras = new double[N]; Array.Fill(tras, 9);   // segundos desde el último bombo
        foreach (var b in Bombos) { long k = Sitio(b); for (int i = 0; i < Dsp.SR / 2; i++) { long j = (k + i) % N; tras[j] = Min(tras[j], i / (double)Dsp.SR); } }
        var info = new List<string>();
        foreach (var g in Grupos)
        {
            foreach (var e in g.Efectos) e(g);
            double l = Medir.Lufs(g.L, g.R); if (l < -90) { info.Add($"{g.Nombre} VACÍO"); continue; }
            g.Sube(g.Lufs - l);
            for (int i = 0; i < N; i++)
            {
                double s = g.Agacha > 0 && tras[i] < 0.4 ? 1 - g.Agacha * Exp(-tras[i] * tras[i] / 0.0121) : 1; float a = (float)(g.L[i] * s), b = (float)(g.R[i] * s);
                mix.L[i] += a; mix.R[i] += b; rev.L[i] += a * (float)g.Rev; rev.R[i] += b * (float)g.Rev; eco.L[i] += a * (float)g.Eco; eco.R[i] += b * (float)g.Eco;
            }
            info.Add($"{g.Nombre} {g.Lufs:0}");
            if (carpeta != null) Wav.Escribe(Path.Combine(carpeta, $"{Clip}_{g.Nombre}.wav"), g.L, g.R);
        }
        Traza?.Invoke(Clip + " grupos");
        if (Grupos.Any(g => g.Eco > 0))
        {
            Fx.Hp(220)(eco); double gan = 1;
            for (int v = 1; v <= 7; v++, gan *= EcoVuelta)
            {
                Fx.Lp(EcoLp)(eco); long d = (long)Round(v * EcoPulsos * Ppb) % N; float izq = (v & 1) == 1 ? 1f : 0.35f;   // rebota de lado a lado
                for (int i = 0; i < N; i++)
                {
                    long j = (i + d) % N; float m = (eco.L[i] + eco.R[i]) * 0.5f * (float)gan;
                    mix.L[j] += m * izq; mix.R[j] += m * (1.35f - izq); rev.L[j] += m * 0.12f; rev.R[j] += m * 0.12f;
                }
            }
        }
        Traza?.Invoke(Clip + " ecos"); double envio = Medir.Lufs(rev.L, rev.R);
        if (envio > -80)
        {
            Fx.Hp(180)(rev); Placa.Pon(rev, RevCola, RevBrillo, RevAntes, RevTalla); rev.Sube(envio - 1 - Medir.Lufs(rev.L, rev.R));
            for (int i = 0; i < N; i++) { mix.L[i] += rev.L[i]; mix.R[i] += rev.R[i]; }
        }
        Traza?.Invoke(Clip + " reverberación");
        AlFinal?.Invoke(mix);
        // masterizado: fuera lo que no se oye, pegamento, un pelín de calor, sonoridad y techo
        Fx.Hp(32)(mix); mix.Sube(-18 - Medir.Lufs(mix.L, mix.R)); Fx.Comprime(2.5, 2, 0.022, 0.16)(mix);
        mix.Sube(-16 - Medir.Lufs(mix.L, mix.R)); mix.Pasa((l, r, _) => (Calor(l), Calor(r)));
        double baja = 0; Traza?.Invoke(Clip + " pegamento");
        for (int v = 0; v < 6; v++) { double f = Meta - Medir.Lufs(mix.L, mix.R); if (v > 0 && Abs(f) < 0.15) break; mix.Sube(Min(f, 6)); baja = Min(baja, Techo(mix, Dsp.Db(-1.2))); if (baja < -7) break; }
        Informe = $"{Clip,-17} {N / (double)Dsp.SR,6:0.00} s {60 * Dsp.SR / Ppb,6:0.0} ppm {Medir.Lufs(mix.L, mix.R),6:0.0} LUFS  pico {Dsp.EnDb(mix.Pico()),5:0.0}  techo {baja,5:0.0}  bandas "
            + string.Join(" ", Medir.Bandas(mix.L, mix.R).Select(b => $"{b,5:0.0}")) + "\n      " + string.Join(" · ", info);
        if (Fin <= 0) return (mix.L, mix.R);
        // el último suspiro se funde con lo que suena justo antes de la vuelta: así la costura es la misma muestra
        int n = (int)Round(Fin * Ppb), v0 = (int)Round(VuelveA * Ppb), fu = VuelveA > 0 ? (int)(0.09 * Dsp.SR) : 0; var L = new float[n]; var R = new float[n]; Array.Copy(mix.L, L, n); Array.Copy(mix.R, R, n);
        for (int i = 0; i < fu; i++) { double k = (i + 1.0) / fu, a = Cos(k * PI / 2), b = Sin(k * PI / 2); a *= a; b *= b; L[n - fu + i] = (float)(L[n - fu + i] * a + mix.L[v0 - fu + i] * b); R[n - fu + i] = (float)(R[n - fu + i] * a + mix.R[v0 - fu + i] * b); }
        if (VuelveA <= 0) for (int i = 0; i < Dsp.SR / 2; i++) { float k = i / (Dsp.SR / 2f); L[n - 1 - i] *= k; R[n - 1 - i] *= k; }
        return (L, R);
    }
    /// Para ver en qué se va el tiempo.
    public static Action<string> Traza;
    static double Calor(double x) { double a = Abs(x); return a < 0.5 ? x : Sign(x) * (0.5 + 0.5 * Tanh((a - 0.5) / 0.5)); }

    /// Limitador que mira 4 ms por delante. Devuelve lo que ha llegado a bajar, en dB.
    static double Techo(Grupo g, double techo)
    {
        int n = g.N, v = (int)(0.004 * Dsp.SR); double[] gr = new double[n], mn = new double[n], su = new double[n], fin = new double[n];
        static double Medio(float a, float b, float c, float d) => Abs(0.5625 * (b + c) - 0.0625 * (a + d));   // pico real: también entre dos muestras
        for (int i = 0; i < n; i++)
        {
            int h = (i + n - 1) % n, j = (i + 1) % n, q = (i + 2) % n;
            double p = Max(Max(Abs(g.L[i]), Abs(g.R[i])), Max(Medio(g.L[h], g.L[i], g.L[j], g.L[q]), Medio(g.R[h], g.R[i], g.R[j], g.R[q])));
            gr[i] = p > techo ? techo / p : 1;
        }
        var cola = new int[n + 2 * v]; int ini = 0, fi = 0;
        for (int i = 0; i < n + 2 * v; i++)
        {
            int k = i % n;
            while (fi > ini && gr[cola[fi - 1] % n] >= gr[k]) fi--;
            cola[fi++] = i; if (cola[ini] < i - 2 * v) ini++;
            if (i >= 2 * v) mn[(i - v) % n] = gr[cola[ini] % n];
        }
        double e = 1, ks = Exp(-1 / (0.09 * Dsp.SR)), s = 0, peor = 1;
        for (int i = 0; i < 2 * n; i++) { int k = i % n; e = mn[k] < e ? mn[k] : mn[k] + ks * (e - mn[k]); su[k] = e; }
        for (int i = n - v; i < n; i++) s += su[i];
        for (int i = 0; i < n; i++) { fin[i] = s / v; s += su[i] - su[(i - v + n) % n]; }
        for (int i = 0; i < n; i++)
        {
            double k = Min(fin[(i + v / 2) % n], 1); peor = Min(peor, k);
            g.L[i] = (float)Clamp(g.L[i] * k, -techo, techo); g.R[i] = (float)Clamp(g.R[i] * k, -techo, techo);
        }
        return Dsp.EnDb(peor);
    }
}
