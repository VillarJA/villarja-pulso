# Pulso: mascota del widget. Se modela con primitivas y se renderiza en local (Eevee), sin coste.
# Uso: blender -b -P arte/blender/pulso.py -- <carpeta de salida> [tamano]
# Saca un PNG con alfa por estado (fresco, concentrado, cansado, agotado, dormido) y caras.json con
# la posicion de la visera en cada imagen: el widget dibuja los ojos encima (parpadeo y gestos sin
# fotogramas extra).
import bpy, sys, json, math, os
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
SALIDA = os.path.abspath(args[0] if args else 'arte/salida')
TAM = int(args[1]) if len(args) > 1 else 512
os.makedirs(SALIDA, exist_ok=True)

ROJO = (0.552, 0.007, 0.029, 1)      # #C41230 en lineal
ROJO_VIVO = (0.686, 0.016, 0.045, 1)  # #D8203C
CARBON = (0.010, 0.010, 0.010, 1)     # #1A1A1A
ARCILLA = (0.78, 0.77, 0.76, 1)       # blanco roto mate


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(nombre, color, rugosidad=0.5, emision=None, fuerza=0.0, capa=0.0):
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = color
    b.inputs['Roughness'].default_value = rugosidad
    if 'Coat Weight' in b.inputs:
        b.inputs['Coat Weight'].default_value = capa
    if 'Subsurface Weight' in b.inputs and nombre == 'arcilla':
        b.inputs['Subsurface Weight'].default_value = 0.08
        b.inputs['Subsurface Radius'].default_value = (0.6, 0.3, 0.25)
    if emision:
        b.inputs['Emission Color'].default_value = emision
        b.inputs['Emission Strength'].default_value = fuerza
    return m


def esfera(nombre, loc, escala, mat, padre=None, sub=2):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, location=loc)
    o = bpy.context.object
    o.name = nombre
    o.scale = escala
    bpy.ops.object.shade_smooth()
    if sub:
        mod = o.modifiers.new('sub', 'SUBSURF')
        mod.levels = mod.render_levels = sub
    o.data.materials.append(mat)
    if padre:
        o.parent = padre
        o.matrix_parent_inverse = padre.matrix_world.inverted()
    return o


def construir(estado):
    arcilla = material('arcilla', ARCILLA, 0.55)
    visera = material('visera', CARBON, 0.12, capa=1.0)
    nucleo = material('nucleo', ROJO, 0.3, ROJO_VIVO, {'fresco': 6, 'concentrado': 9, 'cansado': 4,
                                                       'agotado': 2.5, 'dormido': 1.2}[estado])
    detalle = material('detalle', CARBON, 0.35)

    # Pivote en los pies: las poses inclinan y hunden el cuerpo desde abajo.
    bpy.ops.object.empty_add(location=(0, 0, 0))
    raiz = bpy.context.object
    raiz.name = 'raiz'

    cuerpo = esfera('cuerpo', (0, 0, 1.05), (0.82, 0.74, 1.0), arcilla, raiz)
    esfera('visera', (0, -0.50, 1.32), (0.60, 0.32, 0.38), visera, cuerpo)
    esfera('nucleo', (0, -0.70, 0.62), (0.11, 0.05, 0.11), nucleo, cuerpo)
    # Antenas: la derecha lleva la luz de pulso.
    esfera('antena_i', (-0.30, 0, 2.08), (0.07, 0.07, 0.16), detalle, cuerpo)
    esfera('antena_d', (0.30, 0, 2.08), (0.07, 0.07, 0.16), detalle, cuerpo)
    esfera('luz', (0.30, 0, 2.27), (0.075, 0.075, 0.075), nucleo, cuerpo)
    # Brazos y pies.
    bi = esfera('brazo_i', (-0.86, -0.05, 0.95), (0.16, 0.16, 0.30), arcilla, cuerpo)
    bd = esfera('brazo_d', (0.86, -0.05, 0.95), (0.16, 0.16, 0.30), arcilla, cuerpo)
    esfera('pie_i', (-0.34, -0.12, 0.10), (0.24, 0.30, 0.12), detalle, raiz)
    esfera('pie_d', (0.34, -0.12, 0.10), (0.24, 0.30, 0.12), detalle, raiz)

    # Poses: inclinacion (grados), hundimiento y caida de brazos.
    pose = {
        'fresco': (0, 1.00, 12, 0),
        'concentrado': (-4, 1.00, 4, -6),
        'cansado': (7, 0.95, -4, 0),
        'agotado': (14, 0.90, -10, 4),
        'dormido': (18, 0.88, -12, 6),
    }[estado]
    inclina, hunde, brazos, cabeceo = pose
    cuerpo.scale.z *= hunde
    cuerpo.location.z *= hunde
    cuerpo.rotation_euler = (math.radians(cabeceo), math.radians(-inclina * 0.4), math.radians(0))
    raiz.rotation_euler.y = math.radians(inclina)
    bi.rotation_euler.y = math.radians(brazos)
    bd.rotation_euler.y = math.radians(-brazos)
    return raiz


def escena():
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in
        bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
    sc.render.resolution_x = sc.render.resolution_y = TAM
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    sc.view_settings.view_transform = 'AgX'
    sc.view_settings.look = 'AgX - Medium High Contrast'
    w = bpy.data.worlds.new('mundo')
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.05, 0.05, 0.055, 1)
    w.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.6

    def luz(nombre, loc, energia, color, tam):
        bpy.ops.object.light_add(type='AREA', location=loc)
        l = bpy.context.object
        l.name = nombre
        l.data.energy = energia
        l.data.color = color
        l.data.size = tam
        d = Vector((0, 0, 1.1)) - l.location
        l.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()

    luz('clave', (-2.6, -3.2, 3.4), 520, (1.0, 0.96, 0.92), 2.5)
    luz('relleno', (3.0, -2.5, 1.6), 140, (0.85, 0.9, 1.0), 3.0)
    luz('contra', (1.6, 3.0, 2.8), 700, (1.0, 0.25, 0.3), 1.5)  # contraluz roja de marca

    bpy.ops.object.camera_add(location=(0, -8, 1.15), rotation=(math.radians(90), 0, 0))
    cam = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 2.9
    sc.camera = cam
    return sc, cam


def caja_visera(sc, cam):
    v = bpy.data.objects['visera']
    dg = bpy.context.evaluated_depsgraph_get()
    ev = v.evaluated_get(dg)
    pts = [world_to_camera_view(sc, cam, ev.matrix_world @ p.co) for p in ev.data.vertices]
    xs = [p.x for p in pts]
    ys = [1 - p.y for p in pts]
    return {'x': min(xs), 'y': min(ys), 'w': max(xs) - min(xs), 'h': max(ys) - min(ys)}


caras = {}
for estado in ['fresco', 'concentrado', 'cansado', 'agotado', 'dormido']:
    limpiar()
    sc, cam = escena()
    construir(estado)
    bpy.context.view_layer.update()
    caras[estado] = caja_visera(sc, cam)
    sc.render.filepath = os.path.join(SALIDA, f'pulso-{estado}.png')
    bpy.ops.render.render(write_still=True)
    print('render', estado)

with open(os.path.join(SALIDA, 'caras.json'), 'w') as f:
    json.dump({'tam': TAM, 'visera': caras}, f, indent=2)
