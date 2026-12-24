using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Grupo de averías que se reconocen igual sin leer: mismo color de luces, mismo efecto y mismo sonido.</summary>
    public enum FamiliaAveria { Cable, Pieza, Energia, Calor, Virus, Red, Desconocida }

    public static class Familias
    {
        public static FamiliaAveria De(AveriaDef a)
        {
            if (!a) return FamiliaAveria.Pieza;
            if (a.diagnostico) return FamiliaAveria.Desconocida;
            switch (a.dispositivo)
            {
                case TipoDispositivo.Switch:
                case TipoDispositivo.Fibra: return FamiliaAveria.Red;
                case TipoDispositivo.Climatizacion: return FamiliaAveria.Calor;
                case TipoDispositivo.SAI: return FamiliaAveria.Energia;
            }
            var n = (a.nombre ?? "").ToLowerInvariant();
            if (n.Contains("virus") || n.Contains("hackeo") || n.Contains("parche")) return FamiliaAveria.Virus;
            if (n.Contains("calenta") || n.Contains("disipador") || n.Contains("incendio")) return FamiliaAveria.Calor;
            if (n.Contains("fuente") || n.Contains("cortocircuito") || n.Contains("corriente") || n.Contains("quemado")) return FamiliaAveria.Energia;
            if (n.Contains("cable") || n.Contains("desenchufado")) return FamiliaAveria.Cable;
            return FamiliaAveria.Pieza;
        }

        /// <summary>Color de las luces del equipo mientras tiene esa avería (el rojo se guarda para "caído").</summary>
        public static Color Luz(FamiliaAveria f) => f switch
        {
            FamiliaAveria.Cable => new Color(1f, 0.7f, 0.1f),
            FamiliaAveria.Energia => new Color(1f, 0.95f, 0.3f),
            FamiliaAveria.Calor => new Color(1f, 0.4f, 0.05f),
            FamiliaAveria.Virus => new Color(0.95f, 0.15f, 0.9f),
            FamiliaAveria.Red => new Color(0.15f, 0.7f, 1f),
            FamiliaAveria.Desconocida => new Color(0.9f, 0.9f, 1f),
            _ => new Color(1f, 0.7f, 0.1f),
        };

        public static GestorSonido.Sonido Sonido(FamiliaAveria f) => f switch
        {
            FamiliaAveria.Cable => GestorSonido.Sonido.AvCable,
            FamiliaAveria.Energia => GestorSonido.Sonido.AvEnergia,
            FamiliaAveria.Calor => GestorSonido.Sonido.AvCalor,
            FamiliaAveria.Virus => GestorSonido.Sonido.AvVirus,
            FamiliaAveria.Red => GestorSonido.Sonido.AvRed,
            FamiliaAveria.Desconocida => GestorSonido.Sonido.AvDesconocida,
            _ => GestorSonido.Sonido.Averia,
        };

        public static bool EchaChispas(FamiliaAveria f) => f == FamiliaAveria.Cable || f == FamiliaAveria.Pieza || f == FamiliaAveria.Energia;
    }
}
