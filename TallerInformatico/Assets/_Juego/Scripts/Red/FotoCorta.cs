using System;

namespace TallerInformatico
{
    /// <summary>
    /// Encoge la foto de la partida. En vez de mandársela entera a cada jugador 15 veces por segundo, se manda solo lo que
    /// no estaba ya en la anterior: con seis en la sala, la foto entera era lo que más conexión gastaba.
    ///
    /// Una foto corta es una lista de trozos: "estos bytes son nuevos" y "copia tantos de la foto anterior". Lo normal es
    /// seguir copiando por donde se iba; si algo aparece o desaparece por el medio, se busca dónde ha quedado el resto.
    /// Quien la recibe la vuelve a montar con la anterior y comprueba la suma: si no cuadra, pide una entera (Red.LeerCorta).
    /// </summary>
    public static class FotoCorta
    {
        const int Bits = 12;
        static readonly int[] tabla = new int[1 << Bits];   // dónde salen por última vez cada cuatro bytes de la foto anterior

        static int Clave(byte[] b, int i) => (int)((uint)(b[i] | b[i + 1] << 8 | b[i + 2] << 16 | b[i + 3] << 24) * 2654435761u >> (32 - Bits));

        static int Iguales(byte[] a, int i, int finA, byte[] b, int k, int finB)
        {
            int ini = i;
            while (i < finA && k < finB && a[i] == b[k]) { i++; k++; }
            return i - ini;
        }

        /// <summary>Escribe en 'sal' lo que cambia de 'antes' a 'ahora' y devuelve cuántos bytes ocupa. 'sal' crece si hace falta.</summary>
        public static int Encoger(byte[] ahora, int largo, byte[] antes, int largoAntes, ref byte[] sal)
        {
            int peor = largo * 2 + 64;   // de sobra: cada trozo copiado ocupa menos que lo que copia
            if (sal == null || sal.Length < peor) sal = new byte[peor];
            Array.Clear(tabla, 0, tabla.Length);
            for (int k = 0; k + 4 <= largoAntes; k++) tabla[Clave(antes, k)] = k + 1;

            int n = 0, i = 0, nuevos = 0, sigue = 0;   // nuevos: dónde empiezan los que aún no se han escrito; sigue: por dónde se va en la anterior
            while (i < largo)
            {
                int cuantos = sigue < largoAntes ? Iguales(ahora, i, largo, antes, sigue, largoAntes) : 0, desde = sigue;
                bool vale = cuantos >= 4 || cuantos > 0 && i + cuantos == largo;
                if (cuantos < 12 && i + 4 <= largo)
                {
                    int k = tabla[Clave(ahora, i)] - 1;
                    if (k >= 0 && k != sigue)
                    {
                        int otros = Iguales(ahora, i, largo, antes, k, largoAntes);
                        if (otros >= 10 && otros > cuantos + 4) { cuantos = otros; desde = k; vale = true; }
                    }
                }
                if (!vale) { i++; sigue++; continue; }
                n = Trozo(sal, n, ahora, nuevos, i - nuevos);
                n = Numero(sal, n, cuantos);
                int salto = desde - sigue;
                n = Numero(sal, n, salto << 1 ^ salto >> 31);
                i += cuantos; sigue = desde + cuantos; nuevos = i;
            }
            if (nuevos < largo) n = Trozo(sal, n, ahora, nuevos, largo - nuevos);
            return n;
        }

        /// <summary>Monta la foto entera en 'sal' con los trozos y la anterior. Devuelve false si algo no cuadra.</summary>
        public static bool Estirar(byte[] trozos, int cuantos, byte[] antes, int largoAntes, byte[] sal, int largo)
        {
            if (sal == null || sal.Length < largo) return false;
            int p = 0, n = 0, sigue = 0;
            while (n < largo)
            {
                if (!Leer(trozos, cuantos, ref p, out int nuevos) || nuevos > cuantos - p || nuevos > largo - n) return false;
                Buffer.BlockCopy(trozos, p, sal, n, nuevos);
                p += nuevos; n += nuevos; sigue += nuevos;
                if (n == largo) break;
                if (!Leer(trozos, cuantos, ref p, out int copia) || !Leer(trozos, cuantos, ref p, out int salto)) return false;
                int desde = sigue + ((int)((uint)salto >> 1) ^ -(salto & 1));
                if (copia <= 0 || desde < 0 || desde > largoAntes - copia || copia > largo - n) return false;
                Buffer.BlockCopy(antes, desde, sal, n, copia);
                n += copia; sigue = desde + copia;
            }
            return p == cuantos;
        }

        /// <summary>Suma de comprobación de una foto.</summary>
        public static uint Suma(byte[] b, int largo)
        {
            uint h = 2166136261u;
            for (int i = 0; i < largo; i++) h = (h ^ b[i]) * 16777619u;
            return h;
        }

        static int Trozo(byte[] sal, int n, byte[] b, int desde, int cuantos)
        {
            n = Numero(sal, n, cuantos);
            Buffer.BlockCopy(b, desde, sal, n, cuantos);
            return n + cuantos;
        }

        // números de siete en siete bits: los pequeños ocupan un byte
        static int Numero(byte[] sal, int n, int v)
        {
            uint u = (uint)v;
            while (u >= 0x80) { sal[n++] = (byte)(u | 0x80); u >>= 7; }
            sal[n++] = (byte)u;
            return n;
        }

        static bool Leer(byte[] b, int fin, ref int p, out int v)
        {
            uint u = 0; v = 0;
            for (int d = 0; d < 35; d += 7)
            {
                if (p >= fin) return false;
                byte x = b[p++];
                u |= (uint)(x & 0x7F) << d;
                if ((x & 0x80) == 0) { v = (int)u; return v >= 0; }
            }
            return false;
        }
    }
}
