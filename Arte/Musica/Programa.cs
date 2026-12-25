// musica [carpeta] [--grupos] [nombres...]: genera las pistas en WAV de 24 bits y enseña cómo ha quedado cada una.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Musica;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var reloj = Stopwatch.StartNew(); void Dice(string q) { if (args.Contains("--tiempos")) Console.Error.WriteLine($"{reloj.Elapsed.TotalSeconds,6:0.0} s  {q}"); }
Dice("empieza"); if (args.Contains("--tiempos")) Tema.Traza = Dice;
if (args.Contains("--afina")) { Afina.Todo(); return 0; }
var todos = typeof(Temas).GetMethods().Where(m => m.ReturnType == typeof(Tema)).ToList();
string carpeta = args.Length > 0 ? args[0] : "salida"; bool grupos = args.Contains("--grupos"); var quiere = args.Skip(1).Where(a => !a.StartsWith("--")).ToList();
Directory.CreateDirectory(carpeta); if (grupos) Directory.CreateDirectory(Path.Combine(carpeta, "grupos"));
var lista = todos.Where(m => quiere.Count == 0 || quiere.Any(q => m.Name.StartsWith(q, StringComparison.OrdinalIgnoreCase))).ToList(); var partes = new string[lista.Count]; int mal = 0;
Parallel.For(0, lista.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
{
    try
    {
        var t = (Tema)lista[i].Invoke(null, null); Dice(t.Clip + " tocado"); var (l, r) = t.Mezclar(grupos ? Path.Combine(carpeta, "grupos") : null);
        Wav.Escribe(Path.Combine(carpeta, t.Clip + ".wav"), l, r); partes[i] = t.Informe; Dice(t.Clip + " mezclado");
    }
    catch (Exception e) { mal++; partes[i] = lista[i].Name + ": " + (e.InnerException ?? e); }
});
foreach (var p in partes) Console.WriteLine(p);
return mal;
