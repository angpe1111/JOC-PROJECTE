using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Juega solo a «Reparto loco», para las pruebas: va adonde dice la flecha, lleva lo que recoge y arregla lo que encuentra.</summary>
    public class PilotoReparto
    {
        readonly RobotFurgo robot = new RobotFurgo(); float tPiensa, tLlave; int meta = -2; Furgo visto;
        /// <summary>Lo que corre (1 = lo que da la furgoneta) y lo que acierta con la llave.</summary>
        public float Prisa = 1, Acierto = 1; public float Metros, Maxima, Aire; public int Saltos, Derrapes, Golpes, Llaves; public float Atascos => robot.Atascos; public string Donde = "";

        public static PilotoReparto Pon() { var p = new PilotoReparto(); Jugador.Piloto = p.Conduce; return p; }
        public bool Conduce(Jugador j, Furgo f, out Vector2 mando, out bool derrape, out bool turbo)
        {
            mando = Vector2.zero; derrape = turbo = false; var re = Reparto.Instancia; if (!re || !Ciudad.Instancia) return true; float dt = Time.deltaTime;
            if (visto != f) { visto = f; f.AlCaer += t => { if (t > 0.4f) { Saltos++; Aire = Mathf.Max(Aire, t); } }; f.AlDerrapar += t => Derrapes++; f.AlChocar += g => { Golpes++; if (Donde.Length < 600) Donde += $" {g:0}@{f.pos.x:0},{f.pos.z:0}"; }; }
            Metros += f.Rapidez * dt; Maxima = Mathf.Max(Maxima, f.Rapidez);
            if (re.AveriaDe(f) != null && re.De(j) == null) { var r = re.RachaDe(f); if (r != null && r.fallo <= 0 && Time.time > tLlave && Mathf.Abs(Reparto.Aguja(r) - r.zona) < (Random.value < Acierto ? 0.08f : 0.3f)) { tLlave = Time.time + 0.35f; Llaves++; re.Llave(j); } if (f.Rapidez > 0.4f) mando.y = -Mathf.Sign(f.Avance); return true; }
            if ((tPiensa -= dt) <= 0) { tPiensa = 0.4f; int q = re.Destino(f, out _); if (q != meta) { meta = q; if (q >= 0) { var s = Ciudad.Instancia.sitios[q]; robot.Ir(new Vector2(s.parada.x, s.parada.z), s.clase == Ciudad.Clase.Aparcamiento ? new Vector2(-44, -34.6f) : (Vector2?)null); } } }
            if (meta < 0) return true; robot.Pensar(f, dt, Prisa); mando = robot.Mando; derrape = robot.Derrape; turbo = robot.Turbo; return true;
        }
        public override string ToString() => $"{Metros:0} m, máx {Maxima:0.0} m/s, saltos {Saltos} (aire {Aire:0.0} s), derrapes {Derrapes}, golpes {Golpes}, atascos {Atascos}, llaves {Llaves}";
    }
}
