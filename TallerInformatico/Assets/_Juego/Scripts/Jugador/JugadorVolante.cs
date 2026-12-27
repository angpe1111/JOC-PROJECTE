using UnityEngine;

namespace TallerInformatico
{
    /// <summary>
    /// Al volante de la furgoneta de reparto: lo que se pulsa, el personaje sentado con las manos en el volante y la cámara.
    /// Mientras dura no hay nada de lo de andar (ni piezas, ni estaciones, ni bailes): <see cref="Update"/> y <see cref="LateUpdate"/> pasan por aquí primero.
    /// </summary>
    public partial class Jugador
    {
        readonly FurgoCamara camFurgo = new FurgoCamara(); Actor conductor; CuerpoJugador cuerpoModelo; Vector3 sitioModelo; Quaternion giroModelo; bool alVolante, ccAntes, salio; float tGas = -1, tFinFurgo;
        /// <summary>La furgoneta tiene su propia vista: la de andar no se toca.</summary>
        static int vistaFurgo = -1;
        public static bool FurgoDesdeArriba { get { if (vistaFurgo < 0) vistaFurgo = PlayerPrefs.GetInt("Taller.reparto.vista", 0); return vistaFurgo == 1; } set { vistaFurgo = value ? 1 : 0; PlayerPrefs.SetInt("Taller.reparto.vista", vistaFurgo); } }

        /// <summary>En el teclado compartido, quien va segundo no tiene tecla de correr ni de cambiar la vista: usa la de soltar y la de cambiar de pieza.</summary>
        public KeyCode TeclaDerrape => Teclas.Tecla(numeroLocal, AccionDerrape); public KeyCode TeclaCamara => Teclas.Tecla(numeroLocal, AccionCamara);
        public Teclas.Accion AccionDerrape => Teclas.Tecla(numeroLocal, Teclas.Accion.Correr) != KeyCode.None ? Teclas.Accion.Correr : Teclas.Accion.Soltar;
        public Teclas.Accion AccionCamara => Teclas.Tecla(numeroLocal, Teclas.Accion.Vista) != KeyCode.None ? Teclas.Accion.Vista : Teclas.Accion.Pieza;

        bool AlVolante()
        {
            if (!Reparto.Activo) { if (alVolante) Bajarse(); return false; }
            if (!alVolante) Subirse(); posAnterior = transform.position; velActual = 0; if (!EsPropio) { if (red) Baile = red.baile.Value; return true; }
            var f = Furgo.De(this); var gp = GestorPartida.Instancia; if (!f) return true; float dt = Time.deltaTime; bool control = gp.ControlActivo, jugando = control && !CentroPatasArriba.EscenaDe(f);
            if (usaRaton) { Cursor.lockState = control || gp.Fase == GestorPartida.Estado.CuentaAtras && !gp.EnPausa ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = Cursor.lockState == CursorLockMode.None; }
            var m = Palanca(); if (Input.GetKey(arriba)) m.y += 1; if (Input.GetKey(abajo)) m.y -= 1; if (Input.GetKey(derecha)) m.x += 1; if (Input.GetKey(izquierda)) m.x -= 1; if (MandoMantenido(0)) m.y = 1; if (MandoMantenido(1)) m.y = -1; m.x = Mathf.Clamp(m.x, -1, 1); m.y = Mathf.Clamp(m.y, -1, 1);
            bool derrape = Input.GetKey(TeclaDerrape) || usaRaton && Input.GetKey(KeyCode.Space) || MandoMantenido(4) || MandoMantenido(5);
            if (gp.Fase == GestorPartida.Estado.CuentaAtras)
            {
                // dando gas justo antes de salir, se sale con turbo
                if (tFinFurgo > 0) { tFinFurgo = 0; camFurgo.Cortar(); Baile = 0; if (red) red.baile.Value = 0; }   // otra ronda sin salir de la ciudad
                salio = false; tGas = m.y > 0.5f ? Mathf.Max(0, tGas) + dt : -1; f.Quema = m.y > 0.5f && !RepartoIntro.EnMarcha; f.gas = m.y; f.Conducir(Vector2.zero, false, false, dt); if (Input.GetKeyDown(TeclaCamara) || MandoPulsado(6)) CambiarVistaFurgo(); return true;
            }
            f.Quema = false; if (!jugando) { f.Conducir(gp.Jugando && !gp.EnPausa && !Red.Activa || CentroPatasArriba.EscenaDe(f) ? Vector2.zero : f.Rapidez > 0.3f ? new Vector2(0, -Mathf.Sign(f.Avance)) : Vector2.zero, false, false, dt); return true; }
            if (!salio) { salio = true; if (tGas > 0.03f && tGas < 0.75f) Reparto.Instancia.SalidaPerfecta(f); }
            if (FurgoDesdeArriba && m.sqrMagnitude > 0.04f)
            {
                // desde arriba se conduce hacia donde se pulsa; atrás del todo y parado, marcha atrás
                float an = Mathf.DeltaAngle(f.rumbo, Mathf.Atan2(m.x, m.y) * Mathf.Rad2Deg), g = Mathf.Min(1, m.magnitude); m = Mathf.Abs(an) > 150 && f.Avance < 4 ? new Vector2(-Mathf.Clamp(Mathf.DeltaAngle(an, 180) / 25, -1, 1), -g) : new Vector2(Mathf.Clamp(an / 28, -1, 1), Mathf.Abs(an) > 95 ? g * 0.45f : g);
            }
            bool turbo = false; if (Piloto != null) { bool lleva = Piloto(this, f, out m, out derrape, out turbo); if (lleva) { f.Conducir(m, derrape, turbo, dt); StatMetros += f.Rapidez * dt; return true; } }
            if (PulsaTrabajo) { if (Reparto.Instancia.AveriaDe(f) != null) Reparto.Instancia.Llave(this); else turbo = true; }
            if (Input.GetKeyDown(accion) || MandoPulsado(3)) Reparto.Instancia.Bocina(this); if (Input.GetKeyDown(TeclaCamara) || MandoPulsado(6)) CambiarVistaFurgo();
            f.Conducir(m, derrape, turbo, dt); StatMetros += f.Rapidez * dt; return true;
        }
        /// <summary>Quién conduce en las pruebas automáticas (null = quien juega).</summary>
        public delegate bool Conduce(Jugador j, Furgo f, out Vector2 mando, out bool derrape, out bool turbo);
        public static Conduce Piloto;
        void CambiarVistaFurgo() { FurgoDesdeArriba = !FurgoDesdeArriba; camFurgo.Cortar(); }
        /// <summary>Para las escenas: la cámara de la furgoneta sigue desde donde la dejen.</summary>
        public void CamaraFurgoDesde(Transform t, float fov) => camFurgo.Desde(t, fov);
        public void CortarCamaraFurgo() => camFurgo.Cortar();

        void Subirse()
        {
            alVolante = true; tGas = -1; tFinFurgo = 0; salio = false; if (cc) { ccAntes = cc.enabled; cc.enabled = false; } camFurgo.Cortar(); Baile = 0; if (EsPropio) { if (red) red.baile.Value = 0; JugadoresLocales.Partir(true); }
        }
        void Bajarse()
        {
            alVolante = false; Levantarse(); if (cc) cc.enabled = ccAntes; if (EsPropio) { JugadoresLocales.Partir(false); if (camara) AplicarVista(); }
        }
        void Levantarse() { if (conductor != null && conductor.a) { conductor.t.localPosition = sitioModelo; conductor.t.localRotation = giroModelo; } if (cuerpoModelo) cuerpoModelo.enabled = true; conductor = null; cuerpoModelo = null; }

        /// <summary>Sienta a quien conduce y coloca la cámara. Va después de que la furgoneta se haya movido (Furgo tiene el turno antes).</summary>
        bool VolanteTarde()
        {
            if (!alVolante) return false; var f = Furgo.De(this); if (!f) return true; transT = 0; Sentar(f); if (!EsPropio || !camara) return true;
            var gp = GestorPartida.Instancia; float dt = Time.deltaTime; bool arribaDelTodo = FurgoDesdeArriba;
            if (RepartoIntro.EnMarcha) { if (numeroLocal == 0) RepartoIntro.Instancia.Camara(camara); else camara.enabled = false; camFurgo.Cortar(); return true; }
            if (!camara.enabled) camara.enabled = true;
            if (CentroPatasArriba.EscenaDe(f)) { CentroPatasArriba.Instancia.Camara(camara, this); return true; }
            if (gp.Fase == GestorPartida.Estado.Fin) { camFurgo.Orbitar(camara, f, tFinFurgo, dt); return true; }
            float raton = 0; if (usaRaton && gp.ControlActivo && !arribaDelTodo) raton = Input.GetAxis("Mouse X") * sensibilidad * Opciones.Sensibilidad * 0.6f;
            camFurgo.Seguir(camara, f, arribaDelTodo, dt, raton, Opciones.CampoVision); Reparto.Instancia.Flecha(f, camara, arribaDelTodo); return true;
        }
        void Sentar(Furgo f)
        {
            if (!animator) return; if (conductor == null || conductor.a != animator) { Levantarse(); sitioModelo = animator.transform.localPosition; giroModelo = animator.transform.localRotation; cuerpoModelo = animator.GetComponent<CuerpoJugador>(); if (cuerpoModelo) cuerpoModelo.enabled = false; conductor = new Actor(animator); }
            if (conductor.cabeza && conductor.cabeza.localScale.x < 0.1f) conductor.cabeza.localScale *= 1000f;   // en primera persona se la encoge
            var gp = GestorPartida.Instancia; bool fin = gp && gp.Fase == GestorPartida.Estado.Fin; animator.SetFloat("Velocidad", 0); animator.SetBool("Trabajando", false); animator.SetBool("EnElAire", false); if (TieneParametro("Llevando")) animator.SetBool("Llevando", false); if (TieneParametro("Rociando")) animator.SetBool("Rociando", false); if (TieneParametro("Patinando")) animator.SetBool("Patinando", false); animator.SetBool("Celebrando", fin && Reparto.Nota(Reparto.Instancia.Euros) > 0 && Baile == 0); animator.SetInteger("Baile", fin ? Baile : 0);
            if (RepartoIntro.Esconde) { conductor.Soltar(); conductor.t.position = f.transform.position + Vector3.down * 60; return; }
            var c = f.Cuerpo; if (fin) { tFinFurgo += Time.deltaTime; conductor.Soltar(); var techo = c.TransformPoint(new Vector3(0, 2.43f, -0.55f)); float da = f.rumbo + 180; if (EsPropio && camara) { var ve = camara.transform.position - techo; da = Mathf.Atan2(ve.x, ve.z) * Mathf.Rad2Deg; } conductor.t.SetPositionAndRotation(techo, Quaternion.Euler(0, da + 20 * Mathf.Sin(tFinFurgo), 0)); return; }
            PosturaAlVolante(conductor, f, f.Mia ? f.volante : Mathf.Clamp(Vector2.Dot(f.vel, new Vector2(f.Frente.y, -f.Frente.x)) * -0.2f, -1, 1), f.Avance < -1, 0);
        }
        /// <summary>Sentado, con las manos siguiendo el volante. «arriba» se las levanta (0 en el volante, 1 en alto).</summary>
        public static void PosturaAlVolante(Actor quien, Furgo f, float v, bool atras, float arriba)
        {
            var c = f.Cuerpo; float g = v * 62 * Mathf.Deg2Rad; Vector4 Mano(float a) => new Vector4(0.02f + Mathf.Cos(a - g) * 0.19f, 0.84f + Mathf.Sin(a - g) * 0.19f * 0.88f, 0.50f - Mathf.Sin(a - g) * 0.19f * 0.47f, 1);
            var p = new Postura { y = 0.60f - quien.AltoCadera + (f.aire ? 0.05f : 0), pecho = 4 - f.gas * 3, ladea = v * -9, giro = v * 10 + (atras ? 26 : 0), cabY = v * 20 + (atras ? 62 : 0), cabX = f.aire ? 10 : 2, cabZ = v * -7, pi = new Vector4(-0.13f, 0.02f, 0.36f, 1), pd = new Vector4(0.13f, 0.02f, 0.38f + (f.gas > 0.1f ? 0.04f : 0), 1), mi = Mano(Mathf.PI * 0.94f), md = atras ? new Vector4(0.42f, 0.86f, -0.10f, 1) : Mano(Mathf.PI * 0.06f), ci = new Vector3(-0.5f, -0.7f, 0), cd = new Vector3(0.5f, -0.7f, 0) };
            if (arriba > 0) { var q = p; float s = Time.time * 17; q.mi = new Vector4(-0.30f, 1.36f + 0.05f * Mathf.Sin(s), 0.22f, 1); q.md = new Vector4(0.30f, 1.36f + 0.05f * Mathf.Cos(s), 0.22f, 1); q.ci = new Vector3(-0.8f, -0.2f, 0); q.cd = new Vector3(0.8f, -0.2f, 0); q.cabX = -8; q.pecho = -4; p = Postura.Entre(p, q, arriba); }
            quien.Poner(c.TransformPoint(new Vector3(-0.46f, 0.62f, 0.86f)), c.rotation, p);
        }
    }
}
