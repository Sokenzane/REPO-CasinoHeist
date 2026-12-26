"""A sly, top-heavy card sharp seen over the felt from two to four metres.
Silhouette: low crescent bill, broad tailored shoulders and chunky mechanical claws.
All coordinates are in the original vertical rest pose, before the Unity axis swap.
"""
from math import sin, cos, pi, sqrt, exp, tau
from mathutils import Vector
from model import mesh, tag, cage, oval, letters, box, rod


def loft(rows, mat, sub=0):
    n = len(rows[0])
    verts = [p for row in rows for p in row]
    faces = [tuple(range(n)), tuple(range(len(verts)-n, len(verts)))]
    for i in range(len(verts)-n):
        j = i+1 if (i+1)%n else i+1-n
        faces.append((i,j,j+n,i+n))
    ob = mesh(verts, faces, mat, smooth=True)
    if sub:
        ob.modifiers.new("Tailoring","SUBSURF").levels = sub
    return ob


def angles(n):
    return [tau*i/n for i in range(n)]


def cord(path, r, mat, n=5):
    path = [Vector(p) for p in path]
    rows = []
    normal = Vector((0,1,0))
    for i,p in enumerate(path):
        axis = (path[min(i+1,len(path)-1)] - path[max(i-1,0)]).normalized()
        if abs(axis.dot(normal)) > .98:
            normal = Vector((0,0,1)) if abs(axis.z)<.9 else Vector((1,0,0))
        side = axis.cross(normal).normalized()
        normal = side.cross(axis)
        rows.append([p+r*(normal*cos(a)+side*sin(a)) for a in angles(n)])
    loft(rows,mat)


def stud(x,y,z,r,mat='gold'):
    rod((x,y+.006,z),(x,y-.006,z),r,mat,10,0)


def face():
    tag('Head',(0,-.05,1.37))
    cage((0,-.11,0),[(1.293,.106,.133),(1.313,.195,.186),(1.36,.274,.231),
         (1.424,.326,.259),(1.51,.342,.266),(1.598,.321,.251),
         (1.695,.29,.221),(1.79,.214,.181),(1.817,.085,.081)],'midnight',24,2)
    for s in (-1,1):
        # Swept temple locks with a split silhouette behind the ears.
        for j in range(3):
            cage((s*(.254+.022*j),.015+.044*j,1.52),
                 [(-.08+.018*j,.005,.009,s*.094,.071),(-.046,.043,.039,s*.047,.022),
                  (.05,.069,.056),(.135,.049,.044,-.035*s,-.013)],'pearl',7)
        oval((s*.314,-.081,1.511),(.065,.049,.089),'glove',9)
        oval((s*.349,-.116,1.51),(.024,.017,.05),'wine',7)
        # Oblique eye sockets with lighter limbal rings and hard catchlights.
        x = s*.121
        z = 1.565 + .006*s
        angle = .335*s
        for depth,w,d,h,mat in [(0,.083,.034,.077,'ink'),(.016,.073,.035,.067,'iris'),
                                 (.032,.059,.028,.058,'lime'),(.054,.019,.012,.046,'ink')]:
            ob = oval((x+depth*sin(angle),-.342-depth*cos(angle),z),(w,d,h),mat,11)
            ob.rotation_euler.z = angle
            ob.rotation_euler.y = -.14*s
        oval((x+.018*s-.009,-.404,z+.023),(.012,.006,.014),'spark',7)
        oval((x+.018*s+.009,-.404,z-.018),(.005,.004,.006),'spark',6)
        cord([(s*.05,-.381,1.61),(s*.124,-.382,1.641),(s*.183,-.348,1.647),
              (s*.212,-.312,1.632)],.013,'midnight',7)

    # Curve both rims of each tooth around the muzzle. Gold cap on one canine.
    def smile(t):
        return (.236*t, -.377+.089*t*t, 1.416+.071*t*t+.008*t, .044-.025*t*t)
    def slice_at(t, scale, depth, width):
        x,y,z,h = smile(t)
        return [(x,y+depth+width*cos(a),z+h*scale*sin(a)) for a in angles(10)]
    loft([slice_at(i/16,1.26,-.002,.015) for i in range(-16,17)],'ink')
    for j in range(-6,7):
        rows = []
        for u,scale in [(-.484,.67),(-.424,.98),(-.29,1),(.29,1),(.424,.98),(.484,.67)]:
            rows.append(slice_at((j+u)/6.7,scale*(.95+.045*cos(4*j)), -.014,.014))
        loft(rows,'gold' if j==3 else 'enamel')
    for s in (-1,1):
        cord([(s*.223,-.305,1.471+s*.008),(s*.241,-.284,1.497+s*.008),
              (s*.242,-.279,1.51+s*.008)],.006,'ink')

    # Slouched six-panel crown and a sprung bill with a bound edge.
    crown=[(1.663,.328,.271,0),(1.705,.341,.277,0),(1.757,.323,.258,-.004),
           (1.819,.264,.217,-.024),(1.868,.178,.149,-.048),(1.889,.073,.065,-.073),
           (1.891,.019,.017,-.079)]
    cage((0,-.1,0),crown,'visor',28,1)
    for a in angles(6):
        cord([(x+rx*cos(a),-.1+ry*sin(a),z) for z,rx,ry,x in crown],.004,'jade')
    oval((-.079,-.1,1.891),(.029,.028,.014),'gold',8)
    cage((0,-.1,0),[(1.642,.335,.278),(1.65,.349,.292),(1.71,.349,.292),
                     (1.714,.337,.279)],'black',32)
    def bill(t,u):
        return (.34*sin(t)*(1+.065*u),-.113-cos(t)*(.265+.203*u)-.035*u,
                1.679-.033*sin(t)**2-.032*u*u)
    rows=[]
    for i in range(-18,19):
        t=i*pi/38
        rows.append([(x,y,z+d) for u,d in [(0,0),(.45,.009),(.96,.009),(1,.006),
                    (1,-.005),(.96,-.009),(.45,-.009),(0,-.009)] for x,y,z in [bill(t,u)]])
    loft(rows,'visor')
    cord([bill(i*pi/38,1) for i in range(-18,19)],.005,'jade',6)
    for s in (-1,1):
        for k in range(1,11):
            a=s*(.19+k*.109)
            cord([(.345*sin(t),-.1-.289*cos(t),1.698) for t in (a,a+s*.052)],.002,'gold',4)
    stud(0,-.395,1.75,.066)
    stud(0,-.403,1.75,.053,'black')
    letters((0,-.412,1.75),'S',.108,'gold',True)


def suit():
    tag('Hips')
    for s in (-1,1):
        x=.164*s
        # Brogues, contrasting welt, fitted trouser break.
        for z,h,m in [(.008,.037,'black'),(.044,.014,'brass')]:
            cage((x,-.068,z),[(0,.137,.231),(.003,.149,.246),(h,.148,.246)],m,16,0)
        cage((x,-.066,0),[(.046,.151,.25),(.087,.156,.25),(.128,.145,.219),
              (.158,.127,.135,0,.065),(.214,.121,.113,0,.071)],'leather',14)

        cage((x,0,0),[(.142,.127,.124),(.157,.141,.15),(.206,.146,.155),
            (.213,.125,.129,0,-.013),(.25,.143,.151),(.406,.128,.145,0,-.029),
            (.479,.154,.172,0,-.02),(.584,.158,.171),(.764,.182,.194,-.02*s)],'trouser',14)
    cage((0,0,0),[(.55,.18,.165),(.617,.31,.215),(.697,.354,.266),(.904,.31,.253)],'trouser',18)
    tag('Chest',(0,0,.78))
    profile=[(.702,.281,.244,-.022),(.735,.348,.292,-.028),(.79,.361,.311,-.03),
             (.894,.36,.32,-.035),(.99,.341,.302,-.026),(1.095,.346,.266,-.008),
             (1.222,.405,.237,0),(1.306,.407,.201,0),(1.355,.327,.16,0),
             (1.385,.192,.13,0)]
    loft([[(rx*sin(a),y-ry*cos(a),z) for a in angles(28)] for z,rx,ry,y in profile],'twill',1)

    def skin(x,z,back=False):
        for (z0,a,b,c),(z1,d,e,f) in zip(profile,profile[1:]):
            if z<=z1: break
        t=(z-z0)/(z1-z0)
        rx,ry,y=[p+(q-p)*t for p,q in [(a,d),(b,e),(c,f)]]
        return y+(1 if back else -1)*ry*sqrt(max(.001,1-(x/rx)**2))

    def patch(edges,m,depth):
        rows=[]
        for z,left,right in edges:
            rows.append([(x,skin(x,z)-depth+.012*k,z) for k in (0,1)
                        for i in (range(9) if not k else reversed(range(9)))
                        for x in [left+(right-left)*i/8]])
        loft(rows,m)
    patch([(1.005,-.014,.014),(1.088,-.076,.076),(1.222,-.178,.178),
           (1.314,-.199,.199),(1.35,-.161,.161)],'shirt',.012)
    for s in (-1,1):
        edge=[(1.0,.008,.022),(1.09,.064,.125),(1.222,.148,.266),
              (1.256,.169,.247),(1.269,.174,.275),(1.32,.186,.234),(1.349,.17,.192)]
        patch([(z,s*a,s*b) for z,a,b in edge],'satin',.022)
        cord([(s*x,skin(x,z)-.024,z) for z,x,_ in edge],.004,'brass')
        patch([(1.19,.108*s,.114*s),(1.261,.038*s,.174*s),
               (1.325,.071*s,.187*s),(1.347,.13*s,.163*s)],'pearl',.036)
        # Bow loops pinch in the centre and flare at the folded outer edge.
        loft([[(s*x,-.29+ry*cos(a)+.045*x,z+rz*sin(a)) for a in angles(12)]
              for x,ry,rz,z in [(.009,.021,.021,1.254),(.046,.029,.035,1.253),
                (.112,.039,.079,1.259),(.146,.032,.073,1.268),(.151,.009,.05,1.27)]],'silk',1)
        cord([(s*.029,-.316,1.256),(s*.066,-.318,1.265),(s*.118,-.323,1.289)],.003,'wine')
        for z,m in [(.954,'black'),(.966,'satin')]:
            cord([(s*x,skin(x,z+.1*x)-.012,z+.1*x) for x in [.167,.197,.23,.26,.285]],.009,m,6)
    cage((0,-.307,1.252),[(-.043,.032,.026),(0,.045,.045),(.042,.032,.024)],'wine',10)
    cord([(0,skin(0,z)-.004,z) for z,_,_,_ in profile[:5]],.004,'brass')
    for z in [.777,.853,.929,.99]:
        stud(0,skin(0,z)-.013,z,.017)
    for z in [1.098,1.162]:
        stud(0,skin(0,z)-.017,z,.009,'black')
    # Alternating interlocked links sag from the third button to the welt.
    for i in range(18):
        t=i/17
        x=.018+.229*t
        z=.93+.062*t-.088*sin(pi*t)
        slope=.062-.088*pi*cos(pi*t)
        a=Vector((.229,0,slope)).normalized()
        b=Vector((-a.z,0,a.x))
        if i%2: b=(.42*b+Vector((0,.91,0)))
        points=[]
        for j in range(11):
            angle=tau*j/10
            p=Vector((x,0,z))+a*.014*cos(angle)+b*.009*sin(angle)
            p.y+=skin(p.x,p.z)-.024
            points.append(p)
        cord(points,.003,'gold',4)
    # Back cinch, buckle and centre seam.
    cord([(0,skin(0,z,True)+.002,z) for z,_,_,_ in profile],.004,'black')
    for z in [.884,.902,.92]:
        cord([(x,skin(x,z,True),z) for x in [i*.03 for i in range(-10,11)]],.013,'satin',6)
    box((0,.299,.901),(.086,.021,.073),'gold',.007)
    box((0,.312,.901),(.064,.012,.05),'satin',.004)


def sleeve(s,side):
    x=.402*s
    # Shape cloth at each cross section. Bias creases travel partway around
    # the sleeve, tapering into the side seam rather than forming stacked rolls.
    def cloth(profile,folds,phase):
        rows=[]
        for z,r in profile:
            ring=[]
            for a in angles(22):
                u=a+phase
                r1=r+.002*sin(5*u+z*13)+.002*cos(9*u-z*8)
                for center,tilt,depth,direction in folds:
                    f=(z-center-tilt*cos(u-direction))/.017
                    r1+=1.17*depth*(.5+.5*cos(u-direction))*(.56*exp(-(f-1)**2)-exp(-f*f))
                ring.append((x+r1*cos(a),r1*1.04*sin(a),z))
            rows.append(ring)
        loft(rows,'shirt')
        cord([tuple(Vector(row[6])+Vector((0,.001,0))) for row in rows],.0024,'seam')
    tag('UpperArm'+side,(x,0,1.274))
    profile=[(.775,.022),(.792,.061),(.82,.09),(.861,.105)]
    profile += [(.87+i*.012,.109+.015*sin(i*.158)) for i in range(17)]
    profile += [(1.076,.111),(1.102,.111),(1.119,.116)]
    profile += [(1.129+i*.012,.122+.022*sin(i*.128)) for i in range(15)]
    profile += [(1.321,.132),(1.352,.109),(1.371,.077),(1.382,.039),(1.384,.009)]
    cloth(profile,[(.895,.049,.015,1),(.98,.06,.02,-1.7),(1.023,-.023,.014,.4),
                   (1.141,.053,.017,-1),(1.193,-.061,.012,2.1)],.3*s)
    def band(z,h,r,mat):
        cage((x,0,z),[(0,r-.009,r-.004),(.003,r,r+.005),(h-.003,r,r+.005),
             (h,r-.009,r-.004)],mat,24,0)
    band(1.05,.081,.129,'satin')
    for z in [1.052,1.118]: band(z,.01,.131,'gold')
    band(1.081,.018,.13,'silk')
    stud(x,-.139,1.09,.025)
    stud(x,-.15,1.09,.014,'wine')
    tag('ForeArm'+side,(x,0,.844))
    profile=[(.437,.056),(.488,.072)]
    profile += [(.492+i*.011,.079+.031*sin(.086*i+.145)) for i in range(31)]
    profile += [(.845,.087),(.878,.067),(.898,.042),(.903,.019)]
    cloth(profile,[(.512,.021,.017,-1.6),(.57,-.042,.016,2),
                   (.678,.072,.014,-1.3),(.782,-.045,.017,.35)],.67*s)
    band(.414,.106,.088,'satin')
    for z in [.417,.509]: band(z,.009,.09,'brass')
    band(.405,.016,.079,'pearl')
    stud(x,-.096,.465,.023)
    stud(x,-.104,.465,.012,'black')


def hand(s,side,point=False):
    """Three enamel fingers, exposed hinge pins and a sprung thumb.
    Work in wrist coordinates (inward, reach, pad depth), in millimetres.
    The two casts have different preset bends, each remains one rigid node.
    """
    x=.402*s
    # The pointing cast is a separate rigid node, swapped in for the diversion.
    tag(('Point' if point else 'Hand')+side,(x,0,.414))
    def p(i,d,h):
        return (x-s*i*.001,h*.001,.414-d*.001)

    def casting(profile,a,b,material,bevel,back=False):
        # A die-cut outline with radiused edges. Back plates extrude in
        # depth, phalanx side profiles along the hinge axis.
        n=len(profile)
        v=[p(u,w,k) if back else p(k,u,w) for k in (a,b) for u,w in profile]
        faces=[tuple(range(n)),tuple(range(n,n*2))]
        faces.extend((j,(j+1)%n,(j+1)%n+n,j+n) for j in range(n))
        ob=mesh(v,faces,material,bevel*.001)
        if bevel<=6:
            ob.modifiers[-1].segments=1
        return ob

    def pin(i,d,h,r=23,w=31):
        rod(p(i-w,d,h),p(i+w,d,h),r*.001,'joint',12,0)
        for k in (-1,1):
            rod(p(i+k*w,d,h),p(i+k*(w+2),d,h),r*.00066,'brass',8,0)
            rod(p(i+k*(w+2),d,h),p(i+k*(w+3),d,h),r*.00034,'black',6,0)

    # Recessed wrist swivel and one wraparound palm with a rubber parting line.
    rod(p(0,-26,0),p(0,49,0),.054,'joint',16,.003)
    rod(p(0,16,0),p(0,25,0),.058,'brass',16,.001)
    palm=[(-58,24),(53,24),(87,55),(99,111),(86,139),
          (-76,139),(-99,119),(-96,65)]
    casting(palm,-41,42,'joint',15,True)
    casting(palm,-54,-6,'botPaint',13,True)
    casting(palm,3,44,'botTrim',13,True)
    # The spade badge faces the player when the hand turns palm down.
    plate=[(-33,38),(33,38),(49,58),(43,110),(26,123),
           (-26,123),(-43,110),(-49,58)]
    casting(plate,-59,-50,'botTrim',4,True)
    spade=[(0,50),(24,75),(26,84),(20,92),(12,93),(4,88),
           (7,99),(13,105),(-13,105),(-7,99),(-4,88),(-12,93),
           (-20,92),(-26,84),(-24,75)]
    casting(spade,-62,-58,'gold',1,True)
    for k in (-1,1):
        for d in (65,106):
            rod(p(k*66,d,-52),p(k*66,d,-57),.008,'brass',8,0)
            rod(p(k*66,d,-57),p(k*66,d,-58),.004,'joint',6,0)

    # Two radiused shells per digit, with a clear black gap at each axle.
    # End points describe the centre of the contact shoe, on its outer face.
    def finger(i,d0,d1,h1,d2,h2,width):
        pin(i,d0,0,24,width+2)
        pin(i,d1,h1,22,width+1)
        def link(da,ha,db,hb,a,b,material):
            dy,dz=db-da,hb-ha
            size=sqrt(dy*dy+dz*dz)
            dy,dz=dy/size,dz/size
            outline=[(a,-19),(a+7,-25),(size-b-6,-25),(size-b,-17),
                     (size-b,17),(size-b-5,21),(a+5,21),(a,16)]
            casting([(da+dy*u-dz*v,ha+dz*u+dy*v) for u,v in outline],
                    i-width,i+width,material,6)
        link(d0,0,d1,h1,14,13,'botPaint')
        if d2<d1:
            # Folded into the palm: a plain second link turned back toward the wrist.
            link(d1,h1,d2,h2,13,4,'botPaint')
            return
        # Rounded impact-resistant nose and a separate flat rubber sole.
        nose=[(d1+13,h1-12),(d1+23,h1-17),(d2+10,h2-45),
              (d2+19,h2-32),(d2+18,h2-12),(d2+10,h2-6),
              (d2-15,h2-6),(d1+10,h1+15)]
        casting(nose,i-width+1,i+width-1,'botPaint',7)
        casting([(d2-17,h2-10),(d2+18,h2-10),(d2+15,h2),(d2-16,h2)],
                i-width+3,i+width-3,'joint',3)
    if point:
        # Index straight out, the other two folded into the palm.
        finger(63,143,214,-4,288,-6,28)
        finger(-4,145,172,52,132,84,28)
        finger(-70,138,166,48,128,78,26)
    elif s<0:
        finger(63,143,205,13,246,96,28)
        finger(-4,145,204,10,242,76,28)
        finger(-70,138,192,9,227,64,26)
    else:
        finger(63,143,218,-7,273,39,28)
        finger(-4,145,225,-9,282,37,28)
        finger(-70,138,206,-6,254,51,26)

    # Offset thumb linkage. Its replaceable inner jaw bears on the rim.
    pin(95,99,23,29,25)
    end=251 if s<0 else 216
    depth=109 if s<0 else 65
    if point:
        end,depth=200,112
    casting([(95,7),(113,3),(181,31),(182,63),(157,72),(96,43)],
            103,145,'botTrim',9)
    pin(126,182,51,24,23)
    casting([(191,37),(206,40),(end+12,depth-43),(end+21,depth-29),
             (end+20,depth-6),(end+10,depth),(end-13,depth-2),
             (188,66)],119,156,'botPaint',7)
    casting([(end-15,depth-25),(end+18,depth-25),(end+17,depth+1),
             (end-11,depth+1)],112,123,'joint',3)


def pointer():
    hand(1,'R',point=True)


def dealer():
    suit()
    face()
    for s,side in [(-1,'L'),(1,'R')]:
        sleeve(s,side)
        hand(s,side)

