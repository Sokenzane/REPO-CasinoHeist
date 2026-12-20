"""Run from the project root. Preview the actual BMV1/BMA1 exports."""
import gzip,struct,io,sys
import numpy as np
from model import *
from bake_astra import PAL
from mathutils import Euler
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine="CYCLES"
sc.cycles.samples=12
sc.cycles.use_denoising=True
sc.render.resolution_percentage=100
sc.world=bpy.data.worlds.new("World")
sc.world.color=(.015,.009,.016)
sc.view_settings.view_transform="AgX"
sc.view_settings.look="AgX - Medium High Contrast"
models={}
def load(k):
    buf=io.BytesIO(gzip.open('assets/'+k+'_mesh.bin.gz').read())
    def num(): return struct.unpack('<I',buf.read(4))[0]
    assert buf.read(4)==b'BMV1'
    raw=gzip.open('assets/'+k+'_atlas.bin.gz').read()
    assert raw[:4]==b'BMA1'
    size=struct.unpack_from("<I",raw,4)[0]
    im=bpy.data.images.new(k,size,size,alpha=False)
    pixels=np.ones((size*size,4),dtype=np.float32)
    pixels[:,:3]=np.frombuffer(raw[8:],dtype='u1').reshape(-1,3)/255
    im.pixels.foreach_set(pixels.ravel())
    im.update()
    mat=bpy.data.materials.new(k)
    mat.use_nodes=True
    nt=mat.node_tree
    tex=nt.nodes.new("ShaderNodeTexImage")
    tex.image=im
    nt.links.new(tex.outputs[0],nt.nodes['Principled BSDF'].inputs['Base Color'])
    for _ in range(num()):
        name=buf.read(num()).decode()
        vc,ic=num(),num()
        data=np.frombuffer(buf.read(vc*32),'<f4').reshape(-1,8)
        f=np.frombuffer(buf.read(ic*4),'<i4').reshape(-1,3)[:,[0,2,1]]
        print(name,vc,ic)
        me=bpy.data.meshes.new(name)
        me.from_pydata(data[:,[0,2,1]].tolist(),[],f.tolist())
        me.materials.append(mat)
        uv=me.uv_layers.new()
        uv.data.foreach_set('uv',data[f.ravel(),6:].ravel().tolist())
        me.update()
        # Flat castings already have the correct normals. Feeding thousands
        # of disconnected bevel faces to the custom-normal importer is unsafe.
        if np.any(np.ptp(data[f,3:6],axis=1) > 1e-4):
            me.polygons.foreach_set('use_smooth',[True]*len(f))
            me.normals_split_custom_set_from_vertices(data[:,[3,5,4]].tolist())
        if name=="Head":
            face_mat=mat.copy()
            face_mat.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.36
            me.materials[0]=face_mat
        models[name]=me
def part(name,p=(0,0,0),a=0,s=1,parent=None):
    o=bpy.data.objects.new(name,models[name])
    sc.collection.objects.link(o)
    o.parent=parent
    o.location=p
    o.rotation_euler.z=a
    o.scale=(s,s,s)
    return o
def light(p,w,col,size=1,aim=None):
    d=bpy.data.lights.new('Light','AREA' if aim else 'POINT')
    d.energy=w
    d.color=col
    o=bpy.data.objects.new('Light',d)
    sc.collection.objects.link(o)
    o.location=p
    if aim:
        d.size=size
        o.rotation_euler=(Vector(aim)-o.location).to_track_quat('-Z','Y').to_euler()
    else: d.shadow_soft_size=size
def render(file,p,target,lens,w=1100,h=700,ortho=0):
    if "--dealer" in sys.argv and file.split("/")[-1] in ("icon","closed","open"): return
    if "--only" in sys.argv and file.split("/")[-1] not in sys.argv[sys.argv.index("--only")+1:]: return
    if "--cheat" in sys.argv and not file.endswith("cheat"): return
    if "--table" in sys.argv and file.split("/")[-1] not in ("room","table","overview","side","cheat","gloat"): return
    cam=bpy.data.cameras.new("Camera")
    o=bpy.data.objects.new("Camera",cam)
    sc.collection.objects.link(o)
    sc.camera=o
    o.location=p
    o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
    cam.lens=lens
    if ortho: cam.type='ORTHO';cam.ortho_scale=ortho
    sc.render.resolution_x=w
    sc.render.resolution_y=h
    sc.render.filepath=str(Path(file+'.png').resolve())
    for ob in sc.objects:
        if ob.type!='MESH' or not ob.get("mat") or ob.data.materials: continue
        key=ob['mat']
        m=bpy.data.materials.new(key)
        m.use_nodes=True
        bs=m.node_tree.nodes["Principled BSDF"]
        bs.inputs["Base Color"].default_value=(*PAL[key]['c'],1)
        ob.data.materials.append(m)
    bpy.ops.render.render(write_still=True)
def reset():
    for ob in list(sc.objects): bpy.data.objects.remove(ob,do_unlink=True)
def sharp(p,a=0,pose="idle"):
    # Sample the peaks of the runtime poses. Use the same shortest-arc rotation
    # from the vertical rest axis as SceneSet.Segment, including for the hands.
    root=part('Hips',p,a)
    rise={'gloat':.031,'sulk':-.093,'surprise':.12}.get(pose,0)
    lean=-.077 if pose=='deal' else 0
    chest=part('Chest',(0,lean,.78+rise),parent=root)
    face=part('Head',(0,-.05,.59),parent=chest)
    face.rotation_euler.x=radians({'gloat':-9,'sulk':24,'surprise':-18}.get(pose,0))
    if pose=='cheat':
        face.rotation_euler.z=radians(-58)
        face.rotation_euler.y=radians(11)
    for s,k in [(-1,'L'),(1,'R')]:
        u=Vector((.402*s,lean,1.274+rise))
        e=Vector((.55*s,-.136,.985+rise))
        h=Vector((.384*s,-.525,.96+rise))
        tip=h+Vector((-.08*s,-.26,-.072))
        if s<0:
            h=Vector((-.432,-.517,.956))
            tip=h+Vector((0,-.3,0))
            if pose=='sweep':
                tip=Vector((-.035,-1.421,.93))
                h=tip+(u-tip).normalized()*.27+Vector((0,0,.063))
                e=(u+h)*.5+Vector((-.145,0,.045))
        if pose=='gloat':
            h=Vector((.081*s,-.511,1.1+.063*s))
            tip=Vector((.026*s,-.781,1.16+.063*s))
        if pose=='sulk':
            h=Vector((.16*s,-.511,1.115))
            tip=Vector((.1*s,-.611,1.337))
        if pose=='surprise':
            h=Vector((.53*s,-.371,1.57))
            tip=Vector((.61*s,-.481,1.83))
        if pose=='cheat' and s==1:
            h=Vector((.49,-.541,1.27))
            tip=Vector((.58,-.681,1.48))
            ace((.49,.36,1.1675),1.6,(radians(79),radians(-13.5),radians(-12)))
        if pose in ('deal','far') and s==1:
            card=Vector((-.9,-.17,.87)) if pose=='far' else Vector((.194,.058,1.059))
            ace(card,1,(0,0,-.2))
            tip=card-Vector(p)+Vector((0,0,.036))
            h=tip+(u-tip).normalized()*.27+Vector((0,0,.063))
            e=(u+h)*.5+Vector((.145*s,0,.045))
            if pose=='far':
                e.x=max(0,e.x)
                h.x=max(-.66,h.x)
        for name,x,y,l in [('UpperArm',u,e,.43),('ForeArm',e,h,.43),('Hand',h,tip,.3)]:
            obj=part(name+k,x,parent=root)
            obj.rotation_euler=Vector((0,0,-1)).rotation_difference((y-x).normalized()).to_euler()
            obj.scale.z=(x-y).length/l
            if name=='Hand' and s<0 and p[1]>0:
                if pose in ('idle','deal','far','cheat'):
                    part('Chip4',(.054,.115,-.267),parent=obj).rotation_euler.x=pi/2
                else:
                    part('Chip4',(-.378,.237,.841))
def studio():
    light((-1,-2,3),170,(1,.79,.62),2,(0,0,.6))
    light((2,-1,2),90,(.55,.69,1),2,(0,0,.7))
    light((1,1.7,2.4),240,(1,.19,.055),1,(0,0,.8))
def hatch(angle=0):
    part("HatchFrame")
    part("Hatch",(0,.5,0)).rotation_euler.x=-radians(angle)
def ace(p,s,a):
    card=part("Card",p,0,s)
    card.rotation_euler=a
    for pos,t,size in [((-.037,.063,.003),'A',.035),((.037,-.063,.003),'A',.035)]:
        ob=letters(pos,t,size,'ink')
        ob.parent=card
    for i in [-1,1]:
        ob=oval((i*.014,-.006,.004),(.019,.019,.002),'ink')
        ob.parent=card
    ob=mesh([(-.031,0,.005),(0,.041,.005),(.031,0,.005),(.014,-.015,.005),(-.014,-.015,.005)],[(0,1,2,3,4)],'ink')
    ob.parent=card
    ob=mesh([(-.015,-.038,.005),(0,-.003,.005),(.015,-.038,.005)],[(0,1,2)],'ink')
    ob.parent=card
load('room')
tag('Decor')
studio()
rod((0,0,-.24),(0,0,-.024),.862,'black',64,.023)
for z in [-.062,-.206]: ring((0,0,z),.856,.01,'gold',False,64)
for j in range(52):
    t=j*pi/26
    box((.86*sin(t),-.86*cos(t),-.134),(.093,.012,.108),'gold' if j%2 else 'ink',.002,t).rotation_euler.y=.35
hatch()
ace((-.166,.04,.499),5.45,(1.13,-.32,-.1))
for i in range(4): part('Chip3' if i%2 else 'Chip1',(.274,-.14,.051+i*.071),.2*i,3.8)
part('Chip1',(.278,-.258,.418),0,4.36).rotation_euler.x=1.19
o=rod((.278,-.302,.442),(.278,-.317,.448),.162,'red',32)
o=letters((.278,-.347,.453),'5K',.157,'ivory',True)
o.rotation_euler.x=1.19
box((0,0,-.293),(25,25,.05),'ink')
light((0,1,.21),118,(1,.089,.009),.5)
# Stamp on a camera-facing disc
target=Vector((0,0,.286))
pos=Vector((0,-3.7,1.92))
rot=(pos-target).to_track_quat('Z','Y')
base=target+rot@Vector((.678,-.68,1.3))
for r,z,m in [(.197,0,'red'),(.156,.009,'ink')]:
    rod(base+rot@Vector((0,0,z)),base+rot@Vector((0,0,z+.009)),r,m,48,0)
letters(base+rot@Vector((0,0,.023)),'S',.311,'ivory').rotation_euler=rot.to_euler()
render("icon",pos,target,50,256,256,1.818)
reset()
load('dealer')
studio()
box((0,0,-.056),(20,20,.1),'tile')
for x,a in [(-1.49,0),(0,1.26),(1.49,pi)]: sharp((x,0,0),a)
render('docs/preview/dealer',(0,-6,2.02),(0,0,.93),50,1920,1024,4.6)
reset()
studio()
sharp((0,0,0))
render('docs/preview/face',(.49,-2.02,1.58),(0,-.13,1.53),66,1280,960)
render('docs/preview/hands',(.56,-2,1.52),(0,-.46,1.025),47,1440,840)
reset()
studio()
box((0,0,-.059),(12,12,.1),'stone')
hatch()
part("Rug",(-.576,.04,.084),.2)
render("docs/preview/closed",(1.13,-1.69,1.79),(0,0,0),43)
reset()
studio()
box((0,0,-.059),(12,12,.1),'stone')
hatch(110)
light((0,0,.123),14,(1,.42,.08),.24)
render("docs/preview/open",(1.23,-1.78,1.68),(0,0,.377),40)
reset()
for key in ["Table","Room"]: part(key)
part("Bulb",(-.67,0,0))
part('Ladder',(-2.22,-2.295,0))
bulbs=part('Marquee')
lit=bpy.data.materials.new('Marquee')
lit.use_nodes=True
bs=lit.node_tree.nodes['Principled BSDF']
bs.inputs['Emission Color'].default_value=(1,.46,.115,1)
bs.inputs['Emission Strength'].default_value=3
bulbs.data.materials[0]=lit
light((0,1.89,2.18),27,(1,.23,.04),.41)
light((-1.4,1.87,1.27),21,(1,.39,.09),.29)
light((1.56,1.85,1.53),23,(1,.37,.11),.26)
before=set(sc.objects)
sharp((0,1.021,0))
rig=set(sc.objects)-before
for i in range(4):
    a=(i-1.5)*.686
    part('Stool',(2.03*sin(a),.56-2.21*cos(a),0),a)
    loc=Vector((1.227*sin(a),.56-1.39*cos(a),.841))
    a=atan2(.803*sin(a),.82*cos(a))
    part("Spot",loc,a)
    for j in range(3): part('Chip'+str(i),loc+Vector((0,0,.02*j+.005)))
    for j,label in enumerate(['HIT','STAND','DOUBLE']):
        letters(loc+Euler((0,0,a)).to_matrix()@Vector(((j-1)*.148,-.168,.017)),label,.035,'ink').rotation_euler.z=a
    ace(loc+Euler((0,0,a)).to_matrix()@Vector((-.07,.22,.006)),1,(0,0,a))
letters((0,-.055,.858),'CONFIRM',.066,'ink')
part("Back",(.1,.25,.847))
ace((-.1,.25,.847),1,(0,0,0))
light((-.67,.02,2.065),118,(1,.664,.343),.155)
light((-.6,-1.8,1.82),32,(.62,.76,1),1.25,(0,1,1.21))
light((.8,1.76,2.33),46,(.42,.84,.72),.38,(0,1,1.1))
glow=part("Glow",(-.67,0,0))
glow.data=glow.data.copy()
em=bpy.data.materials.new('warm')
em.use_nodes=True
bs=em.node_tree.nodes['Principled BSDF']
bs.inputs['Emission Color'].default_value=(1,.72,.36,1)
bs.inputs['Emission Strength'].default_value=.55
glow.data.materials[0]=em
glow.visible_shadow=False
render("docs/preview/grip",(.035,-.55,1.235),(-.49,.293,.928),47,1344,896)
render("docs/preview/room",(1.14,-2.34,1.61),(0,.81,1.18),18,1200,780)
render("docs/preview/table",(.59,-1.81,1.96),(0,.13,1.089),24)



render("docs/preview/overview",(0,-2.24,2.38),(0,0,2.38-2.24*tan(radians(27.5))),13.94,1920,1080)
a=1.029
render("docs/preview/side",(2.03*sin(a),.56-2.21*cos(a),1.48),(1.227*sin(a),.56-1.39*cos(a),.84),29,960,540)

for pose in ('cheat','gloat','sulk','deal','surprise','sweep','far'):
    for ob in rig: bpy.data.objects.remove(ob,do_unlink=True)
    before=set(sc.objects)
    sharp((0,1.021,0),pose=pose)
    rig=set(sc.objects)-before
    eye=(.83,-1.5,1.68) if pose=='deal' else (.15,-1.47,1.56)
    if pose=='far':
        render("docs/preview/far",(-1.7,-1.7,2.1),(-.53,.39,1.025),34,1200,900)
        continue
    if pose=='sweep':
        render("docs/preview/sweep",(-.4,-1.7,2.2),(-.37,.46,1.075),32,1200,900)
        continue
    render("docs/preview/"+pose,eye,(0,.86,1.38),41,1200,900)
