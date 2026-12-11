# blender -b -P xmas_convert.py -- <src_dir> <out_dir>
# GLB -> FBX (one mesh, origin at bottom centre), base-colour textures -> PNG, materials -> json sidecar.
import bpy, sys, json, os, mathutils
src, out = sys.argv[sys.argv.index('--') + 1:][:2]
tex_dir = os.path.join(out, 'Textures')
os.makedirs(tex_dir, exist_ok=True)
MODELS = {
    'tree': 'tree.glb', 'gifts': 'gifts.glb', 'fireplace': 'fireplace.glb', 'candles': 'candles.glb', 'sled': 'sled.glb',
    'rocking_chair': 'rocking_chair.glb', 'snowman': 'snowman_v2.glb', 'lantern': 'lantern.glb',
    'frost_window': 'frost_window.glb', 'ghost_gift_box': 'ghost_gift_box.glb',
}
TRI_BUDGET = 5200
if os.path.exists(os.path.join(src, 'tripo', 'snowman.glb')):
    MODELS['snowman'] = os.path.join('tripo', 'snowman.glb')
report = {}
for mid, file in MODELS.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(src, file))
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    # drop parents / empties keeping world transform
    bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    obj.data.calc_loop_triangles()
    tris = len(obj.data.loop_triangles)
    if tris > TRI_BUDGET:
        mod = obj.modifiers.new('dec', 'DECIMATE')
        mod.ratio = TRI_BUDGET / tris
        bpy.ops.object.modifier_apply(modifier=mod.name)
        obj.data.calc_loop_triangles()
    bpy.ops.object.shade_smooth() if mid in ('snowman',) else None
    pts = [obj.matrix_world @ mathutils.Vector(c) for c in obj.bound_box]
    mn = [min(p[i] for p in pts) for i in range(3)]
    mx = [max(p[i] for p in pts) for i in range(3)]
    offset = mathutils.Vector(((mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2, mn[2]))
    obj.data.transform(mathutils.Matrix.Translation(-offset))
    obj.location = (0, 0, 0)
    obj.name = mid
    obj.data.name = mid
    mats = {}
    for slot in obj.material_slots:
        m = slot.material
        if m is None:
            continue
        p = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if m.use_nodes else None
        info = {'color': [1, 1, 1, 1], 'texture': '', 'emission': [0, 0, 0], 'metallic': 0.0, 'roughness': 0.7}
        if p:
            bc = p.inputs['Base Color']
            info['color'] = list(bc.default_value)
            if bc.is_linked:
                node = bc.links[0].from_node
                if node.type == 'TEX_IMAGE' and node.image:
                    img = node.image
                    name = f'{mid}_albedo.png'
                    img.filepath_raw = os.path.join(tex_dir, name)
                    img.file_format = 'PNG'
                    img.save()
                    info['texture'] = name
                    info['color'] = [1, 1, 1, 1]
            em = p.inputs.get('Emission Color')
            st = p.inputs['Emission Strength'].default_value
            if em is not None and st > 0:
                info['emission'] = [em.default_value[i] * st for i in range(3)]
            if not p.inputs['Metallic'].is_linked:
                info['metallic'] = p.inputs['Metallic'].default_value
            if not p.inputs['Roughness'].is_linked:
                info['roughness'] = p.inputs['Roughness'].default_value
            a = p.inputs['Alpha'].default_value
            info['color'][3] = a
        mats[m.name] = info
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, mid + '.fbx'), use_selection=False, object_types={'MESH'},
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             mesh_smooth_type='FACE', path_mode='STRIP', embed_textures=False, bake_space_transform=True)
    report[mid] = {'tris': len(obj.data.loop_triangles), 'size': [round(mx[i] - mn[i], 3) for i in range(3)], 'materials': mats}
json.dump(report, open(os.path.join(out, 'holiday_models.json'), 'w'), indent=1)
print('DONE', {k: v['tris'] for k, v in report.items()})
