using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Efectos creados por código: luz de alarma giratoria, chispas y humo.</summary>
    public static class Ambiente
    {
        public static Material Particulas;
        public static Material MaterialParticulas => MatParticulas;

        static Material MatParticulas
        {
            get
            {
                if (!Particulas)
                {
                    var sh = Shader.Find("Particles/Standard Unlit");
                    if (!sh) sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended Premultiply");
                    if (!sh) sh = Shader.Find("Sprites/Default");
                    Particulas = new Material(sh);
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
            var main = ps.main;
            main.duration = 1f; main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.4f), new Color(1f, 0.6f, 0.1f));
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

        public static ParticleSystem Humo(Transform padre, Vector3 pos)
        {
            // columna corta y bastante transparente: con varios servidores ardiendo se sigue viendo la sala
            var ps = Sistema(padre, pos, "Humo");
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.2f, 0.2f, 0.2f, 0.32f), new Color(0.35f, 0.35f, 0.35f, 0.22f));
            main.maxParticles = 30;
            var em = ps.emission; em.rateOverTime = 7;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.18f;
            ps.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var tam = ps.sizeOverLifetime; tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.7f, 1, 1.3f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.gray, 0), new GradientColorKey(new Color(0.15f, 0.15f, 0.15f), 1) },
                      new[] { new GradientAlphaKey(0.32f, 0), new GradientAlphaKey(0.18f, 0.5f), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Play();
            return ps;
        }
    }
}
