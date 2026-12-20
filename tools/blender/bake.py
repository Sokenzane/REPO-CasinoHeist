import bpy, bmesh, json, math, os, sys, struct, gzip
import numpy as np
from mathutils import Vector, Matrix
from model import *
kind=sys.argv[-1]
build(kind)
out=Path("assets")
SIZE=2048 if kind=='dealer' else 1024
sc=bpy.context.scene
def node_matrix(name):
    return Matrix.Translation(origins[name])
parts = [o for o in sc.objects if o.type == 'MESH' and "node" in o]
# apply modifiers
for o in parts:
    bpy.context.view_layer.objects.active = o
    for m in list(o.modifiers):
        try: bpy.ops.object.modifier_apply(modifier=m.name)
        except Exception as e: print("mod fail", o.name, m.name, e)
# polygon budget: collapse-decimate the dense cloth and cage meshes (keeps the silhouette, drops flat-area density)
budget = float(os.environ.get("DECIMATE", "0.42" if kind=="dealer" else "0.52"))
if budget:
    for o in parts:
        t = sum(len(p.vertices) - 2 for p in o.data.polygons)
        if t > 600:
            r = max(0.25, min(1.0, (600 + (t - 600) * budget) / t))
            d = o.modifiers.new("dec", 'DECIMATE'); d.ratio = r
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.modifier_apply(modifier="dec")


from bake_astra import PAL, batch
tris=sum(len(p.vertices)-2 for o in parts for p in o.data.polygons)
print("Geometry",tris,flush=True)
# The combined 80k ceiling is checked against both exports by tests/verify.py.
if kind=="dealer":
    pivots={"Hips":(0,0,0),"Chest":(0,0,.78),"Head":(0,-.05,1.37)}
    for side,x in [("L",-.402),("R",.402)]:
        for joint,z in [("UpperArm",1.274),("ForeArm",.844),("Hand",.414)]:
            pivots[joint+side]=(x,0,z)
    assert origins == pivots, "Dealer rest pivots changed"
parts=batch(parts)
img = bpy.data.images.new("atlas_col", SIZE, SIZE, alpha=False); img.colorspace_settings.name = 'sRGB'
img_ao = bpy.data.images.new("atlas_ao", SIZE, SIZE, alpha=False); img_ao.colorspace_settings.name = 'Non-Color'
mats = {}
def make_mat(k):
    spec = PAL.get(k, dict(c=(0.5,0.5,0.5), c2=(0.3,0.3,0.3), scale=10))
    m = bpy.data.materials.new("bk_"+k); m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; L = nt.links
    bsdf = N["Principled BSDF"]
    tc = N.new("ShaderNodeTexCoord")
    if spec.get("wood"):
        t = N.new("ShaderNodeTexWave"); t.wave_type='BANDS'; t.bands_direction='X'; t.inputs["Scale"].default_value=6; t.inputs["Distortion"].default_value=6; t.inputs["Detail"].default_value=4
        L.new(tc.outputs["Object"], t.inputs["Vector"]); fac = t.outputs["Fac"]
    elif spec.get("stripes"):
        t = N.new("ShaderNodeTexWave"); t.wave_type='BANDS'; t.bands_direction=spec.get('dir','Z'); t.inputs["Scale"].default_value=spec["stripes"]; t.wave_profile='SAW'
        L.new(tc.outputs["Object"], t.inputs["Vector"])
        mr = N.new("ShaderNodeMath"); mr.operation='GREATER_THAN'; mr.inputs[1].default_value=spec.get('thr',0.8)
        L.new(t.outputs["Fac"], mr.inputs[0]); fac = mr.outputs[0]
    else:
        t = N.new("ShaderNodeTexNoise"); t.inputs["Scale"].default_value=spec.get("scale",10); t.inputs["Detail"].default_value=6
        L.new(tc.outputs["Object"], t.inputs["Vector"])
        cr = N.new("ShaderNodeMapRange"); cr.inputs["From Min"].default_value=0.35; cr.inputs["From Max"].default_value=0.7
        L.new(t.outputs["Fac"], cr.inputs["Value"]); fac = cr.outputs["Result"]
    mix = N.new("ShaderNodeMix"); mix.data_type='RGBA'
    mix.inputs["A"].default_value=(*spec["c"],1); mix.inputs["B"].default_value=(*spec["c2"],1)
    L.new(fac, mix.inputs["Factor"])
    col = mix.outputs["Result"]
    if spec.get("wear"):
        # Sparse exposed metal flecks in the enamel, independent of atlas UVs.
        cut=N.new("ShaderNodeMath"); cut.operation="GREATER_THAN"
        cut.inputs[1].default_value=.79
        L.new(fac,cut.inputs[0])
        worn=N.new("ShaderNodeMix"); worn.data_type='RGBA'
        L.new(cut.outputs[0],worn.inputs["Factor"])
        L.new(col,worn.inputs["A"])
        worn.inputs["B"].default_value=(.105,.09,.078,1)
        col=worn.outputs["Result"]
    if spec.get("streak"):
        s2 = N.new("ShaderNodeTexWave"); s2.wave_type='BANDS'; s2.bands_direction='X'; s2.inputs["Scale"].default_value=18; s2.inputs["Distortion"].default_value=3
        L.new(tc.outputs["Object"], s2.inputs["Vector"])
        m2 = N.new("ShaderNodeMix"); m2.data_type='RGBA'; m2.blend_type='MULTIPLY'; m2.inputs["Factor"].default_value=0.25
        L.new(col, m2.inputs["A"]); L.new(s2.outputs["Color"], m2.inputs["B"]); col = m2.outputs["Result"]
    if spec.get("grime"):
        # darker, dirtier toward the floor
        sep = N.new("ShaderNodeSeparateXYZ"); L.new(N.new("ShaderNodeNewGeometry").outputs["Position"], sep.inputs[0])
        mr = N.new("ShaderNodeMapRange"); mr.inputs["From Min"].default_value=0.0; mr.inputs["From Max"].default_value=0.5
        mr.inputs["To Min"].default_value=0.45; mr.inputs["To Max"].default_value=1.0
        L.new(sep.outputs["Z"], mr.inputs["Value"])
        m3 = N.new("ShaderNodeMix"); m3.data_type='RGBA'; m3.blend_type='MULTIPLY'; m3.inputs["Factor"].default_value=1.0
        L.new(col, m3.inputs["A"]); L.new(mr.outputs["Result"], m3.inputs["B"]); col = m3.outputs["Result"]
    L.new(col, bsdf.inputs["Base Color"])
    it = N.new("ShaderNodeTexImage"); it.image = img; N.active = it; it.select = True
    m["it"] = it.name
    return m
for o in parts:
    k = o["mat"]
    if k not in mats: mats[k] = make_mat(k)
    o.data.materials.clear(); o.data.materials.append(mats[k])

# ---------------- UV atlas ----------------
bpy.ops.object.select_all(action='DESELECT')
for o in parts: o.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.003, scale_to_bounds=False)
bpy.ops.uv.select_all(action='SELECT')
bpy.ops.uv.pack_islands(margin=0.003, rotate=True, shape_method="AABB")
bpy.ops.object.mode_set(mode='OBJECT')

# ---------------- bake ----------------
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'
sc.cycles.samples = 4
sc.render.bake.margin = SIZE//512
sc.render.bake.use_clear = True
bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'})

for m in mats.values():
    m.node_tree.nodes[m["it"]].image = img_ao
sc.cycles.samples=24
sc.world=bpy.data.worlds.new("Ambient")
bpy.ops.object.bake(type="AO")
def pixels(image):
    data=np.empty(SIZE*SIZE*4,dtype=np.float32)
    image.pixels.foreach_get(data)
    return data.reshape(-1,4)[:,:3]
rgb=pixels(img)*np.power(0.39+0.61*pixels(img_ao),1/2.2)
with gzip.open(out/(kind+"_atlas.bin.gz"),"wb") as stream:
    stream.write(b"BMA1"+struct.pack("<i",SIZE)+(rgb.clip(0,1)*255+.5).astype("uint8").tobytes())
# ---------------- export ----------------
groups = {}
for o in parts:
    groups.setdefault(o["node"], []).append(o)
blob = bytearray(b"BMV1")
blob += struct.pack("<i", len(groups))
total_tris = 0
for node, objs in groups.items():
    inv = node_matrix(node).inverted()
    rot = inv.to_3x3()
    verts, idx, key = [], [], {}
    for o in objs:
        me = o.data
        me.calc_loop_triangles()
        uvl = me.uv_layers.active.data
        mw = o.matrix_world; nw = mw.to_3x3().inverted().transposed()
        cn = me.corner_normals
        for tri in me.loop_triangles:
            ids = []
            for li in tri.loops:
                vi = me.loops[li].vertex_index
                p = inv @ (mw @ me.vertices[vi].co)
                n = (rot @ (nw @ cn[li].vector)).normalized()
                uv = uvl[li].uv
                g = (p.x, p.z, p.y, n.x, n.z, n.y, uv.x, uv.y)
                k = tuple(round(x, 5) for x in g)
                if k not in key:
                    key[k] = len(verts); verts.append(g)
                ids.append(key[k])
            idx += [ids[0], ids[2], ids[1]]   # mirror swizzle flips winding
    total_tris += len(idx) // 3
    nb = node.encode()
    blob += struct.pack("<i", len(nb)) + nb + struct.pack("<ii", len(verts), len(idx))
    for g in verts: blob += struct.pack("<8f", *g)
    blob += struct.pack(f"<{len(idx)}i", *idx)
with gzip.open(os.path.join(out, kind+"_mesh.bin.gz"), "wb") as f: f.write(bytes(blob))
print("nodes", len(groups), "tris", total_tris, "bytes", len(blob))
