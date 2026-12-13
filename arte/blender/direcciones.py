# Direcciones del personaje para elegir (no es el canon). Render local en Eevee.
# Uso: blender -b -P arte/blender/direcciones.py -- <salida>
#   A «Pulso»: robot de arcilla con visera (organica-sobria)
#   B «Gota»: gota de vidrio carbon con energia roja dentro; el nivel ES el uso (organica-audaz)
#   C «Bit»: cubo redondeado carbon con la diagonal de la marca y pantalla-cara (geometrica-sobria)
import bpy, sys, math, os
from mathutils import Vector

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
SALIDA = os.path.abspath(args[0] if args else 'docs/diseno/personaje/direcciones')
os.makedirs(SALIDA, exist_ok=True)

ROJO = (0.552, 0.007, 0.029, 1)
ROJO_VIVO = (0.686, 0.016, 0.045, 1)
CARBON = (0.010, 0.010, 0.010, 1)
GRAFITO = (0.035, 0.035, 0.038, 1)
ARCILLA = (0.78, 0.77, 0.76, 1)
BLANCO_OJO = (1, 0.97, 0.95, 1)


def mat(n, c, r=0.5, em=None, f=0.0, capa=0.0, trans=0.0, ior=1.45, alfa=1.0):
    m = bpy.data.materials.new(n)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = c
    b.inputs['Roughness'].default_value = r
    b.inputs['Coat Weight'].default_value = capa
    b.inputs['Transmission Weight'].default_value = trans
    b.inputs['IOR'].default_value = ior
    b.inputs['Alpha'].default_value = alfa
    if em:
        b.inputs['Emission Color'].default_value = em
        b.inputs['Emission Strength'].default_value = f
    return m


def esfera(n, loc, esc, m, sub=2, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, location=loc, rotation=rot)
    o = bpy.context.object
    o.name, o.scale = n, esc
    bpy.ops.object.shade_smooth()
    if sub:
        s = o.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = sub
    o.data.materials.append(m)
    return o


def cubo(n, loc, esc, m, bisel=0.25, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(location=loc, rotation=rot)
    o = bpy.context.object
    o.name, o.scale = n, esc
    bpy.ops.object.transform_apply(scale=True)
    b = o.modifiers.new('b', 'BEVEL'); b.width = bisel; b.segments = 8
    bpy.ops.object.shade_smooth()
    o.data.materials.append(m)
    return o


def ojos(z, sep, y, alto, ancho, emis=6):
    m = mat('ojo', BLANCO_OJO, 0.2, BLANCO_OJO, emis)
    for s in (-1, 1):
        esfera('ojo', (s * sep, y, z), (ancho, 0.03, alto), m, sub=1)


def escena():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.eevee.use_raytracing = True
    sc.render.resolution_x = sc.render.resolution_y = 640
    sc.render.film_transparent = True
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
    bpy.ops.object.camera_add(location=(4.2, -7.0, 2.2))
    cam = bpy.context.object
    cam.rotation_euler = (Vector((0, 0, 1.05)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 3.0
    sc.camera = cam
    return sc


def gota():
    vidrio = mat('vidrio', (0.12, 0.12, 0.13, 1), 0.04, capa=1.0, alfa=0.38)
    vidrio.surface_render_method = 'BLENDED'
    energia = mat('energia', ROJO, 0.3, ROJO_VIVO, 5)
    cuerpo = esfera('cuerpo', (0, 0, 1.0), (0.85, 0.85, 0.95), vidrio)
    # punta de gota
    bpy.ops.mesh.primitive_cone_add(radius1=0.42, depth=0.7, location=(0, 0, 1.95))
    p = bpy.context.object; p.data.materials.append(vidrio); bpy.ops.object.shade_smooth()
    s = p.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = 2
    # energia interior cortada al 60 %
    liq = esfera('liquido', (0, 0, 1.0), (0.74, 0.74, 0.84), energia)
    bpy.ops.mesh.primitive_cube_add(location=(0, 0, 1.0 + 0.84 * 0.2 + 1.0), scale=(1, 1, 1))
    corte = bpy.context.object; corte.hide_render = True
    bo = liq.modifiers.new('corte', 'BOOLEAN'); bo.object = corte; bo.operation = 'DIFFERENCE'
    ojos(1.25, 0.22, -0.86, 0.13, 0.075)
    esfera('pie', (0, 0, 0.12), (0.5, 0.5, 0.06), mat('sombra', CARBON, 0.4), sub=1)


def bit():
    carbon = mat('carbon', GRAFITO, 0.35, capa=0.6)
    rojo = mat('rojo', ROJO, 0.35)
    pantalla = mat('pantalla', CARBON, 0.08, capa=1.0)
    cubo('cuerpo', (0, 0, 1.0), (0.8, 0.7, 0.8), carbon, 0.28)
    # diagonal de marca a 45 grados sobre el costado
    cubo('diagonal', (0.805, 0, 0.98), (0.012, 0.09, 0.62), rojo, 0.01, rot=(math.radians(45), 0, 0))
    cubo('pantalla', (0, -0.66, 1.12), (0.58, 0.06, 0.38), pantalla, 0.12)
    ojos(1.12, 0.2, -0.73, 0.12, 0.07, 8)
    esfera('luz', (0.5, 0, 1.92), (0.07, 0.07, 0.07), mat('led', ROJO, .3, ROJO_VIVO, 8), sub=1)
    bpy.ops.mesh.primitive_cylinder_add(radius=0.025, depth=0.25, location=(0.5, 0, 1.78))
    bpy.context.object.data.materials.append(carbon)
    for s in (-1, 1):
        cubo('pie', (s * 0.36, -0.08, 0.1), (0.2, 0.28, 0.1), mat('pie', CARBON, .4), 0.08)


def robot():
    arcilla = mat('arcilla', ARCILLA, 0.55)
    esfera('cuerpo', (0, 0, 1.05), (0.82, 0.74, 1.0), arcilla)
    esfera('visera', (0, -0.50, 1.32), (0.60, 0.32, 0.38), mat('visera', CARBON, .12, capa=1))
    ojos(1.33, 0.2, -0.83, 0.11, 0.07)
    esfera('nucleo', (0, -0.70, 0.62), (0.11, 0.05, 0.11), mat('n', ROJO, .3, ROJO_VIVO, 6))
    for s in (-1, 1):
        esfera('brazo', (s * 0.86, -0.05, 0.95), (0.16, 0.16, 0.30), arcilla)
        esfera('pie', (s * 0.34, -0.12, 0.10), (0.24, 0.30, 0.12), mat('p', CARBON, .35))


for nombre, fn in [('a-pulso', robot), ('b-gota', gota), ('c-bit', bit)]:
    sc = escena()
    fn()
    sc.render.filepath = os.path.join(SALIDA, f'{nombre}.png')
    bpy.ops.render.render(write_still=True)
