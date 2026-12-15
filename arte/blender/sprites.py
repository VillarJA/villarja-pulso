# Sprites del widget: los tres personajes, sin ojos (los dibuja el widget encima para parpadear y
# hacer gestos sin fotogramas extra). Render local en Eevee, sin coste.
# Uso: blender -b -P arte/blender/sprites.py -- <salida> [tamano] [personaje]
# Saca <salida>/<personaje>/<estado>.png y <salida>/<personaje>/personaje.json con la posicion de
# los ojos en cada imagen (0..1, origen arriba a la izquierda) y su tamano.
#   gota, vela, reloj, luciernaga:  nivel-000 ... nivel-100 (lo que queda: liquido, cera, arena, luz)
#   pulso, bit: fresco, concentrado, cansado, agotado, dormido
import bpy, sys, json, math, os
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
SALIDA = os.path.abspath(args[0] if args else 'app/Pulso/Assets/personajes')
TAM = int(args[1]) if len(args) > 1 else 384
SOLO = args[2] if len(args) > 2 else None
# Para revisar un personaje a la vista: ojos de muestra en la imagen (en el widget los dibuja la app).
OJOS_MUESTRA = len(args) > 3 and args[3] == 'ojos'

ROJO = (0.552, 0.007, 0.029, 1)       # #C41230 en lineal
ROJO_VIVO = (0.686, 0.016, 0.045, 1)  # #D8203C
CARBON = (0.010, 0.010, 0.010, 1)     # #1A1A1A
GRAFITO = (0.035, 0.035, 0.038, 1)
ARCILLA = (0.78, 0.77, 0.76, 1)
ESTADOS = ['fresco', 'concentrado', 'cansado', 'agotado', 'dormido']
LUZ = {'fresco': 6, 'concentrado': 9, 'cansado': 3.5, 'agotado': 2, 'dormido': 0.8}


def mat(n, c, r=0.5, em=None, f=0.0, capa=0.0, alfa=1.0):
    m = bpy.data.materials.new(n)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = c
    b.inputs['Roughness'].default_value = r
    b.inputs['Coat Weight'].default_value = capa
    b.inputs['Alpha'].default_value = alfa
    if alfa < 1:
        m.surface_render_method = 'BLENDED'
    if em:
        b.inputs['Emission Color'].default_value = em
        b.inputs['Emission Strength'].default_value = f
    return m


def hijo(o, padre):
    if padre:
        o.parent = padre
        o.matrix_parent_inverse = padre.matrix_world.inverted()
    return o


def esfera(n, loc, esc, m, padre=None, sub=2):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, location=loc)
    o = bpy.context.object
    o.name, o.scale = n, esc
    bpy.ops.object.shade_smooth()
    if sub:
        s = o.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = sub
    o.data.materials.append(m)
    return hijo(o, padre)


def cubo(n, loc, esc, m, bisel=0.25, rot=(0, 0, 0), padre=None):
    bpy.ops.mesh.primitive_cube_add(location=loc, rotation=rot)
    o = bpy.context.object
    o.name, o.scale = n, esc
    bpy.ops.object.transform_apply(scale=True)
    b = o.modifiers.new('b', 'BEVEL'); b.width = bisel; b.segments = 8
    bpy.ops.object.shade_smooth()
    o.data.materials.append(m)
    return hijo(o, padre)


def ancla(n, loc, padre):
    bpy.ops.object.empty_add(location=loc)
    o = bpy.context.object
    o.name = n
    return hijo(o, padre)


def escena():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.eevee.use_raytracing = True
    sc.render.resolution_x = sc.render.resolution_y = TAM
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    sc.render.image_settings.compression = 100
    sc.view_settings.view_transform = 'AgX'
    sc.view_settings.look = 'AgX - Medium High Contrast'
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.06, 0.06, 0.065, 1)
    w.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.7
    for n, loc, e, c, t in [('clave', (-2.6, -3.2, 3.4), 520, (1, .96, .92), 2.5),
                            ('relleno', (3, -2.5, 1.6), 140, (.85, .9, 1), 3),
                            ('contra', (1.6, 3, 2.8), 700, (1, .25, .3), 1.5)]:
        bpy.ops.object.light_add(type='AREA', location=loc)
        l = bpy.context.object; l.data.energy = e; l.data.color = c; l.data.size = t
        l.rotation_euler = (Vector((0, 0, 1.1)) - l.location).to_track_quat('-Z', 'Y').to_euler()
    # Casi de frente (un poco de tres cuartos): los ojos del widget quedan rectos.
    bpy.ops.object.camera_add(location=(1.6, -7.6, 1.9))
    cam = bpy.context.object
    cam.rotation_euler = (Vector((0, 0, 1.1)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2.9
    sc.camera = cam
    return sc, cam


def pose(raiz, cuerpo, brazos, estado):
    inclina, hunde, caida, cabeceo = {
        'fresco': (0, 1.00, 12, 0), 'concentrado': (-3, 1.00, 4, -5),
        'cansado': (6, 0.96, -4, 2), 'agotado': (11, 0.92, -10, 5),
        'dormido': (15, 0.90, -12, 8)}[estado]
    cuerpo.scale.z *= hunde
    cuerpo.rotation_euler.x = math.radians(cabeceo)
    raiz.rotation_euler.y = math.radians(inclina)
    for s, b in zip((1, -1), brazos):
        b.rotation_euler.y = math.radians(s * caida)


def pulso(estado):
    arcilla = mat('arcilla', ARCILLA, 0.55)
    nucleo = mat('nucleo', ROJO, 0.3, ROJO_VIVO, LUZ[estado])
    bpy.ops.object.empty_add(location=(0, 0, 0)); raiz = bpy.context.object
    cuerpo = esfera('cuerpo', (0, 0, 1.05), (0.82, 0.74, 1.0), arcilla, raiz)
    esfera('visera', (0, -0.50, 1.32), (0.60, 0.32, 0.38), mat('visera', CARBON, .12, capa=1), cuerpo)
    esfera('nucleo', (0, -0.70, 0.62), (0.11, 0.05, 0.11), nucleo, cuerpo)
    esfera('antena_i', (-0.30, 0, 2.08), (0.07, 0.07, 0.16), mat('d', CARBON, .35), cuerpo)
    esfera('antena_d', (0.30, 0, 2.08), (0.07, 0.07, 0.16), mat('d2', CARBON, .35), cuerpo)
    esfera('luz', (0.30, 0, 2.27), (0.075, 0.075, 0.075), nucleo, cuerpo)
    bi = esfera('brazo_i', (-0.86, -0.05, 0.95), (0.16, 0.16, 0.30), arcilla, cuerpo)
    bd = esfera('brazo_d', (0.86, -0.05, 0.95), (0.16, 0.16, 0.30), arcilla, cuerpo)
    for s in (-1, 1):
        esfera('pie', (s * 0.34, -0.12, 0.10), (0.24, 0.30, 0.12), mat('p', CARBON, .35), raiz)
    ojos = [ancla('ojo_i', (-0.2, -0.83, 1.33), cuerpo), ancla('ojo_d', (0.2, -0.83, 1.33), cuerpo)]
    pose(raiz, cuerpo, (bi, bd), estado)
    return ojos, 0.11


def bit(estado):
    carbon = mat('carbon', GRAFITO, 0.35, capa=0.6)
    led = mat('led', ROJO, .3, ROJO_VIVO, LUZ[estado] * 1.3)
    bpy.ops.object.empty_add(location=(0, 0, 0)); raiz = bpy.context.object
    cuerpo = cubo('cuerpo', (0, 0, 1.0), (0.8, 0.7, 0.8), carbon, 0.28, padre=raiz)
    cubo('diagonal', (0.805, 0, 0.98), (0.012, 0.09, 0.62), mat('rojo', ROJO, .35), 0.01,
         rot=(math.radians(45), 0, 0), padre=cuerpo)
    cubo('pantalla', (0, -0.66, 1.12), (0.58, 0.06, 0.38), mat('pantalla', CARBON, .08, capa=1), 0.12,
         padre=cuerpo)
    esfera('luz', (0.5, 0, 1.92), (0.07, 0.07, 0.07), led, cuerpo, sub=1)
    bpy.ops.mesh.primitive_cylinder_add(radius=0.025, depth=0.25, location=(0.5, 0, 1.78))
    hijo(bpy.context.object, cuerpo).data.materials.append(carbon)
    for s in (-1, 1):
        cubo('pie', (s * 0.36, -0.08, 0.1), (0.2, 0.28, 0.1), mat('pie', CARBON, .4), 0.08, padre=raiz)
    ojos = [ancla('ojo_i', (-0.2, -0.73, 1.12), cuerpo), ancla('ojo_d', (0.2, -0.73, 1.12), cuerpo)]
    inclina = {'fresco': 0, 'concentrado': -2, 'cansado': 4, 'agotado': 8, 'dormido': 10}[estado]
    raiz.rotation_euler.y = math.radians(inclina)
    cuerpo.scale.z *= {'fresco': 1, 'concentrado': 1, 'cansado': .97, 'agotado': .94, 'dormido': .93}[estado]
    return ojos, 0.12


def gota(nivel):
    vidrio = mat('vidrio', (0.12, 0.12, 0.13, 1), 0.04, capa=1.0, alfa=0.38)
    brillo = 0.6 + 1.4 * nivel / 100
    energia = mat('energia', ROJO, 0.3, ROJO_VIVO, brillo)
    bpy.ops.object.empty_add(location=(0, 0, 0)); raiz = bpy.context.object
    esfera('cuerpo', (0, 0, 1.0), (0.85, 0.85, 0.95), vidrio, raiz)
    bpy.ops.mesh.primitive_cone_add(radius1=0.42, depth=0.7, location=(0, 0, 1.95))
    p = bpy.context.object; p.data.materials.append(vidrio); bpy.ops.object.shade_smooth()
    s = p.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = 2
    if nivel > 0:
        liq = esfera('liquido', (0, 0, 1.0), (0.74, 0.74, 0.84), energia, raiz)
        corte_z = 0.16 + 1.68 * nivel / 100
        bpy.ops.mesh.primitive_cube_add(location=(0, 0, corte_z + 1.0))
        corte = bpy.context.object; corte.hide_render = True
        bo = liq.modifiers.new('corte', 'BOOLEAN'); bo.object = corte; bo.operation = 'DIFFERENCE'
    esfera('base', (0, 0, 0.12), (0.5, 0.5, 0.06), mat('base', CARBON, 0.4), raiz, sub=1)
    ojos = [ancla('ojo_i', (-0.22, -0.86, 1.25), raiz), ancla('ojo_d', (0.22, -0.86, 1.25), raiz)]
    return ojos, 0.13


def cilindro(n, loc, radio, alto, m, padre=None, vertices=48):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radio, depth=alto, location=loc)
    o = bpy.context.object
    o.name = n
    b = o.modifiers.new('b', 'BEVEL'); b.width = min(0.03, radio * 0.2); b.segments = 4
    bpy.ops.object.shade_smooth()
    o.data.materials.append(m)
    return hijo(o, padre)


def vela(nivel):
    """Vela viva: la cera baja con lo que queda, la llama se achica; a 0, mecha apagada."""
    cera = mat('cera', (0.86, 0.83, 0.78, 1), 0.45)
    s = cera.node_tree.nodes['Principled BSDF']
    s.inputs['Subsurface Weight'].default_value = 0.15
    s.inputs['Subsurface Radius'].default_value = (0.9, 0.5, 0.3)
    carbon = mat('plato', CARBON, 0.3, capa=0.6)
    bpy.ops.object.empty_add(location=(0, 0, 0)); raiz = bpy.context.object
    # Plato carbon y la vela encima.
    cilindro('plato', (0, 0, 0.08), 0.78, 0.12, carbon, raiz)
    cilindro('asa', (0.86, 0, 0.12), 0.14, 0.06, carbon, raiz)
    alto = 0.35 + 1.35 * nivel / 100
    base = 0.14
    cilindro('cera', (0, 0, base + alto / 2), 0.46, alto, cera, raiz)
    tope = base + alto
    # Cera derretida: un reborde y dos gotas que caen por delante.
    bpy.ops.mesh.primitive_torus_add(major_radius=0.42, minor_radius=0.06, location=(0, 0, tope - 0.02))
    t = bpy.context.object; t.data.materials.append(cera); bpy.ops.object.shade_smooth(); hijo(t, raiz)
    for x, largo in ((-0.22, 0.28), (0.18, 0.18)):
        esfera('gota_cera', (x, -0.44, tope - largo / 2), (0.07, 0.05, largo / 2), cera, raiz, sub=1)
    # Mecha y llama (la llama crece con lo que queda; sin nada, apagada).
    negro = mat('mecha', (0.02, 0.02, 0.02, 1), 0.6)
    cilindro('mecha', (0, 0, tope + 0.07), 0.025, 0.16, negro, raiz, vertices=12)
    if nivel > 0:
        f = 0.45 + 0.55 * nivel / 100
        # Emision moderada: con mas, AgX la quema a rosa plano.
        exterior = mat('llama', (0.9, 0.18, 0.05, 1), 0.3, (1.0, 0.22, 0.04, 1), 2.2 + 1.5 * f)
        interior = mat('nucleo', (1, 0.62, 0.15, 1), 0.3, (1, 0.7, 0.2, 1), 3 + 2 * f)
        cz = tope + 0.17 + 0.15 * f
        esfera('llama', (0, 0, cz), (0.13 * f, 0.13 * f, 0.2 * f), exterior, raiz)
        bpy.ops.mesh.primitive_cone_add(radius1=0.125 * f, depth=0.34 * f, location=(0, 0, cz + 0.2 * f))
        punta = bpy.context.object; punta.data.materials.append(exterior); bpy.ops.object.shade_smooth(); hijo(punta, raiz)
        sp = punta.modifiers.new('s', 'SUBSURF'); sp.levels = sp.render_levels = 2
        esfera('nucleo', (0, -0.03, cz - 0.03), (0.06 * f, 0.06 * f, 0.11 * f), interior, raiz)
    # Ojos en la cera, siempre en la parte de arriba de lo que queda.
    zo = base + alto * 0.62
    ojos = [ancla('ojo_i', (-0.17, -0.47, zo), raiz), ancla('ojo_d', (0.17, -0.47, zo), raiz)]
    return ojos, 0.12


def reloj(nivel):
    """Reloj de arena vivo: la arena de arriba es lo que queda; ojos en el marco de arriba."""
    madera = mat('marco', GRAFITO, 0.4, capa=0.5)
    vidrio = mat('vidrio', (0.12, 0.12, 0.13, 1), 0.04, capa=1.0, alfa=0.32)
    arena = mat('arena', ROJO, 0.55, ROJO_VIVO, 0.4)
    bpy.ops.object.empty_add(location=(0, 0, 0)); raiz = bpy.context.object
    cilindro('base', (0, 0, 0.1), 0.72, 0.16, madera, raiz)
    cilindro('tapa', (0, 0, 2.12), 0.72, 0.16, madera, raiz)
    for ang in (90, 210, 330):
        a = math.radians(ang)
        cilindro('pilar', (0.6 * math.cos(a), 0.6 * math.sin(a), 1.11), 0.045, 1.86, madera, raiz, vertices=16)
    # Bulbos de vidrio (arriba y abajo) y el cuello.
    esfera('bulbo_arriba', (0, 0, 1.58), (0.48, 0.48, 0.52), vidrio, raiz)
    esfera('bulbo_abajo', (0, 0, 0.64), (0.48, 0.48, 0.52), vidrio, raiz)
    cilindro('cuello', (0, 0, 1.11), 0.07, 0.2, vidrio, raiz, vertices=16)
    q = nivel / 100
    # Arena de arriba: un bulbo cortado a la altura de lo que queda (se vacia desde arriba).
    if q > 0:
        a1 = esfera('arena_arriba', (0, 0, 1.58), (0.43, 0.43, 0.47), arena, raiz)
        corte_z = 1.14 + 0.94 * q
        bpy.ops.mesh.primitive_cube_add(location=(0, 0, corte_z + 1.0))
        c = bpy.context.object; c.hide_render = True
        bo = a1.modifiers.new('corte', 'BOOLEAN'); bo.object = c; bo.operation = 'DIFFERENCE'
    # Arena de abajo: lo usado, como un monton que crece.
    if q < 1:
        u = 1 - q
        a2 = esfera('arena_abajo', (0, 0, 0.64), (0.43, 0.43, 0.47), arena, raiz)
        corte_z = 0.2 + 0.85 * u
        bpy.ops.mesh.primitive_cube_add(location=(0, 0, corte_z + 1.0))
        c = bpy.context.object; c.hide_render = True
        bo = a2.modifiers.new('corte', 'BOOLEAN'); bo.object = c; bo.operation = 'DIFFERENCE'
        bpy.ops.mesh.primitive_cone_add(radius1=0.2 + 0.18 * u, depth=0.22 * u + 0.05, location=(0, 0, corte_z + 0.05))
        m = bpy.context.object; m.data.materials.append(arena); bpy.ops.object.shade_smooth(); hijo(m, raiz)
    # Hilo de arena cayendo mientras queda algo y algo se ha usado.
    if 0 < q < 1:
        cilindro('hilo', (0, 0, 0.75 + 0.3), 0.018, 0.75, arena, raiz, vertices=8)
    ojos = [ancla('ojo_i', (-0.2, -0.73, 2.12), raiz), ancla('ojo_d', (0.2, -0.73, 2.12), raiz)]
    return ojos, 0.1


def luciernaga(nivel):
    """Luciernaga viva: el farol del abdomen se llena y brilla con lo que queda; a 0, apagado.
    Luz ambar calida (Edwin eligio la direccion B el 15-dic-2026); el rojo de la marca, en las antenas."""
    luz_c, luz_e = (1.0, 0.24, 0.0, 1), (1.0, 0.3, 0.0, 1)
    carbon = mat('cuerpo', CARBON, 0.3, capa=0.7)
    vidrio = mat('farol', (0.12, 0.12, 0.13, 1), 0.04, capa=1.0, alfa=0.36)
    ala = mat('ala', (0.75, 0.78, 0.82, 1), 0.08, capa=1.0, alfa=0.22)
    q = nivel / 100
    # Emision moderada: con mas, AgX lava el ambar a crema.
    luz = mat('luz', luz_c, 0.3, luz_e, 0.25 + 0.9 * q)
    punta = mat('punta', ROJO, 0.3, ROJO_VIVO, 1.2)
    bpy.ops.object.empty_add(location=(0, 0, 0)); raiz = bpy.context.object
    # Farol (abdomen): vidrio y, dentro, la luz cortada a la altura de lo que queda.
    esfera('farol', (0, 0.08, 0.72), (0.66, 0.6, 0.62), vidrio, raiz)
    if nivel > 0:
        nucleo = esfera('luz', (0, 0.08, 0.72), (0.57, 0.52, 0.54), luz, raiz)
        corte_z = 0.2 + 1.04 * q
        bpy.ops.mesh.primitive_cube_add(location=(0, 0, corte_z + 1.0))
        c = bpy.context.object; c.hide_render = True
        bo = nucleo.modifiers.new('corte', 'BOOLEAN'); bo.object = c; bo.operation = 'DIFFERENCE'
    # Anillos carbon del farol y la cabeza encima.
    bpy.ops.mesh.primitive_torus_add(major_radius=0.6, minor_radius=0.05, location=(0, 0.08, 1.2))
    t = bpy.context.object; t.data.materials.append(carbon); bpy.ops.object.shade_smooth(); hijo(t, raiz)
    cabeza = esfera('cabeza', (0, -0.02, 1.62), (0.56, 0.5, 0.46), carbon, raiz)
    # Alas de vidrio, hacia atras y arriba.
    for s_ in (-1, 1):
        w = esfera('ala', (s_ * 0.62, 0.42, 1.5), (0.5, 0.06, 0.26), ala, raiz)
        w.rotation_euler = (math.radians(-12), math.radians(s_ * -28), math.radians(s_ * 22))
    # Antenas con la punta roja de la marca.
    for s_ in (-1, 1):
        cilindro('antena', (s_ * 0.2, -0.02, 2.17), 0.022, 0.36, carbon, raiz, vertices=12).rotation_euler = (0, math.radians(s_ * 20), 0)
        esfera('punta', (s_ * 0.27, -0.02, 2.34), (0.06, 0.06, 0.06), punta, raiz, sub=1)
    # Patitas.
    for s_ in (-1, 1):
        esfera('pata', (s_ * 0.34, -0.2, 0.1), (0.14, 0.2, 0.08), carbon, raiz, sub=1)
    ojos = [ancla('ojo_i', (-0.2, -0.47, 1.66), raiz), ancla('ojo_d', (0.2, -0.47, 1.66), raiz)]
    if OJOS_MUESTRA:
        blanco = mat('ojo', (1, 0.97, 0.95, 1), 0.3, (1, 0.97, 0.95, 1), 2.0)
        for o in ojos:
            p = o.location
            esfera('ojo_muestra', (p.x, p.y - 0.02, p.z), (0.07, 0.03, 0.1), blanco, raiz, sub=1)
    return ojos, 0.1


def proyectar(sc, cam, ojos, radio):
    bpy.context.view_layer.update()
    pts = []
    for o in ojos:
        p = world_to_camera_view(sc, cam, o.matrix_world.translation)
        pts.append({'x': round(p.x, 4), 'y': round(1 - p.y, 4)})
    # tamano del ojo en fraccion de la imagen: radio del mundo / escala ortografica
    return {'ojos': pts, 'alto': round(2 * radio / cam.data.ortho_scale, 4)}


trabajos = {
    'gota': [(f'nivel-{n:03d}', lambda n=n: gota(n)) for n in range(0, 101, 10)],
    'pulso': [(e, lambda e=e: pulso(e)) for e in ESTADOS],
    'bit': [(e, lambda e=e: bit(e)) for e in ESTADOS],
    'vela': [(f'nivel-{n:03d}', lambda n=n: vela(n)) for n in range(0, 101, 10)],
    'reloj': [(f'nivel-{n:03d}', lambda n=n: reloj(n)) for n in range(0, 101, 10)],
    'luciernaga': [(f'nivel-{n:03d}', lambda n=n: luciernaga(n)) for n in range(0, 101, 10)],
}
for nombre, lista in trabajos.items():
    if SOLO and nombre != SOLO:
        continue
    carpeta = os.path.join(SALIDA, nombre)
    os.makedirs(carpeta, exist_ok=True)
    datos = {'nombre': nombre, 'tam': TAM, 'sprites': {}}
    for clave, fn in lista:
        sc, cam = escena()
        ojos, radio = fn()
        datos['sprites'][clave] = proyectar(sc, cam, ojos, radio)
        sc.render.filepath = os.path.join(carpeta, f'{clave}.png')
        bpy.ops.render.render(write_still=True)
        print('render', nombre, clave)
    with open(os.path.join(carpeta, 'personaje.json'), 'w') as f:
        json.dump(datos, f, indent=2)
