using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Efectos creados por código: luz de alarma giratoria, chispas y humo.</summary>
    public static class Ambiente
    {
        public static Material Particulas;
        public static Material MaterialParticulas => MatParticulas;

        static Texture2D texParticula;
        static Texture2D TexturaSuave()
        {
            if (texParticula) return texParticula;
            const int N = 64;
            texParticula = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[N * N];
            float inv = 2f / (N - 1);
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = x * inv - 1f, dy = y * inv - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((1f - r) * 1.7f);   // centro lleno y borde suave
                a = a * a * (3f - 2f * a);   // smoothstep radial
                px[y * N + x] = new Color(1f, 1f, 1f, a);
            }
            texParticula.SetPixels(px);
            texParticula.Apply(false, true);
            return texParticula;
        }

        static Material MatParticulas
        {
            get
            {
                if (!Particulas)
                {
                    // "Sprites/Default" siempre va en el ejecutable y mezcla con transparencia. "Particles/Standard Unlit" no sirve:
                    // su variante transparente no entra en la compilación y el humo salía como cuadrados opacos.
                    Particulas = new Material(Shader.Find("Sprites/Default")) { name = "Partículas suaves" };
                    Particulas.mainTexture = TexturaSuave();
                    Particulas.renderQueue = 3000;
                }
                return Particulas;
            }
        }

        public static Light LuzAlarma(Transform padre, float alto)
        {
            var go = new GameObject("Luz de alarma");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = new Vector3(0, alto, 0);
            Paleta.Forma(PrimitiveType.Cylinder, padre, new Vector3(0, alto, 0), new Vector3(0.18f, 0.08f, 0.18f), new Color(0.8f, 0.05f, 0.05f));
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = new Color(1f, 0.15f, 0.1f);
            l.intensity = 4f;
            l.range = 9f;
            l.spotAngle = 55f;
            l.renderMode = LightRenderMode.ForceVertex;   // barata
            l.shadows = LightShadows.None;
            return l;
        }

        static ParticleSystem Sistema(Transform padre, Vector3 pos, string nombre)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = MatParticulas;
            return ps;
        }

        public static ParticleSystem Chispas(Transform padre, Vector3 pos)
        {
            var ps = Sistema(padre, pos, "Chispas");
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.velocityScale = 0.03f;
            rend.lengthScale = 1.2f;
            var main = ps.main;
            main.duration = 1f; main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.07f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.8f, 1.4f, 0.45f), new Color(1.6f, 0.7f, 0.12f));
            main.gravityModifier = 1.5f;
            main.maxParticles = 60;
            var em = ps.emission;
            em.rateOverTime = 0;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 6, 12, 1, 0.01f) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35; sh.radius = 0.05f;
            ps.transform.localRotation = Quaternion.Euler(0, 180, 0);
            main.duration = 1.3f;
            ps.Play();
            return ps;
        }

        /// <summary>Llamas: lenguas que suben, de amarillo a rojo, y se apagan.</summary>
        public static ParticleSystem Fuego(Transform padre, Vector3 pos)
        {
            var ps = Sistema(padre, pos, "Fuego");
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.startColor = Color.white;
            main.maxParticles = 50;
            var em = ps.emission; em.rateOverTime = 45;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.6f, 0.5f, 0.2f);
            ps.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var tam = ps.sizeOverLifetime; tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.25f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0), new GradientColorKey(new Color(1f, 0.45f, 0.08f), 0.4f), new GradientColorKey(new Color(0.6f, 0.08f, 0.03f), 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.95f, 0.12f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Play();
            return ps;
        }
        public static ParticleSystem Humo(Transform padre, Vector3 pos)
        {
            // columna corta y bastante transparente: con varios servidores ardiendo se sigue viendo la sala
            var ps = Sistema(padre, pos, "Humo");
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.2f, 0.2f, 0.2f, 0.32f), new Color(0.35f, 0.35f, 0.35f, 0.22f));
            main.maxParticles = 30;
            var em = ps.emission; em.rateOverTime = 7;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.18f;
            ps.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var tam = ps.sizeOverLifetime; tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.7f, 1, 1.3f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.6f, 0.6f, 0.6f), 1) },
                      new[] { new GradientAlphaKey(0.65f, 0), new GradientAlphaKey(0.4f, 0.5f), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Play();
            return ps;
        }

        /// <summary>Nubecitas de polvo a los pies al correr (se sueltan con Emit en cada paso).</summary>
        public static ParticleSystem PolvoPasos(Transform padre)
        {
            var ps = Sistema(padre, new Vector3(0, 0.06f, -0.15f), "Polvo al correr");
            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;   // la nube se queda atrás
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.86f, 0.84f, 0.8f, 0.55f), new Color(0.7f, 0.68f, 0.64f, 0.4f));
            main.gravityModifier = -0.05f;
            main.maxParticles = 40;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.12f;
            var tam = ps.sizeOverLifetime; tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.6f, 1, 1.8f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0.5f, 0.4f), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Play();
            return ps;
        }

        /// <summary>El chorro que sale de la boquilla del extintor (lo mueve <see cref="ChorroExtintor"/>; empieza sin emitir).</summary>
        public static ParticleSystem ChorroCO2(Transform padre)
        {
            var ps = Sistema(padre, Vector3.zero, "Chorro CO2");
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.velocityScale = 0.035f;
            rend.lengthScale = 1.4f;
            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;   // la estela se queda atrás al girar
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6.5f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.95f), new Color(0.85f, 0.93f, 1f, 0.8f));
            main.gravityModifier = 0.35f;
            main.maxParticles = 260;
            var em = ps.emission; em.rateOverTime = 0;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 7f; sh.radius = 0.015f;
            var tam = ps.sizeOverLifetime; tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.6f, 1, 4.5f));
            var frena = ps.limitVelocityOverLifetime; frena.enabled = true; frena.limit = 2.2f; frena.dampen = 0.18f;   // se abre en nube al final
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.88f, 0.94f, 1f), 1) },
                      new[] { new GradientAlphaKey(0.95f, 0), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Play();
            return ps;
        }

        /// <summary>Nubecilla blanca que se queda flotando alrededor de la boquilla mientras dispara.</summary>
        public static ParticleSystem NubeCO2(Transform padre)
        {
            var ps = Sistema(padre, Vector3.zero, "Nube CO2");
            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
            main.startColor = new Color(0.95f, 0.97f, 1f, 0.5f);
            main.gravityModifier = -0.05f;
            main.maxParticles = 60;
            var em = ps.emission; em.rateOverTime = 0;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.05f;
            var tam = ps.sizeOverLifetime; tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.7f, 1, 2.4f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0.55f, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Play();
            return ps;
        }

        /// <summary>Chorro de espuma blanca CO2 al apagar un servidor en llamas con el extintor.</summary>
        public static ParticleSystem Espuma(Transform padre, Vector3 pos)
        {
            var ps = Sistema(padre, pos, "EspumaExtintor");
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.98f, 1f, 0.85f), new Color(0.82f, 0.9f, 0.98f, 0.55f));
            main.maxParticles = 80;
            var em = ps.emission; em.rateOverTime = 45; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 22f; sh.radius = 0.08f;
            var tam = ps.sizeOverLifetime; tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 1.5f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.85f, 0.92f, 1f), 1) },
                      new[] { new GradientAlphaKey(0.85f, 0), new GradientAlphaKey(0.45f, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Play();
            return ps;
        }
    }
}
