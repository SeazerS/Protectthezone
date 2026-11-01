# Blender (arka planda): FBX'i ice al, meshleri sadelestir, ayni ad/hiyerarsi/eksenlerle FBX olarak geri yaz.
# blender -b -P sadelestir_blender.py -- <girdi.fbx> <cikti.fbx> <planar|collapse> <deger> [ad_filtresi]
#   planar  : duz yuzeyleri birlestir (deger = aci derece), UV sinirlari korunur - cephe duvarlari icin
#   collapse: ucgen orani (0..1)                                                   - esyalar icin
import bpy, sys, math

argv = sys.argv[sys.argv.index('--') + 1:]
src, dst, mod_turu, deger = argv[0], argv[1], argv[2], float(argv[3])
filtre = argv[4].split(',') if len(argv) > 4 and argv[4] else None

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)

once = sonra = 0
for ob in list(bpy.context.scene.objects):
    if ob.type != 'MESH':
        continue
    me = ob.data
    n0 = sum(len(p.vertices) - 2 for p in me.polygons)
    once += n0
    if filtre and not any(ob.name.startswith(f) for f in filtre):
        sonra += n0
        continue
    m = ob.modifiers.new('sadelestir', 'DECIMATE')
    if mod_turu == 'planar':
        m.decimate_type = 'DISSOLVE'
        m.angle_limit = math.radians(deger)
        m.delimit = {'UV', 'SEAM', 'SHARP', 'MATERIAL'}
        m.use_dissolve_boundaries = False
    else:
        m.decimate_type = 'COLLAPSE'
        m.ratio = deger
        m.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.selected_objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.ops.object.modifier_apply(modifier=m.name)
    # tum yuzleri ucgene cevir (Unity zaten yapar; ucgen sayimi icin)
    n1 = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    sonra += n1

bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, object_types={'EMPTY', 'MESH', 'ARMATURE'},
                         use_mesh_modifiers=True, mesh_smooth_type='OFF', add_leaf_bones=False,
                         path_mode='STRIP', embed_textures=False, axis_forward='-Z', axis_up='Y',
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE', bake_space_transform=False)
print('SADELESTIRME %s: %d -> %d ucgen' % (src.split('\\')[-1].split('/')[-1], once, sonra))
