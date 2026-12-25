using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TallerInformatico
{
    /// <summary>Lo que lleva puesto un jugador (0 = nada en ese hueco). Cabe en un número, así viaja por la red en una sola variable.</summary>
    public struct Aspecto
    {
        public byte skin, cabeza, cara, espalda, estela, titulo;

        public ulong Paquete => skin | (ulong)cabeza << 8 | (ulong)cara << 16 | (ulong)espalda << 24 | (ulong)estela << 32 | (ulong)titulo << 40;
        public static Aspecto De(ulong p) => new Aspecto
        {
            skin = (byte)p, cabeza = (byte)(p >> 8), cara = (byte)(p >> 16), espalda = (byte)(p >> 24), estela = (byte)(p >> 32), titulo = (byte)(p >> 40)
        };

        /// <summary>El mismo aspecto con un hueco cambiado (para probarse algo sin comprarlo).</summary>
        public Aspecto Con(Cosmeticos.Tipo t, int n)
        {
            var a = this; byte b = (byte)n;
            switch (t)
            {
                case Cosmeticos.Tipo.Skin: a.skin = b; break;
                case Cosmeticos.Tipo.Cabeza: a.cabeza = b; break;
                case Cosmeticos.Tipo.Cara: a.cara = b; break;
                case Cosmeticos.Tipo.Espalda: a.espalda = b; break;
                case Cosmeticos.Tipo.Estela: a.estela = b; break;
                case Cosmeticos.Tipo.Titulo: a.titulo = b; break;
            }
            return a;
        }

        public int En(Cosmeticos.Tipo t) => t switch
        {
            Cosmeticos.Tipo.Skin => skin, Cosmeticos.Tipo.Cabeza => cabeza, Cosmeticos.Tipo.Cara => cara,
            Cosmeticos.Tipo.Espalda => espalda, Cosmeticos.Tipo.Estela => estela, Cosmeticos.Tipo.Titulo => titulo, _ => 0
        };
    }

    /// <summary>
    /// La tienda de cosméticos: qué se vende, qué tienes comprado y qué llevas puesto (todo en PlayerPrefs, como el dinero).
    /// Nada de esto da ventaja: solo cambia cómo se te ve.
    /// Para añadir algo basta con otra línea en el catálogo (al final de su tipo: el número es lo que se guarda y viaja por la red).
    /// </summary>
    public static class Cosmeticos
    {
        public enum Tipo { Skin, Cabeza, Cara, Espalda, Estela, Baile, Titulo }

        public class Articulo
        {
            /// <summary>Nombre de archivo y clave guardada: no se cambia.</summary>
            public string clave;
            public Tipo tipo;
            /// <summary>1, 2, 3... dentro de su tipo. En los bailes, su número en Bailes.</summary>
            public int numero;
            public string nombre, descripcion;
            public int precio;
        }

        static readonly List<Articulo> catalogo = new List<Articulo>();
        static readonly Dictionary<Tipo, Articulo[]> porTipo = new Dictionary<Tipo, Articulo[]>();
        /// <summary>Todo lo que hay a la venta.</summary>
        public static IReadOnlyList<Articulo> Catalogo => catalogo;

        static Cosmeticos()
        {
            int n = 0;
            void Pon(Tipo t, string clave, string nombre, int precio, string descripcion) =>
                catalogo.Add(new Articulo { clave = clave, tipo = t, numero = ++n, nombre = nombre, precio = precio, descripcion = descripcion });

            // ---- skins (los números, en el mismo orden que en el shader Taller/SkinJugador) ----
            Pon(Tipo.Skin, "camuflaje", "Camuflaje digital", 400, "Para que no te encuentre ni el jefe entre los racks.");
            Pon(Tipo.Skin, "cuadros", "Franela y vaqueros", 400, "Camisa de cuadros de tu color. Admin de sistemas desde 1994.");
            Pon(Tipo.Skin, "obra", "Alta visibilidad", 500, "Chaleco reflectante. Mejor que te vean cuando se va la luz.");
            Pon(Tipo.Skin, "placa", "Placa base", 800, "Pistas, chips y leds que parpadean. No la mojes.");
            Pon(Tipo.Skin, "pantallazo", "Pantallazo azul", 900, "El uniforme tiene un problema y necesita reiniciarse.");
            Pon(Tipo.Skin, "codigo", "Código en cascada", 1200, "Tú ya no ves el código. Lo llevas puesto.");
            Pon(Tipo.Skin, "galaxia", "Nebulosa", 1500, "La nube, pero de verdad.");
            Pon(Tipo.Skin, "lava", "Sobrecalentado", 1500, "Alguien se olvidó de limpiar los filtros.");
            Pon(Tipo.Skin, "neon", "Neón", 1800, "Líneas de luz de tu color que te recorren el traje.");
            Pon(Tipo.Skin, "glitch", "Glitch", 2200, "Error de vídeo permanente. Actualiza los controladores.");
            Pon(Tipo.Skin, "cromo", "Cromo", 2500, "De la cabeza a los pies. Se ven los fluorescentes en ti.");
            Pon(Tipo.Skin, "holograma", "Holograma", 3000, "Hoy teletrabajas.");
            Pon(Tipo.Skin, "oro", "Oro macizo", 3500, "La estatua del empleado del mes.");
            // con mochila a juego, en el mismo orden (abajo, en la espalda)
            Pon(Tipo.Skin, "bombero", "Bombero", 600, "Para cuando el servidor echa humo de verdad.");
            Pon(Tipo.Skin, "astronauta", "Astronauta", 1400, "Lo de la nube se te ha ido de las manos.");
            Pon(Tipo.Skin, "cocinero", "Cocinero", 500, "Hoy hay sopa de cables y RAM a la plancha.");
            Pon(Tipo.Skin, "abeja", "Abeja obrera", 700, "Trabaja sin parar y zumba más que los ventiladores.");
            Pon(Tipo.Skin, "esqueleto", "Esqueleto", 900, "El becario que esperaba una respuesta de soporte.");
            Pon(Tipo.Skin, "pirata", "Pirata", 900, "Tranquilo, todas tus licencias están en regla.");
            Pon(Tipo.Skin, "ninja", "Ninja de los racks", 1000, "Repara el servidor y nadie sabe que has estado allí.");
            Pon(Tipo.Skin, "reparto", "Reparto urgente", 600, "La pieza llega en diez minutos o la pagas tú.");
            Pon(Tipo.Skin, "papanoel", "Papá Noel", 800, "Este año todos han pedido más memoria.");
            Pon(Tipo.Skin, "ochentero", "Ochentero", 1300, "Cuando un mega era muchísimo.");
            Pon(Tipo.Skin, "monte", "Excursionista", 600, "Buscando cobertura desde 1998.");
            Pon(Tipo.Skin, "gala", "De gala", 1100, "Para la cena de empresa o para pedir un aumento.");
            Pon(Tipo.Skin, "buzo", "Buzo", 900, "Se ha dejado el aire acondicionado goteando.");
            Pon(Tipo.Skin, "robot", "Robot de lata", 1400, "Fabricado antes de que inventaran las actualizaciones.");
            Pon(Tipo.Skin, "dinosaurio", "Dinosaurio", 1200, "Todavía usa disquetes.");
            // ---- accesorios (la clave es el nombre del objeto en Resources/Cosmeticos/Accesorios) ----
            n = 0;
            Pon(Tipo.Cabeza, "gorra", "Gorra de programador", 250, "Cierra todas las etiquetas que abre.");
            Pon(Tipo.Cabeza, "casco", "Casco de obra", 300, "Con linterna. Por si se cae el techo técnico.");
            Pon(Tipo.Cabeza, "navidad", "Gorro de Navidad", 300, "Guardia el 24 por la noche, pero con estilo.");
            Pon(Tipo.Cabeza, "helice", "Gorra con hélice", 450, "Refrigeración activa para la cabeza.");
            Pon(Tipo.Cabeza, "orejas", "Orejas de gato", 600, "Diadema con luces. Miau.");
            Pon(Tipo.Cabeza, "cascos", "Cascos con luces", 700, "Las luces dan más fotogramas, eso lo sabe todo el mundo.");
            Pon(Tipo.Cabeza, "pato", "Patito de goma", 750, "Explícale el fallo y se arregla solo.");
            Pon(Tipo.Cabeza, "carton", "Caja de cartón", 800, "Este lado arriba.");
            Pon(Tipo.Cabeza, "chistera", "Chistera con cable", 900, "Etiqueta de gala, categoría 6.");
            Pon(Tipo.Cabeza, "corona", "Corona del rack", 2500, "Para quien manda en la sala.");
            n = 0;
            Pon(Tipo.Cara, "sol", "Gafas de sol", 250, "En una sala sin ventanas.");
            Pon(Tipo.Cara, "bigote", "Bigote imponente", 300, "Diez años más de experiencia al instante.");
            Pon(Tipo.Cara, "pixel", "Gafas pixeladas", 500, "Para cuando reparas a falta de un segundo.");
            Pon(Tipo.Cara, "careta", "Careta de soldar", 600, "Soldadura de precisión. O no.");
            Pon(Tipo.Cara, "visor", "Visor de realidad virtual", 900, "Dentro también hay servidores rotos.");
            // la foto de una persona no se sube al repositorio ni va en las versiones públicas: sin ella, el artículo no sale
            if (Resources.Load<Texture2D>("Cosmeticos/Caretas/cara_lisboa")) Pon(Tipo.Cara, "cara_lisboa", "Cara recortada", 0, "Impresa en la fotocopiadora y recortada a tijera.");   // con foto: ver Caretas
            n = 0;
            Pon(Tipo.Espalda, "capa", "Capa de superusuario", 700, "Con todos los permisos.");
            Pon(Tipo.Espalda, "destornillador", "Destornillador gigante", 800, "Para tornillos de responsabilidad.");
            Pon(Tipo.Espalda, "torre", "PC a la espalda", 1200, "Portátil, lo que se dice portátil, es.");
            Pon(Tipo.Espalda, "cohete", "Propulsor de extintores", 1500, "Suelta CO2 cuando corres.");
            Pon(Tipo.Espalda, "alas", "Alas de cable", 2000, "Quince metros de latiguillos bien aprovechados.");
            Pon(Tipo.Espalda, "bombona", "Equipo de aire", 500, "A juego con el traje de bombero.");
            Pon(Tipo.Espalda, "soporte", "Soporte vital", 900, "El único soporte que contesta siempre.");
            Pon(Tipo.Espalda, "olla", "La olla", 400, "Con cuchara y cucharón. A juego con el cocinero.");
            Pon(Tipo.Espalda, "colmena", "Colmena con alas", 700, "Lleva una abeja de guardia dando vueltas.");
            Pon(Tipo.Espalda, "ataud", "Ataúd de viaje", 700, "Para los discos duros que no volvieron.");
            Pon(Tipo.Espalda, "cofre", "Cofre del tesoro", 900, "Lleno de monedas y de tarjetas gráficas.");
            Pon(Tipo.Espalda, "katanas", "Dos katanas", 1000, "Para cortar cables. Solo los que tocan.");
            Pon(Tipo.Espalda, "termica", "Mochila de reparto", 500, "Mantiene las piezas calientes. No se sabe para qué.");
            Pon(Tipo.Espalda, "saco", "Saco de regalos", 700, "Todos envueltos y con el tique dentro.");
            Pon(Tipo.Espalda, "radiocasete", "Radiocasete", 1000, "Se rebobina con un boli.");
            Pon(Tipo.Espalda, "montana", "Mochila de monte", 600, "Esterilla, cantimplora y cuerda.");
            Pon(Tipo.Espalda, "violin", "Contrabajo de bolsillo", 900, "Para tocarlo mientras se hunde el servidor.");
            Pon(Tipo.Espalda, "botellas", "Equipo de buceo", 700, "Dos botellas, regulador y aletas.");
            Pon(Tipo.Espalda, "pila", "Pila gigante", 900, "Al ochenta por ciento desde hace veinte años.");
            Pon(Tipo.Espalda, "puas", "Cresta y cola", 900, "Cuidado al girarte entre los racks.");
            // ---- estelas (mismo orden que Estelas.Crear) ----
            n = 0;
            Pon(Tipo.Estela, "e_bits", "Unos y ceros", 500, "Vas soltando datos por el pasillo.");
            Pon(Tipo.Estela, "e_chispas", "Chispas", 600, "Algo está haciendo mal contacto.");
            Pon(Tipo.Estela, "e_confeti", "Confeti", 600, "Cada turno es una fiesta.");
            Pon(Tipo.Estela, "e_burbujas", "Burbujas", 600, "Refrigeración líquida con fugas.");
            Pon(Tipo.Estela, "e_nieve", "Nieve", 700, "El aire acondicionado, a tope.");
            Pon(Tipo.Estela, "e_fuego", "Rastro de fuego", 1200, "Tranquilo, este no quema.");
            // ---- títulos (salen debajo del nombre, en red) ----
            n = 0;
            foreach (var (t, p) in new[] { ("En prácticas", 100), ("Apaga y enciende", 150), ("Sin café no arranco", 200), ("En mi PC funciona", 250), ("Rey del RJ45", 300),
                                           ("Cazavirus", 400), ("Técnico de guardia", 500), ("Error 404", 600), ("Usuario root", 1000), ("Leyenda del rack", 2000) })
                Pon(Tipo.Titulo, "t_" + (n + 1), t, p, "Los demás lo ven debajo de tu nombre.");
            // ---- bailes: del primero de pago en adelante ----
            n = Bailes.Gratis;
            Pon(Tipo.Baile, "b_lunar", "Paso lunar", 600, "Hacia atrás sin moverte del sitio.");
            Pon(Tipo.Baile, "b_cosaco", "El cosaco", 700, "En cuclillas y a patadas. No apto para rodillas de oficina.");
            Pon(Tipo.Baile, "b_onda", "La onda", 600, "Entra por una mano y sale por la otra.");
            Pon(Tipo.Baile, "b_tornillo", "El tornillo", 600, "Como si apagaras una colilla con los dos pies.");
            Pon(Tipo.Baile, "b_flamenco", "Taconeo", 800, "Con mucho arte y todavía más tacón.");
            Pon(Tipo.Baile, "b_sardana", "La sardana", 700, "Brazos arriba y puntitas. Mejor si os ponéis todos en corro.");
            Pon(Tipo.Baile, "b_dj", "DJ del rack", 900, "Una mano en el auricular y la otra en el plato.");
            Pon(Tipo.Baile, "b_zombi", "El zombi", 600, "Así se llega al taller un lunes.");
            Pon(Tipo.Baile, "b_nadar", "A nadar", 600, "Cuatro brazadas y a bucear con la nariz tapada.");
            Pon(Tipo.Baile, "b_batidora", "La batidora", 600, "Los brazos dan vueltas uno sobre otro. A máxima potencia.");
            Pon(Tipo.Baile, "b_guitarra", "Solo de guitarra", 800, "La guitarra es invisible. Los molinetes no.");
            Pon(Tipo.Baile, "b_egipcio", "El egipcio", 600, "Siempre de perfil, como en las paredes.");
            Pon(Tipo.Baile, "b_boxeo", "Boxeo de sombra", 700, "Dos directos, un gancho y la impresora ni se ha enterado.");
            Pon(Tipo.Baile, "b_marioneta", "La marioneta", 800, "Alguien tira de los hilos. Y a veces los suelta.");
            Pon(Tipo.Baile, "b_bateria", "Batería de aire", 700, "Con platillazo a los dos lados.");
            Pon(Tipo.Baile, "b_molino", "El molino", 500, "Los brazos como aspas. Deja sitio alrededor.");
            Pon(Tipo.Baile, "b_comba", "La comba", 600, "A dos pies, a la pata coja y cruzando los brazos.");
            Pon(Tipo.Baile, "b_vals", "El vals", 700, "Un, dos, tres. La pareja la pones tú.");
            Pon(Tipo.Baile, "b_country", "En línea", 700, "Los pulgares en el cinturón, tacón y patada.");
            Pon(Tipo.Baile, "b_wifi", "Buscando wifi", 800, "El móvil en alto hasta que salen las rayitas.");
            Pon(Tipo.Baile, "b_cristales", "Dar cera", 600, "Primero en un sentido y luego en el otro.");
            Pon(Tipo.Baile, "b_foco", "Rey de la pista", 900, "Un dedo al techo, un dedo al suelo.");

            foreach (Tipo t in System.Enum.GetValues(typeof(Tipo))) porTipo[t] = catalogo.Where(a => a.tipo == t).ToArray();
        }

        /// <summary>Lo que se vende de un tipo, en orden.</summary>
        public static Articulo[] De(Tipo t) => porTipo[t];
        public static Articulo Buscar(Tipo t, int numero) { foreach (var a in porTipo[t]) if (a.numero == numero) return a; return null; }
        /// <summary>Nombre del objeto que se cuelga (null si en ese hueco no lleva nada).</summary>
        public static string Pieza(Tipo t, int numero) => Buscar(t, numero)?.clave;
        public static string NombreTitulo(int numero) => numero == 0 ? "" : Idioma.T(Buscar(Tipo.Titulo, numero)?.nombre ?? "");

        // ================= comprar =================
        static string Clave(Articulo a) => "Taller.cos." + a.clave;
        public static bool Tiene(Articulo a) => a != null && (a.precio == 0 || PlayerPrefs.GetInt(Clave(a), 0) == 1);   // precio 0: viene de serie

        /// <summary>Tres ofertas al día, las mismas para todo el mundo.</summary>
        public const int Rebaja = 30;
        static int diaOfertas = -1;
        static readonly HashSet<string> ofertas = new HashSet<string>();
        public static bool EnOferta(Articulo a)
        {
            int dia = (int)(System.DateTime.Now.Date - new System.DateTime(2026, 1, 1)).TotalDays;
            if (dia != diaOfertas)
            {
                diaOfertas = dia; ofertas.Clear();
                var azar = new System.Random(dia * 7919 + 42);
                while (ofertas.Count < 3) ofertas.Add(catalogo[azar.Next(catalogo.Count)].clave);
            }
            return ofertas.Contains(a.clave);
        }
        public static int Precio(Articulo a) => EnOferta(a) ? Mathf.RoundToInt(a.precio * (100 - Rebaja) / 1000f) * 10 : a.precio;

        /// <summary>Lo compra y se lo pone.</summary>
        public static bool Comprar(Articulo a)
        {
            int p = Precio(a);
            if (Tiene(a) || Progreso.Dinero < p) return false;
            Progreso.Dinero -= p;
            PlayerPrefs.SetInt(Clave(a), 1);
            if (a.tipo == Tipo.Baile) Bailes.PonerEnRuleta(a.numero, true);
            else Equipar(a.tipo, a.numero);
            PlayerPrefs.Save();
            return true;
        }

        // ================= llevar puesto =================
        static string ClavePuesto(Tipo t) => "Taller.op.cos." + t;

        /// <summary>Lo que llevas puesto (solo cuenta lo comprado).</summary>
        public static Aspecto Puesto
        {
            get
            {
                var a = new Aspecto();
                foreach (var t in new[] { Tipo.Skin, Tipo.Cabeza, Tipo.Cara, Tipo.Espalda, Tipo.Estela, Tipo.Titulo })
                {
                    int n = PlayerPrefs.GetInt(ClavePuesto(t), 0);
                    if (n > 0 && Tiene(Buscar(t, n))) a = a.Con(t, n);
                }
                return a;
            }
        }

        /// <summary>Se pone algo (0 = quitarse lo de ese hueco). Lo ven todos al momento.</summary>
        public static void Equipar(Tipo t, int numero)
        {
            PlayerPrefs.SetInt(ClavePuesto(t), numero); PlayerPrefs.Save();
            Aplicar();
        }

        static readonly Tipo[] Huecos = { Tipo.Skin, Tipo.Cabeza, Tipo.Cara, Tipo.Espalda, Tipo.Estela, Tipo.Titulo };
        /// <summary>Se pone un aspecto entero de una vez (lo que no tengas se queda fuera).</summary>
        public static void Equipar(Aspecto a)
        {
            foreach (var t in Huecos) { int n = a.En(t); PlayerPrefs.SetInt(ClavePuesto(t), n > 0 && Tiene(Buscar(t, n)) ? n : 0); }
            PlayerPrefs.Save();
            Aplicar();
        }

        /// <summary>Se viste a suertes con lo que tengas.</summary>
        public static void Aleatorio()
        {
            var a = new Aspecto();
            foreach (var t in Huecos)
            {
                var mios = porTipo[t].Where(Tiene).ToArray();
                if (mios.Length > 0 && (t == Tipo.Skin || Random.value < 0.75f)) a = a.Con(t, mios[Random.Range(0, mios.Length)].numero);
            }
            Equipar(a);
        }

        static void Aplicar()
        {
            var j = Jugador.Local;
            if (!j) return;
            if (j.red && j.red.IsSpawned) j.red.CambiarAspecto(Puesto);
            else j.GetComponent<Vestidor>()?.Poner(Puesto);
        }

        // ================= rarezas (van con el precio) =================
        public enum Rareza { Comun, PocoComun, Raro, Epico, Legendario }
        public static readonly string[] NombresRareza = { "Común", "Poco común", "Raro", "Épico", "Legendario" };
        static readonly Color[] coloresRareza = { Tema.Hex(0x8FA6AE), Tema.Hex(0x57C98A), Tema.Hex(0x3F9FE6), Tema.Hex(0xB06DEB), Tema.Hex(0xF28A2E) };
        /// <summary>Lo que viene de serie (null) es común.</summary>
        public static Rareza RarezaDe(Articulo a) => a == null || a.precio < 500 ? Rareza.Comun : a.precio < 700 ? Rareza.PocoComun : a.precio < 1200 ? Rareza.Raro : a.precio < 2500 ? Rareza.Epico : Rareza.Legendario;
        public static Color Color(Articulo a) => coloresRareza[(int)RarezaDe(a)];

        // ================= conjuntos guardados: personaje, color, aspecto y ruleta =================
        public const int Conjuntos = 5;
        static string ClaveConjunto(int i) => "Taller.op.conjunto." + i;
        public static void GuardarConjunto(int i)
        {
            PlayerPrefs.SetString(ClaveConjunto(i), $"{Opciones.Personaje}|{Opciones.ColorJugador}|{Puesto.Paquete}|{string.Join(",", Bailes.Ruleta)}");
            PlayerPrefs.Save();
        }
        public static bool Conjunto(int i, out int personaje, out int color, out Aspecto a)
        {
            var p = PlayerPrefs.GetString(ClaveConjunto(i), "").Split('|');
            personaje = color = 0; a = default;
            if (p.Length != 4 || !int.TryParse(p[0], out personaje) || !int.TryParse(p[1], out color) || !ulong.TryParse(p[2], out var paquete)) return false;
            personaje = Personajes.Valido(personaje); color = Mathf.Clamp(color, 0, ColorJugador.Colores.Length - 1); a = Aspecto.De(paquete);
            return true;
        }
        public static void PonerConjunto(int i, System.Action<int> ponerColor)
        {
            if (!Conjunto(i, out int personaje, out int color, out var a)) return;
            Personajes.Elegir(personaje); ponerColor(color); Equipar(a);
            Bailes.Poner(PlayerPrefs.GetString(ClaveConjunto(i)).Split('|')[3].Split(',').Select(s => int.TryParse(s, out int n) ? n : 0));
        }

        /// <summary>Con «Borrar progreso» se va también todo lo comprado.</summary>
        public static void Borrar()
        {
            foreach (var a in catalogo) PlayerPrefs.DeleteKey(Clave(a));
            foreach (Tipo t in System.Enum.GetValues(typeof(Tipo))) PlayerPrefs.DeleteKey(ClavePuesto(t));
            for (int i = 0; i < Conjuntos; i++) PlayerPrefs.DeleteKey(ClaveConjunto(i));
            Bailes.RuletaDeSerie();
            Equipar(Tipo.Skin, 0);
        }
    }
}
