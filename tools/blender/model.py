"""Metres, +Y toward the dealer, +Z up. Rig origins are pivots in this space."""
import bpy,bmesh,random
from math import *
from mathutils import Vector
from pathlib import Path
rng=random.Random(162)
origins={}
def tag(key,p=(0,0,0)):
    global node
    node=key
    origins[key]=p

def finish(o,m,b=0,smooth=False):
    o['node']=node
    o['mat']=m
    o.name=node+'.'+m
    if smooth:
        for p in o.data.polygons: p.use_smooth=True
    if b:
        mod=o.modifiers.new('Worn edges','BEVEL')
        mod.width=b
        mod.segments=1 if node in ("Room","Ladder","Table","HatchFrame") else 2
    return o

def mesh(v,f,m,b=0,smooth=False):
    me=bpy.data.meshes.new(node)
    me.from_pydata(v,[],f)
    bm=bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(me)
    bm.free()
    o=bpy.data.objects.new(node,me)
    bpy.context.collection.objects.link(o)
    return finish(o,m,b,smooth)

def box(p,d,m,b=.005,a=0):
    x,y,z=[i/2 for i in d]
    v=[(u,v,w) for w in (-z,z) for u,v in [(-x,-y),(x,-y),(x,y),(-x,y)]]
    o=mesh(v,[(0,1,2,3),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,4+i) for i in range(4)],m,b)
    o.location=p
    o.rotation_euler.z=a
    return o

def rod(p,q,r,m,n=10,b=.002,r2=None):
    v=Vector(q)-Vector(p)
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if r2 is None else r2,depth=v.length,location=Vector(p)+v/2)
    o=bpy.context.object
    o.rotation_euler=v.to_track_quat('Z','Y').to_euler()
    return finish(o,m,b)

def ring(p,r,w,m,vertical=False,n=24):
    bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=w,major_segments=n,minor_segments=6,location=p,rotation=(pi/2 if vertical else 0,0,0))
    return finish(bpy.context.object,m,smooth=True)

def cage(p,rows,m,n=12,sub=1):
    v=[]
    for z,rx,ry,*shift in rows:
        x,y=(shift+[0,0])[:2]
        for j in range(n):
            t=2*pi*j/n
            v.append((x+rx*cos(t),y+ry*sin(t),z))
    f=[tuple(range(n)),tuple(range(len(v)-n,len(v)))]
    for i in range(len(v)-n):
        k=i+1 if (i+1)%n else i+1-n
        f.append((i,k,k+n,i+n))
    o=mesh(v,f,m,smooth=True)
    o.location=p
    if sub: o.modifiers.new('Shape','SUBSURF').levels=sub
    return o

def oval(p,d,m,n=10):
    x,y,z=d
    return cage(p,[(z*sin(t),x*cos(t),y*cos(t)) for t in (-1.45,-.76,0,.76,1.45)],m,n)

def letters(p,string,size,m,wall=False):
    bpy.ops.object.text_add(location=p,rotation=(pi/2 if wall else 0,0,0))
    o=bpy.context.object
    o.data.body=string
    o.data.align_x='CENTER'
    o.data.align_y='CENTER'
    o.data.size=size
    o.data.extrude=.001
    o.data.resolution_u=2
    bpy.ops.object.convert(target='MESH')
    return finish(bpy.context.object,m)

def build(kind):
    from dealer import dealer
    bpy.ops.wm.read_factory_settings(use_empty=True)
    (dealer if kind=='dealer' else room)()
    bpy.context.view_layer.update()


def room():
    tag("Room")
    for x in range(-3,3):
        for y in range(-2,3):
            box((x+.5,y,-.061),(.996,.996,.12),'tile',.006)
    for s in (-1,1):
        for i in range(-2,3):
            box((3.08*s,i,1.3),(.16,.997,2.6),'stone')
        for i in range(-3,3):
            box((i+.5,s*2.58,1.3),(.997,.16,2.6),'stone')
        for i in (-2.82,-1.62,1.62,2.82):
            box((i,s*2.44,1.3),(.135,.14,2.6),'oak')
        box((0,s*2.433,.2),(6,.14,.4),'oak')
        box((s*2.932,0,.2),(.14,5,.4),'oak')
        for i in range(2):
            x=s*(2.88-i*.19)
            z=2.27+i*.145
            rod((x,-2.5,z),(x,2.5,z),.086-i*.035,'rust',12,0)
            for y in (-2,-.77,1.4,2):
                rod((x,y,z),(x,y+.065,z),.108-i*.035,'iron')
    for x,w,y,d in [(.65,4.7,0,5),(-2.87,.26,0,5),(-2.22,1.04,.535,3.93),(-2.22,1.04,-2.485,.03)]:
        box((x,y,2.68),(w,d,.16),'tile')
    for x in (-2.53,-2.26,2.48):
        rod((x,2.29,.1),(x,2.29,2.6),.089,'rust')
        for z in (.52,1.62,2.34): rod((x,2.29,z),(x,2.29,z+.09),.112,'iron')
    ring((2.48,2.139,1.43),.173,.024,'red',True)
    for i in range(3):
        t=i*pi/3
        rod((2.48-.17*cos(t),2.139,1.43-.17*sin(t)),(2.48+.17*cos(t),2.139,1.43+.17*sin(t)),.012,'wine',7,0)
    for x,y,z in [(2.32,1.52,0),(2.32,.81,0),(2.32,1.49,.62),(-2.39,1.52,0),(2.44,-1.83,0)]:
        box((x,y,z+.31),(.73,.65,.6),'wood')
        for i in [-1,1]:
            box((x+i*.272,y,z+.31),(.064,.68,.62),'oak')
            box((x,y,z+.31+i*.25),(.76,.7,.073),'oak')
        box((x,y-.342,z+.31),(.71,.035,.075),'carton').rotation_euler.y=.66
    for i in range(11):
        x,y,z=(-2.58+i*.145,1.44,.61) if i<4 else (2.76,-1.18+.16*(i-4),0)
        cage((x,y,z),[(0,.056,.056),(.172,.057,.057),(.213,.024,.024),(.31,.022,.022),(.32,.028,.028)],'glass',9,0)
        rod((x,y,z+.056),(x,y,z+.14),.057,'carton',9,0)
    rod((1.83,-1.74,0),(1.83,-1.74,.005),.213,'black',18,0)
    for i in range(-4,5):
        box((1.83+i*.04,-1.74,.009),(.017,sqrt(.166-.0064*i*i),.009),'iron',0)
    # Art deco ticket booth, inset black enamel and paired chip medallions.
    for y,w,h,m in [(2.36,3.04,.645,'gold'),(2.31,2.994,.604,'wine'),(2.26,2.84,.46,'black')]:
        box((0,y,2.14),(w,.066,h),m,.029)
    for sign in (-1,1):
        for j in range(3):
            box((sign*1.52,2.249,2.14+.09*(j-1)),(.43-.09*abs(j-1),.065,.044),'gold')
        for j,m in enumerate(['gold','red','black']):
            rod((sign*1.265,2.23-j*.02,2.14),(sign*1.265,2.205-j*.02,2.14),.202-.031*j,m,20,0)
    tag("Marquee")
    letters((0,2.21,2.14),'BUST STOP',.404,'ivory',True)
    for sign in (-1,1):
        letters((sign*1.265,2.15,2.14),'21',.18,'gold',True)
        for j in range(-9,10):
            rod((j*.136,2.27,2.14+sign*.262),(j*.136,2.226,2.14+sign*.262),.021,'ivory',7,0,.015)
    tag("Room")
    # Back bar with staggered bottles and a row of tumblers.
    for z in (.86,1.42):
        box((-1.37,2.245,z),(1.54,.41,.071),'oak')
        box((-1.37,2.035,z), (1.55,.02,.025),'gold',0)
        for i in range(9):
            x=-2+i*.149
            h=rng.uniform(.16,.255)
            if i in (3,7):
                rod((x,2.17,z+.04),(x,2.17,z+.16),.045,'iron',9,0,.062)
                rod((x,2.17,z+.16),(x,2.17,z+.164),.051,'black',9,0)
                continue
            cage((x,2.21,z+.036),[(0,.054,.054),(h,.055,.055),(h+.04,.023,.023),(h+.109,.022,.022)],['glass','wine','oak'][i%3],8,0)
            rod((x,2.21,z+.10),(x,2.21,z+.17),.056,'carton' if i%2 else 'red',8,0)
            rod((x,2.21,z+h+.109),(x,2.21,z+h+.126),.025,'gold',7,0)
    # Dartboard in the old pipe bay
    for i,m in enumerate(['oak','black','red','ivory','glass','black','red']):
        r=[.42,.396,.346,.318,.212,.19,.05][i]
        rod((1.21,2.29-i*.012,1.3),(1.21,2.27-i*.012,1.3),r,m,24,0)
    for j in range(10):
        a=j*pi/5
        mesh([(1.21+r*cos(t),2.187,1.3+r*sin(t)) for r,t in [(.05,a),(.314,a),(.314,a+.31),(.05,a+.31)]],[(0,1,2,3)],'iron')
    for x,z in [(1.24,1.36),(1.09,1.25),(1.51,1.77)]:
        rod((x,2.19,z),(x+.054,1.964,z+.073),.008,'gold',6,0)
        box((x+.05,1.99,z+.066),(.013,.085,.062),'red',0)
    # Cash sacks, tied necks and coin seals
    for x,y,z in [(2.29,.78,.62),(-2.39,.75,0),(1.77,2.04,0)]:
        cage((x,y,z),[(0,.17,.16),(.12,.235,.21),(.31,.203,.18),(.43,.079,.087,.04),(.49,.12,.11,.07)],'carton',10,0)
        rod((x+.04,y,.412+z),(x+.04,y,.45+z),.094,'wine',10,0)
        letters((x,y-.208,z+.18),'$',.181,'black',True)
    # Clock, old adverts and sagging cable on the side walls
    for x in (-2.94,2.94):
        for i in range(3):
            y=-1.52+i*.76
            box((x,y,1.31),(.042,.56,.81),'oak')
            box((x*.99,y,1.31),(.021,.496,.74),['wine','glass','carton'][i],0)
            for z,t in [(1.49,['ACE','LUCK','NO'][i]),(1.17,['HIGH','7','IOUs'][i])]:
                letters((x*.983,y,z),t,.144,'ivory' if i<2 else 'black',True).rotation_euler.z=-copysign(pi/2,x)
        v=[(x*.977,-2.36+i*.39,2.18-.26*abs(sin(i*pi/6))) for i in range(13)]
        for a,b in zip(v,v[1:]): rod(a,b,.017,'black',6,0)
    for i,m in enumerate(['gold','ivory']):
        rod((0,-2.415+i*.03,1.64),(0,-2.38+i*.03,1.64),.33-.04*i,m,24,0)
    for j in range(12):
        t=j*pi/6
        box((.244*sin(t),-2.337,1.64+.244*cos(t)),(.017,.015,.05),'ink',0).rotation_euler.y=t
    for x,z in [(.104,.188),(-.116,.034)]: rod((0,-2.32,1.64),(x,-2.32,1.64+z),.014,'black',6,0)

    tag("Table")
    rim=[(1.59*sin(i*pi/40),.56-1.76*cos(i*pi/40)) for i in range(-20,21)]
    for z,h,m in [(.652,.146,'oak'),(.798,.042,'felt')]:
        v=[(x,y,k) for k in (z,z+h) for x,y in rim]
        n=len(rim)
        mesh(v,[tuple(range(n)),tuple(range(n,n*2))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],m,.008)
    for i in range(0,40,2):
        a,b=rim[i],rim[i+2]
        rod((*a,.838),(*b,.838),.074,'wine',10,.008)
        rod((*a,.726),(*b,.726),.017,'gold',7,0)
        rod((*a,.9),(*a,.919),.013,'gold',6,0)
    for x in (-.81,.81):
        for y in (-.54,.364):
            cage((x,y,0),[(0,.137,.137),(.06,.146,.146),(.11,.097,.097),(.45,.072,.072),(.6,.11,.11),(.662,.113,.113)],'oak',10,0)
    box((-1.13,.413,.862),(.6,.247,.043),'black')
    for i,m in enumerate(['ivory','red','blue','black','gold']):
        for j in range(6):
            x=-1.36+.116*i
            rod((x,.414,.885+j*.016),(x,.414,.900+j*.016),.048,m,14,0)
    box((.808,.4,.912),(.216,.247,.14),'oak',.012).rotation_euler.x=.25
    box((.808,.38,.993),(.16,.192,.021),'wine').rotation_euler.x=.25
    box((0,-.055,.847),(.44,.149,.014),'gold',.006)
    tag("Spot")
    ring((0,0,.005),.089,.005,'gold',False,24)
    for i in [-1,0,1]:
        box((i*.148,-.168,.008),(.141,.092,.012),'gold',.005)
    tag("Stool")
    rod((0,0,0),(0,0,.052),.217,'iron',14)
    rod((0,0,.05),(0,0,.485),.054,'rust')
    ring((0,0,.205),.147,.014,'gold')
    for s in (-1,1): rod((0,0,.14),(s*.14,0,.204),.014,'iron',7,0)
    cage((0,0,0),[(.436,.161,.161),(.47,.244,.244),(.57,.232,.232),(.59,.157,.157)],'wine',16)
    ring((0,0,.518),.224,.01,'gold')
    tag("Ladder",(-2.22,-2.295,0))
    for s in [-1,1]:
        rod((-2.22+s*.331,-2.165,0),(-2.22+s*.342,-2.38,3),.059,'wood',7)
    for i in range(10):
        y=-2.165-i*.023
        rod((-2.56,y,.213+i*.297),(-1.88,y,.218+i*.296),.038,'wood',8)
    tag("Bulb")
    rod((0,.02,2.6),(0,.02,2.36),.007,'black')
    rod((0,.02,2.59),(0,.02,2.555),.075,'iron',14)
    rod((0,.02,2.39),(0,.02,2.245),.048,'iron',16)
    for i in range(4): ring((0,.02,2.255+i*.018),.048,.006,'gold',False,16)
    cage((0,.02,0),[(2.296,.167,.167),(2.31,.164,.164),(2.36,.057,.057)],'glass',20,0)
    ring((0,.02,2.296),.166,.006,'gold')
    tag("Glow")
    cage((0,.02,0),[(2.088,.015,.015),(2.097,.051,.051),(2.14,.078,.078),(2.18,.073,.073),(2.22,.04,.04),(2.261,.037,.037)],'carton',18)
    tag("Hatch",(0,.5,0))
    for i in range(-2,3):
        box((i*.197,0,.012),(.191,.985,.032),'wood',.004)
        for y in (-.449,.45): rod((i*.197,y,.022),(i*.197,y,.035),.012,'iron',7,0)
    for s in [-1,1]:
        box((.35*s,.282,.043),(.074,.416,.024),'iron')
        rod((.27*s,.5,.042),(.43*s,.5,.042),.035,'iron')
        for y in (.11,.23,.4): rod((s*.35,y,.055),(s*.35,y,.066),.016,'gold',7,0)
    box((0,-.261,.045),(.153,.107,.026),'iron')
    ring((0,-.328,.076),.084,.018,'gold')
    rod((0,-.292,.063),(0,-.229,.063),.023,'iron')
    tag("HatchFrame")
    box((0,0,.003),(1.025,1.025,.006),'ink',0)
    for s in [-1,1]:
        box((s*.55,0,.019),(.09,1.19,.038),'oak')
        box((0,s*.55,.019),(1,.09,.038),'oak')
        for t in [-1,1]: box((t*.54,s*.54,.044),(.101,.101,.017),'iron')
    tag("Rug")
    v=[(i*.074,j*.073+rng.uniform(-.02,.02),.016+.014*sin(i*1.6+j*.4)+.003*cos(j)) for j in range(-6,7) for i in range(-5,6)]
    rug=mesh(v,[(i,i+1,i+12,i+11) for i in range(132) if i%11!=10],'wine',smooth=True)
    rug.modifiers.new('Hem','SOLIDIFY').thickness=.009
    for j in range(-6,7): box((-.406,j*.073,.018),(.097,.024,.009),'carton',0,rng.uniform(-.13,.13))
    tag("Box")
    box((0,0,.19),(.495,.592,.38),'carton')
    box((0,0,.19),(.096,.599,.39),'wood')
    box((.249,0,.192),(.008,.23,.11),'ivory')
    tag("Card")
    box((0,0,0),(.116,.17,.005),'ivory',.002)
    tag("Back")
    box((0,0,.001),(.116,.17,.006),'ivory',.002)
    box((0,0,.004),(.106,.16,.002),'wine',0)
    box((0,0,.006),(.056,.056,.001),'gold',0,pi/4)
    for i,m in enumerate(['ivory','red','blue','black','gold']):
        tag('Chip'+str(i))
        rod((0,0,0),(0,0,.019),.057,m,18)
        for j in range(8):
            a=pi*j/4
            box((.049*cos(a),.049*sin(a),.01),(.018,.014,.021),'red' if i==0 else 'ivory',0,a)
    # Space movable props apart during baking to avoid casting resting shadows onto one another.
    for j,key in enumerate(list(origins)):
        if key in ['Room','Table','Ladder','Bulb','Glow','Marquee']: continue
        off=Vector((6+j*2,0,0))
        origins[key]=Vector(origins[key])+off
        for o in bpy.context.scene.objects:
            if o.get('node')==key: o.location+=off

