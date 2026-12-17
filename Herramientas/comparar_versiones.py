"""Compara las versiones del juego (etiquetas y ramas de git) y genera un informe HTML.

Para cada versión saca un inventario automático, sin abrir Unity:
  - Escena: cuántas estaciones de cada tipo hay en Taller.unity (Servidor, Dispensador, Papelera...)
    y qué pieza da cada dispensador.
  - Datos: piezas, averías, misiones, turnos y procesos (carpeta Datos).
  - Código: scripts, clases y las listas (enum) del juego: tipos de estación, logros, mejoras, controles...
  - Listas de nombres (personajes, bailes, idiomas...).
  - Pruebas: qué comprueba la prueba automática (PruebaPartida).
  - Modelos 3D.
Luego marca en cada fila cuándo aparece (verde) y cuándo desaparece (rojo).

Uso (desde la raíz del repositorio):
    python Herramientas/comparar_versiones.py [salida.html] [ref1 ref2 ...]
Sin refs usa las etiquetas v* en orden, más main.
"""
import html, json, re, subprocess, sys
from collections import Counter, OrderedDict

RAIZ = 'TallerInformatico/Assets/_Juego/'


def git(*args, binario=False):
    r = subprocess.run(['git', '-c', 'core.quotepath=false', *args], capture_output=True)
    if r.returncode != 0:
        return None
    return r.stdout if binario else r.stdout.decode('utf-8', 'replace')


def archivos(ref):
    return [l for l in (git('ls-tree', '-r', '--name-only', ref) or '').splitlines()]


def leer(ref, ruta):
    return git('show', f'{ref}:{ruta}') or ''


def leer_muchos(ref, rutas):
    """Lee muchos archivos de una vez con git cat-file --batch (mucho más rápido que git show uno a uno)."""
    if not rutas:
        return {}
    entrada = ''.join(f'{ref}:{r}\n' for r in rutas).encode('utf-8')
    p = subprocess.run(['git', 'cat-file', '--batch'], input=entrada, capture_output=True)
    datos, out, i = p.stdout, {}, 0
    for ruta in rutas:
        fin = datos.index(b'\n', i)
        cab = datos[i:fin].split()
        i = fin + 1
        if len(cab) < 3 or cab[1] == b'missing':
            continue
        n = int(cab[2])
        out[ruta] = datos[i:i + n].decode('utf-8', 'replace')
        i += n + 1
    return out


def guid_de(meta):
    m = re.search(r'^guid:\s*([0-9a-f]+)', meta, re.M)
    return m.group(1) if m else None


def sin_comentarios(src):
    src = re.sub(r'/\*.*?\*/', '', src, flags=re.S)
    return re.sub(r'//[^\n]*', '', src)


def inventario(ref):
    fs = archivos(ref)
    juego = [f for f in fs if f.startswith(RAIZ)]
    cs = [f for f in juego if f.endswith('.cs')]
    textos = leer_muchos(ref, cs)
    inv = OrderedDict()

    # ---------------- código
    inv['Scripts'] = {f.split('/')[-1][:-3]: 1 for f in cs}
    clases, enums, listas = {}, {}, {}
    for ruta, src in textos.items():
        limpio = sin_comentarios(src)
        for c in re.findall(r'\b(?:class|struct)\s+(\w+)', limpio):
            clases[c] = 1
        for nombre, cuerpo in re.findall(r'\benum\s+(\w+)\s*(?::\s*\w+\s*)?\{([^}]*)\}', limpio):
            for m in cuerpo.split(','):
                m = m.split('=')[0].strip()
                if m:
                    enums[f'{nombre}.{m}'] = 1
        for nombre, cuerpo in re.findall(r'string\[\]\s+(\w+)\s*=\s*(?:new\s*(?:string)?\[\]\s*)?\{([^}]*)\}', limpio):
            for s in re.findall(r'"([^"]*)"', cuerpo):
                listas[f'{ruta.split("/")[-1][:-3]}.{nombre}: {s}'] = 1
    inv['Clases'] = clases
    inv['Listas del juego (enum)'] = enums
    inv['Nombres (personajes, bailes, logros, idiomas...)'] = listas

    # ---------------- datos (ScriptableObjects)
    datos = {}
    for f in juego:
        m = re.match(re.escape(RAIZ) + r'Datos/(.+)\.asset$', f)
        if m:
            datos[m.group(1)] = 1
    inv['Datos (piezas, averías, misiones, turnos, procesos)'] = datos

    # ---------------- escena
    escenas = [f for f in juego if f.endswith('.unity')]
    escena = next((e for e in escenas if e.endswith('Taller.unity')), escenas[0] if escenas else None)
    comp, disp = Counter(), Counter()
    if escena:
        metas = leer_muchos(ref, [f + '.meta' for f in cs] +
                            [f + '.meta' for f in juego if '/Datos/' in f and f.endswith('.asset')])
        clase_de = {guid_de(t): r.split('/')[-1].split('.')[0] for r, t in metas.items() if r.endswith('.cs.meta')}
        dato_de = {guid_de(t): r.split('/')[-1][:-len('.asset.meta')] for r, t in metas.items() if r.endswith('.asset.meta')}
        txt = leer(ref, escena)
        for bloque in re.split(r'\n--- !u!', txt):
            m = re.search(r'm_Script: \{fileID: 11500000, guid: ([0-9a-f]+)', bloque)
            if not m or m.group(1) not in clase_de:
                continue
            clase = clase_de[m.group(1)]
            comp[clase] += 1
            if clase == 'Dispensador':
                o = re.search(r'\n  objeto: \{fileID: 11400000, guid: ([0-9a-f]+)', bloque)
                if o:
                    disp[dato_de.get(o.group(1), o.group(1))] += 1
    inv['Escena: componentes (cuántos hay)'] = dict(comp)
    inv['Escena: piezas que se pueden coger (dispensadores)'] = dict(disp)

    # ---------------- pruebas
    prueba = textos.get(RAIZ + 'Scripts/Pruebas/PruebaPartida.cs', '')
    pruebas = {}
    for s in re.findall(r'Comprobar\((?:[^;]*?),\s*\$?@?"((?:[^"\\]|\\.)+)"\s*\)', prueba, flags=re.S):
        pruebas[re.sub(r'\{[^}]*\}', '…', s)] = 1
    inv['Prueba automática: lo que comprueba'] = pruebas

    # ---------------- arte
    inv['Modelos 3D'] = {f.split('/')[-1]: 1 for f in fs
                         if f.startswith('TallerInformatico/Assets/') and re.search(r'\.(fbx|obj|glb|blend)$', f, re.I)}
    m = re.search(r'const int VERSION = (\d+)', textos.get(RAIZ + 'Editor/CreadorEscena.cs', ''))
    inv['_version_escena'] = m.group(1) if m else '-'
    inv['_lineas_codigo'] = sum(t.count('\n') for t in textos.values())
    return inv


def main():
    salida = sys.argv[1] if len(sys.argv) > 1 else 'comparacion_versiones.html'
    refs = sys.argv[2:]
    if not refs:
        etiquetas = [t for t in (git('tag', '--sort=creatordate') or '').split() if t.startswith('v')]
        refs = etiquetas + ['origin/main']
    nombres = {}
    for r in refs:
        fecha = (git('log', '-1', '--format=%ad', '--date=format:%d/%m %H:%M', r) or '').strip()
        nombres[r] = fecha
    invs = OrderedDict((r, inventario(r)) for r in refs)

    # categorías y filas
    cats = [c for c in next(iter(invs.values())) if not c.startswith('_')]
    resumen_perdido, resumen_nuevo = OrderedDict(), OrderedDict()
    filas_html = []
    ultima = refs[-1]
    for cat in cats:
        claves = []
        for inv in invs.values():
            for k in inv[cat]:
                if k not in claves:
                    claves.append(k)
        filas = []
        for k in sorted(claves, key=lambda s: s.lower()):
            vals = [inv[cat].get(k) for inv in invs.values()]
            presentes = [v is not None for v in vals]
            cambia = len(set(presentes)) > 1 or len(set(v for v in vals if v is not None)) > 1
            celdas = []
            for i, v in enumerate(vals):
                antes = presentes[i - 1] if i else None
                clase = ''
                if v is not None and antes is False:
                    clase = 'nuevo'
                elif v is None and antes:
                    clase = 'quitado'
                elif v is not None and i and vals[i - 1] is not None and v != vals[i - 1]:
                    clase = 'cambia'
                txt = '' if v is None else ('✔' if v == 1 and cat not in ('Escena: componentes (cuántos hay)', 'Escena: piezas que se pueden coger (dispensadores)') else str(v))
                celdas.append(f'<td class="{clase}">{txt}</td>')
            if presentes[-1] is False and any(presentes):
                desde = [refs[i] for i, p in enumerate(presentes) if p]
                resumen_perdido.setdefault(cat, []).append((k, desde[-1]))
            if presentes[-1] and not all(presentes):
                primero = refs[presentes.index(True)]
                if primero != refs[0]:
                    resumen_nuevo.setdefault(cat, []).append((k, primero))
            filas.append((cambia, f'<tr class="{"cambia-fila" if cambia else "igual"}"><td>{html.escape(k)}</td>{"".join(celdas)}</tr>'))
        n_cambia = sum(1 for c, _ in filas if c)
        filas_html.append(f'<h3>{html.escape(cat)} <small>({len(claves)} en total, {n_cambia} cambian entre versiones)</small></h3>'
                          f'<table><tr><th></th>{"".join(f"<th>{html.escape(r)}<br><small>{nombres[r]}</small></th>" for r in refs)}</tr>'
                          + ''.join(f for _, f in filas) + '</table>')

    def lista(res, etiqueta):
        if not res:
            return '<p>Nada.</p>'
        out = []
        for cat, items in res.items():
            out.append(f'<h4>{html.escape(cat)} ({len(items)})</h4><ul>' +
                       ''.join(f'<li>{html.escape(k)} <small>({etiqueta} {html.escape(v)})</small></li>' for k, v in items) + '</ul>')
        return ''.join(out)

    cabecera = ''.join(f'<tr><td>{html.escape(r)}</td><td>{nombres[r]}</td><td>{inv["_version_escena"]}</td>'
                       f'<td>{len(inv["Scripts"])}</td><td>{inv["_lineas_codigo"]}</td>'
                       f'<td>{sum(inv["Escena: componentes (cuántos hay)"].values())}</td><td>{len(inv["Prueba automática: lo que comprueba"])}</td></tr>'
                       for r, inv in invs.items())
    doc = f'''<!DOCTYPE html><html lang="es"><head><meta charset="utf-8"><title>Comparación de versiones · Taller Informático</title>
<style>
body{{font-family:"Segoe UI",system-ui,sans-serif;margin:24px;color:#1d2430;background:#f6f7f9}}
table{{border-collapse:collapse;background:#fff;margin:8px 0 22px;font-size:13px}}
th,td{{border:1px solid #d9dde4;padding:3px 7px;text-align:center}} td:first-child{{text-align:left;max-width:520px}}
th{{background:#eceff3;position:sticky;top:0}}
.nuevo{{background:#c9efd2}} .quitado{{background:#f6c6c2}} .cambia{{background:#fff1bf}}
tr.igual{{color:#8a93a3}} .solo-cambios tr.igual{{display:none}}
h3 small,h4 small,li small{{color:#5b6575;font-weight:normal}}
.leyenda span{{padding:2px 8px;margin-right:8px}}
</style></head><body>
<h1>Comparación de versiones</h1>
<p class="leyenda"><span class="nuevo">aparece</span><span class="quitado">desaparece</span><span class="cambia">cambia el número</span>
<label><input type="checkbox" onchange="document.body.classList.toggle('solo-cambios',this.checked)" checked> Solo filas que cambian</label></p>
<table><tr><th>Versión</th><th>Fecha</th><th>Escena (VERSION)</th><th>Scripts</th><th>Líneas de código</th><th>Componentes en la escena</th><th>Comprobaciones de la prueba</th></tr>{cabecera}</table>
<h2>Lo que había antes y ya no está en {html.escape(ultima)}</h2>{lista(resumen_perdido, 'estaba hasta')}
<h2>Lo nuevo que sigue en {html.escape(ultima)}</h2>{lista(resumen_nuevo, 'desde')}
<h2>Tablas completas</h2>{"".join(filas_html)}
<script>document.body.classList.add('solo-cambios')</script>
</body></html>'''
    open(salida, 'w', encoding='utf-8').write(doc)
    json.dump({r: {k: v for k, v in inv.items()} for r, inv in invs.items()},
              open(salida.rsplit('.', 1)[0] + '.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    print('informe:', salida)
    for cat, items in resumen_perdido.items():
        print(f'PERDIDO {cat}: ' + ', '.join(k for k, _ in items))


if __name__ == '__main__':
    main()
