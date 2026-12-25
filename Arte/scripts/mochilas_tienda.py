"""Las quince mochilas a juego con los quince trajes de la segunda tanda. Las lee accesorios_tienda.py, que pone las formas (caja, torno, tubo...).
Van pegadas a la espalda (y = .085) y centradas a la altura del pecho (z = .95)."""


def asa(c, m, z=1.17, y=.13, an=.055, r=.0085): c.mete(*tubo(curva([(-an, y, z - .02), (-an * .85, y, z + .022), (0, y, z + .032), (an * .85, y, z + .022), (an, y, z - .02)], 18), r, 9), m)
def botella(c, x, y, z0, r, h, m, cabeza=NEGRO):
    c.mete(*torno([(r * .5, 0), (r * .86, .008), (r, .028), (r, h - .045), (r * .90, h - .018), (r * .55, h), (r * .30, h + .008)], (x, y, z0), n=32), m); c.mete(*torno([(r * .32, h), (r * .42, h + .006), (r * .42, h + .034), (r * .2, h + .040), (.001, h + .040)], (x, y, z0), n=18), cabeza)
def anillo(c, x, y, z, r, alto, m): c.mete(*torno([(r, 0), (r + .0035, .002), (r + .0035, alto - .002), (r, alto)], (x, y, z), n=32), m)


def bombona():
    """equipo de aire del bombero"""
    c = Cosa("bombona"); am = col(0xF2B90F, .05, .70); y = .182
    c.mete(*caja((0, .112, .945), (.215, .030, .400), .012, seg=3), NEGRO); botella(c, 0, y, .735, .080, .400, am)
    for z in (.815, .985): anillo(c, 0, y, z, .080, .034, NEGRO); c.mete(*caja((0, y + .086, z + .017), (.045, .010, .030), .003), ACERO)
    anillo(c, 0, y, .900, .080, .030, col(0xF4F1E6, 0, .75, .10)); c.mete(*caja((0, y, 1.182), (.115, .020, .018), .005), GRIS); c.mete(*torno([(.001, .014), (.022, .014), (.026, .004), (.022, -.008)][::-1], (.066, y, 1.182), (1, 0, 0), 18), col(0xC9201C, 0, .5))
    c.mete(*tubo(curva([(-.050, y, 1.182), (-.115, y - .010, 1.150), (-.142, y - .025, 1.030), (-.138, y - .040, .900), (-.112, y - .050, .800)], 34), .0095, 10), NEGRO); c.mete(*torno([(.026, 0), (.030, .004), (.030, .014), (.026, .018), (.001, .016)], (-.140, y - .012, .985), (-.3, 1, 0), 22), col(0xF4F1E6, 0, .7)); asa(c, col(0xD8421C, 0, .3), 1.150, .122, .070, .010)


def soporte():
    """soporte vital del traje espacial"""
    c = Cosa("soporte"); bl, gr = col(0xEEF0F1, 0, .42), col(0xB9C0C6, .1, .4); y = .176
    c.mete(*caja((0, y, .945), (.345, .170, .430), .034, seg=4), bl); c.mete(*caja((0, y + .078, 1.075), (.255, .030, .105), .012, seg=3), gr); c.mete(*caja((0, y + .080, .880), (.290, .024, .180), .012, seg=3), col(0xDDE1E4, 0, .4))
    for i in range(5): c.mete(*caja((-.062, y + .0935, .822 + i * .028), (.130, .006, .010), .002), col(0x4A5057, .1, .4))
    c.mete(*caja((.086, y + .094, .880), (.078, .008, .110), .003), col(0x20262C, 0, .7))
    for i, h in enumerate((0x5AD28F, 0x5AD28F, 0xF2B90F, 0xE5482D)): c.mete(*bola((.086 + (.018 if i % 2 else -.018), y + .099, .905 - .040 * (i // 2)), .0085, 12, 8), col(h, 0, .7, 1.))
    for s in (1, -1):
        botella(c, s * .118, y + .012, 1.128, .038, .098, col(0xF08A24, 0, .5), gr); c.mete(*tubo(curva([(s * .150, y + .02, .800), (s * .192, y + .01, .820), (s * .196, y - .03, .930), (s * .176, y - .06, 1.030)], 24), .012, 10), col(0x2F6FB5, 0, .35))
    c.mete(*tubo([(.030, y, 1.150), (.030, y, 1.290)], .0035, 7), ACERO); c.mete(*bola((.030, y, 1.294), .010, 12, 8), col(0xE5482D, 0, .6, 1.)); c.mete(*caja((-.045, y + .0955, 1.078), (.110, .006, .050), .002), col(0x2F6FB5, 0, .4)); c.mete(*caja((.072, y + .0955, 1.078), (.060, .006, .050), .002), col(0xF08A24, 0, .4))


def olla():
    """la olla del cocinero, con la cuchara y el cucharón"""
    c = Cosa("olla"); y = .205; ma = col(0x8E5B32, 0, .35); e = (0, 1, 0)
    c.mete(*torno([(.001, -.105), (.150, -.105), (.166, -.095), (.170, -.070), (.170, .030), (.177, .036), (.177, .046), (.168, .050)], (0, y, .940), e, 46), ACERO); c.mete(*torno([(.172, .044), (.168, .054), (.120, .074), (.060, .084), (.001, .086)], (0, y, .940), e, 46), col(0xDCE1E5, .5, .82))
    c.mete(*torno([(.014, .080), (.014, .098), (.030, .104), (.030, .116), (.022, .122), (.001, .123)], (0, y, .940), e, 22), NEGRO)
    for s in (1, -1): c.mete(*tubo(curva([(s * .165, y - .030, .985), (s * .212, y - .030, .980), (s * .222, y - .030, .940), (s * .212, y - .030, .900), (s * .165, y - .030, .895)], 22), .0105, 10), NEGRO)
    for s, h in ((1, 0), (-1, 1)):
        a, b = V(s * .070, .128, .800), V(s * .150, .128, 1.300); c.mete(*tubo([a, b], .0100, 10), ma if h == 0 else ACERO)
        if h == 0: c.mete(*bola(b + V(.010, 0, .045), (.036, .012, .056), 18, 12), ma)
        else: c.mete(*torno([(.001, -.030), (.026, -.024), (.041, -.004), (.043, .012), (.040, .012), (.036, -.002), (.022, -.018), (.001, -.022)], b + V(-.012, .012, .030), (0, 1, .25), 26), ACERO)


def colmena():
    """alas de abeja y la colmena, con una abeja dando vueltas"""
    c = Cosa("colmena"); mi, os_ = col(0xEFA51E, 0, .35), col(0xD58A12, 0, .3); y = .180
    P = [(.001, 0)]
    for r, z in ((.070, .000), (.100, .056), (.112, .112), (.104, .168), (.080, .222), (.046, .268)): P += [(r * .90, z + .002), (r, z + .016), (r * 1.02, z + .028), (r, z + .042), (r * .90, z + .054)]
    c.mete(*torno(P + [(.020, .330), (.001, .332)], (0, y, .770), n=36), lambda p: mi if int((p[2] - .77) / .056) % 2 == 0 else os_); c.mete(*bola((0, y + .100, .870), (.030, .014, .034), 20, 12), col(0x3A2208, 0, .1))
    ala = col(0xDDF1F6, 0, .85, .10); ner = col(0x6F8A93, 0, .5)
    for s in (1, -1):
        for L, an, a, z0 in ((.300, .092, .62, 1.070), (.215, .070, -.12, 1.000)):
            d = V(s * math.cos(a), .28, math.sin(a)); d /= np.linalg.norm(d); n = np.cross(d, (0, 1, 0)); n /= np.linalg.norm(n); o = V(s * .055, .125, z0)
            def f(u, w, d=d, n=n, L=L, an=an, o=o): x = max(1e-4, math.sin(PI * min(.999, max(.001, u ** .72)))) ** .62; return o + d * L * u + n * an * (2 * w - 1) * x
            c.mete(*lamina(22, 9, f, .005), ala); c.mete(*tubo([o + d * L * t for t in np.linspace(0, .97, 12)], np.linspace(.0062, .0025, 12), 7), ner); c.mete(*tubo([f(i / 40, 1) for i in range(41)] + [f(i / 40, 0) for i in range(40, -1, -1)], .0034, 6, True), ner)
    g = Cosa("colmena_giro1", (0, y, 1.215)); q = V(.115, 0, 0); g.mete(*bola(q, (.020, .032, .020), 16, 12), lambda p: NEGRO if int((p[1] + .04) / .013) % 2 else mi)
    for s in (1, -1): g.mete(*bola(q + V(s * .022, -.004, .018), (.022, .012, .004), 12, 7), ala)


def ataud():
    """un ataúd pequeño, con su cruz de tornillos"""
    c = Cosa("ataud"); ma, os_ = col(0x4B2C1B, 0, .42), col(0x2C1810, 0, .4); y0 = .098
    B = [(-.075, .700), (.075, .700), (.112, .830), (.158, 1.060), (.098, 1.205), (-.098, 1.205), (-.158, 1.060), (-.112, .830)]; m = V(0, 0, .955)
    def losa(k, a, b, mat): P = [(m[0] + (x - m[0]) * k, y, m[2] + (z - m[2]) * k) for y in (a, b) for x, z in B]; n = len(B); c.mete(P, [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)], mat, False)
    losa(1, y0, y0 + .095, ma); losa(1.045, y0 + .095, y0 + .110, os_); losa(.90, y0 + .110, y0 + .122, ma); hu = col(0xEFE7D2, 0, .35); y = y0 + .127
    c.mete(*caja((0, y, .985), (.026, .010, .230), .004), hu); c.mete(*caja((0, y, 1.035), (.130, .010, .026), .004), hu)
    for x, z in ((0, 1.090), (0, .880), (.055, 1.035), (-.055, 1.035)): c.mete(*torno([(.001, .005), (.008, .004), (.010, 0)][::-1], (x, y + .004, z), (0, 1, 0), 14), ORO)
    for s in (1, -1): c.mete(*tubo(curva([(s * .128, y0 + .050, .900), (s * .158, y0 + .050, .915), (s * .168, y0 + .050, .955), (s * .146, y0 + .050, .980)], 16), .008, 9), ORO)


def cofre():
    """el cofre del pirata, a rebosar"""
    c = Cosa("cofre"); ma = col(0x7A4A26, 0, .35); y = .190; hi = col(0x3A3E44, .4, .5)
    c.mete(*caja((0, y, .860), (.360, .190, .190), .008), ma)
    for z in (.815, .862, .909): c.mete(*caja((0, y, z), (.364, .194, .004), .001), col(0x4A2B14, 0, .2))
    def tapa(u, w): a = PI * u; return V((w - .5) * .360, y + .012 + .098 * math.cos(a), 1.010 + .088 * math.sin(a))
    c.mete(*lamina(20, 3, tapa, .012), ma)
    for x in (-.180, .174):
        P = [(x + .006, y + .012 + .096 * math.cos(PI * i / 18), 1.010 + .086 * math.sin(PI * i / 18)) for i in range(19)]; c.mete(P, [tuple(range(19))], ma, False); c.mete(P, [tuple(range(19))[::-1]], ma, False)
    for x in (-.140, .140):
        c.mete(*lamina(20, 2, lambda u, w, x=x: V(x + (w - .5) * .034, y + .012 + .103 * math.cos(PI * u), 1.010 + .093 * math.sin(PI * u)), .006), hi); c.mete(*caja((x, y, .860), (.034, .200, .198), .004), hi)
        for z in (.785, .930): c.mete(*bola((x, y + .101, z), .007, 10, 7), ACERO)
    r = np.random.RandomState(4)
    for i in range(26): x, h = r.uniform(-.150, .150), r.uniform(0, .034); c.mete(*torno([(.001, -.004), (.024, -.004), (.026, 0), (.024, .004), (.001, .004)], (x, y + r.uniform(.01, .086), .966 + h), (r.uniform(-.6, .6), r.uniform(.1, .9), 1), 16), ORO)
    c.mete(*bola((.060, y + .070, 1.000), .017, 10, 6), col(0xC81D3B, .1, .95, .12), False); c.mete(*bola((-.075, y + .074, .998), .015, 10, 6), col(0x1FA463, .1, .95, .12), False)
    c.mete(*caja((0, y + .100, .925), (.060, .016, .066), .005), ORO); c.mete(*caja((0, y + .109, .920), (.010, .004, .026), .001), NEGRO)


def katanas():
    """dos katanas cruzadas y un pergamino"""
    c = Cosa("katanas"); fu = col(0x1A1C22, .1, .72); ro = col(0xA51C22, 0, .3)
    for s in (1, -1):
        d = V(s * .56, 0, .83); d /= np.linalg.norm(d); o = V(-s * .200, .125 + (.034 if s > 0 else 0), .690); n = V(d[2], 0, -d[0]); Q = [o + d * t + n * s * -.030 * math.sin(PI * t / .62) for t in np.linspace(0, .62, 26)]
        c.mete(*tubo(Q, .0105, 12, rb=.021, ref=(0, 1, 0)), fu); e = d + n * s * .12; e /= np.linalg.norm(e); a = Q[-1]
        c.mete(*torno([(.001, -.004), (.040, -.004), (.043, 0), (.040, .005), (.001, .005)], a + e * .004, e, 26), ORO); m = [a + e * t for t in np.linspace(.008, .205, 26)]; c.mete(*tubo(m, [.0125 + .0022 * (i % 2) for i in range(26)], 10, rb=[.0165 + .0025 * (i % 2) for i in range(26)], ref=(0, 1, 0)), lambda p, s=s: ro)
        c.mete(*torno([(.013, 0), (.016, .003), (.016, .012), (.001, .015)], a + e * .204, e, 16), ORO)
        for t in (5, 19): c.mete(*tubo([Q[t] - d * .008, Q[t] + d * .008], .0135, 12, rb=.0245, ref=(0, 1, 0)), ORO)
        c.mete(*tubo(curva([Q[19], Q[19] + V(s * .020, .030, -.050), Q[19] + V(s * .008, .036, -.120)], 14), .0055, 7), ro)
    c.mete(*torno([(.001, 0), (.036, 0), (.036, .230), (.001, .230)], (-.115, .150, .735), (1, 0, 0), 24), col(0xEADFC2, 0, .25))
    for x in (-.135, .115): c.mete(*torno([(.001, 0), (.018, 0), (.022, .006), (.022, .016), (.016, .020), (.001, .020)], (x, .150, .735), (1, 0, 0), 16), ORO)
    c.mete(*torno([(.037, 0), (.038, .001), (.038, .030), (.037, .031)], (-.016, .150, .735), (1, 0, 0), 24), ro)


def termica():
    """el cubo térmico del reparto"""
    c = Cosa("termica"); ve, os_ = col(0x12A08B, 0, .25), col(0x0B6F61, 0, .25); y = .238; cl = col(0xF1F4F2, 0, .75, .12)
    c.mete(*caja((0, y, .965), (.390, .290, .390), .022, seg=3), ve); c.mete(*caja((0, y, 1.120), (.398, .298, .014), .006), os_)
    for s in (1, -1):
        for t in (1, -1): c.mete(*tubo([(s * .188, y + t * .138, .785), (s * .188, y + t * .138, 1.146)], .0075, 8), os_)
    c.mete(*caja((0, y + .146, .905), (.340, .004, .024), .001), cl); c.mete(*torno([(.001, .003), (.078, .003), (.080, 0)][::-1], (0, y + .1455, 1.020), (0, 1, 0), 40), cl)
    c.mete(*tubo(curva([(-.040, y + .152, 1.022), (-.012, y + .152, .994), (.046, y + .152, 1.052)], 3), .009, 9), os_)
    for s in (1, -1): c.mete(*caja((s * .197, y, .965), (.004, .200, .024), .001), cl); c.mete(*caja((s * .110, y + .150, 1.118), (.030, .010, .040), .003), NEGRO)
    asa(c, NEGRO, 1.165, y, .070, .010)


def saco():
    """el saco de los regalos"""
    c = Cosa("saco"); ro = col(0x8E1B1D, 0, .10); y = .205; n = lambda q: 1 + .06 * noise.noise(Vector(q) * 2.3) + .025 * math.sin(math.atan2(q[1], q[0]) * 9) * max(0, q[2] + .3)
    c.mete(*bola((0, y, .905), (.200, .130, .210), 48, 28, n), ro); c.mete(*torno([(.085, 0), (.060, .040), (.056, .058), (.078, .085), (.110, .108), (.116, .120), (.106, .118), (.060, .070), (.001, .060)], (0, y, 1.070), n=40, sy=.8), ro)
    c.mete(*tubo(elipse(.066, .054, 1.122, 30, y), .010, 9, True), ORO)
    for i, (x, dy, z, s, h, l, a) in enumerate(((-.052, .010, 1.195, .080, 0x1F7A48, 0xF4F1E6, .3), (.048, -.012, 1.205, .074, 0x2C62B0, ORO, -.4), (.004, .036, 1.178, .060, 0xF0AE30, 0xB3201F, .1))):
        R = rot(.15 * (i - 1), .2 * (1 - i), a); o = V(x, y + dy, z); k = l if isinstance(l, tuple) else col(l, 0, .4); c.mete(*caja(o, (s, s, s), .004, R), col(h, 0, .4)); c.mete(*caja(o, (s * 1.03, s * .2, s * 1.03), .001, R), k); c.mete(*caja(o, (s * .2, s * 1.03, s * 1.03), .001, R), k)
        for q in (1, -1): c.mete(*bola(o + R @ V(q * s * .20, 0, s * .60), (s * .20, s * .10, s * .13), 12, 8), k)
    for a in (0, 1, 2): R = rot(y=a * PI / 3); c.mete(*caja((0, y + .131, .905), (.014, .008, .120), .003, R), col(0xF4F1E6, 0, .2))


def radiocasete():
    """el radiocasete de los ochenta, con los ecualizadores en marcha"""
    c = Cosa("radiocasete"); cu = col(0x23252E, .2, .5); y = .158; f = y + .066; ro = col(0xFF3D9A, 0, .5, 1.); ci = col(0x34E1F0, 0, .5, 1.)
    c.mete(*caja((0, y, .930), (.470, .130, .270), .016, seg=3), cu); c.mete(*caja((0, f, .930), (.446, .006, .246), .003), col(0xB9BEC8, .5, .6))
    for s in (1, -1):
        q = V(s * .150, f + .002, .905); c.mete(*torno([(.084, 0), (.086, .008), (.078, .012), (.072, .006)], q, (0, 1, 0), 40), NEGRO); c.mete(*torno([(.073, .006), (.040, -.002), (.026, .000), (.024, .008), (.001, .012)], q, (0, 1, 0), 40), col(0x3A3D46, 0, .4)); c.mete(*torno([(.0885, .001), (.0865, .0085), (.0840, .0085)], q, (0, 1, 0), 40), ro if s > 0 else ci)
    c.mete(*caja((0, f + .004, .885), (.116, .008, .090), .004), col(0x15171C, .1, .8))
    for s in (1, -1): c.mete(*torno([(.001, .004), (.018, .004), (.020, 0)][::-1], (s * .028, f + .008, .888), (0, 1, 0), 20), BLANCO)
    for i in range(9):
        h = (3, 5, 4, 6, 7, 5, 6, 3, 4)[i]
        for k in range(h): c.mete(*caja(((i - 4) * .0125, f + .005, .950 + k * .0105), (.0095, .005, .0075), .001), ro if k > 4 else ci)
    c.mete(*caja((0, f + .004, 1.036), (.400, .006, .022), .002), col(0x15171C, .1, .7)); c.mete(*caja((.080, f + .008, 1.036), (.005, .004, .022), 0), ro)
    for i in range(6): c.mete(*caja((-.075 + i * .030, y, 1.069), (.022, .040, .012), .003), GRIS)
    c.mete(*tubo(curva([(-.205, y, 1.050), (-.200, y, 1.130), (-.150, y, 1.150), (.150, y, 1.150), (.200, y, 1.130), (.205, y, 1.050)], 40), .0105, 10), col(0xB9BEC8, .5, .6)); c.mete(*tubo([(.215, y - .04, 1.060), (.330, y - .04, 1.330)], .0035, 7), ACERO); c.mete(*bola((.331, y - .04, 1.333), .008, 10, 7), ACERO)


def montana():
    """mochila de monte con la esterilla, la cantimplora y la cuerda"""
    c = Cosa("montana"); na, ma, os_ = col(0xD9662B, 0, .2), col(0x7A4C2A, 0, .3), col(0x3B4A38, 0, .2); y = .185
    c.mete(*bola((0, y, .930), (.170, .105, .225), 36, 24, lambda d: 1 + .10 * (abs(d[0]) ** 3 + abs(d[2]) ** 3) * (1 - abs(d[1]))), na); c.mete(*bola((0, y + .004, 1.110), (.158, .108, .070), 32, 14), os_); c.mete(*bola((0, y + .092, .860), (.112, .048, .088), 28, 16), os_)
    for s in (1, -1):
        c.mete(*bola((s * .160, y + .010, .860), (.040, .062, .090), 20, 14), os_); c.mete(*tubo(curva([(s * .070, y + .060, 1.172), (s * .072, y + .112, 1.120), (s * .072, y + .122, 1.030), (s * .070, y + .126, .930)], 24), .0045, 7, rb=.013, ref=(0, 1, 0)), ma); c.mete(*caja((s * .072, y + .124, 1.010), (.034, .010, .026), .003), ORO)
    c.mete(*torno([(.001, 0), (.030, 0), (.034, .004), (.058, .004), (.060, .008), (.060, .372), (.058, .376), (.034, .376), (.030, .380), (.001, .380)], (-.190, y - .005, 1.225), (1, 0, 0), 32), col(0x3E7FA6, 0, .15))
    for s in (1, -1): c.mete(*torno([(.060, 0), (.0635, .002), (.0635, .020), (.060, .022)], (s * .105 - .011, y - .005, 1.225), (1, 0, 0), 32), ma)
    botella(c, .205, y + .010, .770, .038, .150, col(0x8FB4C2, .4, .7)); c.mete(*tubo([(-.205 + .010 * math.sin(TAU * t * 5), y + .048 * math.cos(TAU * t * 5), .890 + .075 * math.sin(TAU * t * 5) + .004 * t) for t in np.linspace(0, 1, 120)], .0065, 7), col(0xE9D9A8, 0, .2))


def violin():
    """un contrabajo de bolsillo para ir de gala"""
    c = Cosa("violin"); ba, os_ = col(0x9C4A1A, 0, .85), col(0x2A1710, 0, .6); y = .125
    an = lambda z: np.interp(z, [0, .02, .07, .13, .175, .215, .25, .29, .335, .36], [.0, .080, .138, .125, .088, .084, .098, .112, .078, .0])
    def cara(yy, k): return lambda u, w: V(math.copysign(abs(2 * u - 1) ** .8, 2 * u - 1) * an(w * .36) * k, yy, .740 + .36 * w)
    n = 25; m = 37; F0, G0 = rejilla(n, m, lambda u, w: cara(y + .070 + .010 * math.sin(PI * u) * math.sin(PI * w), 1)(u, w), gira=True); c.mete(F0, G0, ba); F1, G1 = rejilla(n, m, cara(y, 1)); c.mete(F1, G1, ba)
    for s in (0, 1): c.mete(*rejilla(2, m, lambda u, w, s=s: (lambda q: V(q[0], y + .070 * (u if s else 1 - u), q[2]))(cara(0, 1)(s, w))), os_)
    for yy in (y, y + .070): c.mete(*tubo([cara(yy, 1.02)(0, w) for w in np.linspace(.004, .996, 40)] + [cara(yy, 1.02)(1, w) for w in np.linspace(.996, .004, 40)], .0050, 7, True), os_)
    c.mete(*caja((0, y + .070, 1.170), (.032, .026, .270), .005), os_); c.mete(*caja((0, y + .086, 1.045), (.036, .014, .190), .004), os_); c.mete(*bola((0, y + .070, 1.325), (.026, .026, .030), 18, 12), ba)
    for i, s in enumerate((1, -1, 1, -1)): c.mete(*torno([(.004, 0), (.004, .026), (.012, .030), (.012, .046), (.001, .048)], (s * .012, y + .068, 1.225 + i * .020), (s, 0, 0), 12), NEGRO)
    for i in range(4): c.mete(*tubo([((i - 1.5) * .010, y + .100, .820), ((i - 1.5) * .009, y + .106, .885), ((i - 1.5) * .006, y + .092, 1.290)], .0013, 5), col(0xE9E3CF, .4, .8))
    c.mete(*caja((0, y + .092, .885), (.066, .008, .026), .002), col(0xE2B983, 0, .3)); c.mete(*caja((0, y + .088, .800), (.044, .012, .060), .004), NEGRO)
    for s in (1, -1): c.mete(*tubo(curva([(s * .052, y + .083, .955), (s * .040, y + .083, .940), (s * .048, y + .083, .905), (s * .056, y + .083, .870), (s * .044, y + .083, .858)], 20), .0036, 7), NEGRO)
    c.mete(*tubo([(.150, y + .02, .720), (.190, y + .02, 1.290)], .0055, 8), ba); c.mete(*tubo([(.136, y + .02, .735), (.172, y + .02, 1.285)], .0040, 6), BLANCO)


def botellas():
    """equipo de buceo: dos botellas, el regulador y las aletas"""
    c = Cosa("botellas"); am, az = col(0xF2C51C, .1, .7), col(0x1B6FA8, 0, .4); y = .176
    c.mete(*caja((0, .108, .940), (.210, .024, .360), .010), NEGRO)
    for s in (1, -1): botella(c, s * .076, y, .735, .068, .390, am, ACERO); anillo(c, s * .076, y, .790, .068, .030, NEGRO); anillo(c, s * .076, y, .985, .068, .030, NEGRO); anillo(c, s * .076, y, .880, .068, .040, az)
    c.mete(*tubo([(-.076, y, 1.150), (.076, y, 1.150)], .010, 10), ACERO); c.mete(*torno([(.001, -.022), (.024, -.018), (.026, .012), (.020, .020), (.001, .022)], (0, y + .010, 1.150), (0, 1, 0), 20), NEGRO)
    c.mete(*tubo(curva([(.010, y, 1.160), (.080, y + .010, 1.215), (.165, y - .010, 1.170), (.185, y - .020, 1.040), (.160, y, .930)], 34), .0095, 9), NEGRO); c.mete(*torno([(.001, -.020), (.030, -.018), (.036, .004), (.030, .016), (.001, .020)], (.158, y + .010, .915), (.3, 1, 0), 22), am)
    for s in (1, -1):
        def al(u, w, s=s): x = (u - .5) * (.070 + .085 * w); return V(s * .080 + x * (1 if s > 0 else 1) + s * .050 * w, y + .092 + .012 * math.sin(PI * u * 4) * w + .02 * w, .935 - .300 * w)
        c.mete(*lamina(17, 12, al, .010), az); c.mete(*bola((s * .080, y + .098, .958), (.040, .022, .050), 18, 12), NEGRO)


def pila():
    """la pila del robot, con la carga y la llave de cuerda"""
    c = Cosa("pila"); y = .180; ne, co = col(0x22252A, .1, .5), col(0xE08A2E, .55, .65); lu = col(0x5AF08F, 0, .5, 1.)
    c.mete(*torno([(.001, 0), (.092, 0), (.100, .010), (.100, .230), (.001, .230)], (0, y, .740), n=44), ne); c.mete(*torno([(.100, .230), (.1005, .232), (.1005, .330), (.092, .342), (.001, .342)], (0, y, .740), n=44), co); c.mete(*torno([(.036, .340), (.036, .362), (.030, .368), (.001, .368)], (0, y, .740), n=24), ACERO)
    c.mete(*caja((0, y + .096, .850), (.070, .016, .170), .006), col(0x101215, 0, .7))
    for i in range(5): c.mete(*caja((0, y + .1055, .790 + i * .030), (.050, .004, .020), .002), lu if i < 4 else col(0x20382A, 0, .5))
    for s in (1, -1): c.mete(*tubo(curva([(s * .030, y, 1.095), (s * .110, y, 1.120), (s * .150, y - .02, 1.040), (s * .150, y - .04, .900), (s * .110, .110, .830)], 34), .009, 9), col(0xD8362B if s > 0 else 0x2A62C8, 0, .5)); c.mete(*bola((s * .080, y + .066, 1.045), .008, 10, 7), ACERO)
    c.mete(*tubo([(0, y + .09, 1.020), (0, y + .150, 1.020)], .009, 12), ORO)
    g = c
    for s in (1, -1): g.mete(*tubo(curva([(0, y + .150, 1.020), (s * .040, y + .150, 1.052), (s * .085, y + .150, 1.040), (s * .095, y + .150, 1.020), (s * .085, y + .150, 1.000), (s * .040, y + .150, .988)], 26, True), .0085, 9, True), ORO)


def puas():
    """la cresta y la cola del dinosaurio"""
    c = Cosa("puas"); ve, na = col(0x3F9A4A, 0, .25), col(0xF08A2A, 0, .35)
    Q = curva([(0, .100, 1.180), (0, .118, 1.000), (0, .130, .840), (0, .190, .660), (0, .330, .480), (0, .500, .400), (0, .640, .430)], 60); t = np.linspace(0, 1, 60); R = np.interp(t, [0, .10, .30, .48, .70, .90, 1], [.030, .052, .072, .098, .072, .034, .008])
    c.mete(*tubo(Q, R, 22, rb=R * .82, ref=(1, 0, 0)), lambda p: ve)
    for i in range(9):
        k = 5 + i * 6; q = Q[k]; d = Q[k + 1] - Q[k - 1]; d /= np.linalg.norm(d); n = V(0, -d[2], d[1]); n = n if n[1] > 0 or n[2] > 0 else -n; h = (.062, .082, .100, .110, .106, .092, .074, .056, .040)[i]; b = q + n * R[k] * .62
        P, F = rejilla(14, 7, lambda u, w: b + d * math.cos(TAU * u) * h * .50 * (1 - w) ** .8 + V(1, 0, 0) * math.sin(TAU * u) * .017 * (1 - w) ** .8 + n * (h + R[k] * .3) * w - d * -.02 * w * w, True, gira=True); c.mete(P, F, na)


MOCHILAS = [bombona, soporte, olla, colmena, ataud, cofre, katanas, termica, saco, radiocasete, montana, violin, botellas, pila, puas]
