"""Bound the entire blended animation, using the shipped pivot-relative geometry."""
import gzip
import struct
from pathlib import Path
import math
import re

root = Path(__file__).resolve().parents[1]
def meshes(asset):
    with gzip.open(root/'assets'/f'{asset}_mesh.bin.gz') as stream:
        def integer():
            return struct.unpack('<I',stream.read(4))[0]
        assert stream.read(4)==b'BMV1'
        for _ in range(integer()):
            name=stream.read(integer()).decode()
            count,indices=integer(),integer()
            yield name,[v[:3] for v in struct.iter_unpack('<8f',stream.read(count*32))]
            stream.read(4*indices)

dealer=dict(meshes('dealer'))
room=dict(meshes('room'))
rack=max(x for x,y,z in room['Table'] if x<-.5 and y>.8401 and .28<z<.55)
print('Rack inner edge',rack)
assert abs(rack+.83)<.001
for name,verts in dealer.items():
    length={'UpperArm':.43,'ForeArm':.43,'Hand':.30}.get(name[:-1])
    if not length: continue
    # Segment scales only its longitudinal axis. Between endpoints, X cannot
    # be less than the smaller endpoint minus the radial distance. Beyond an
    # endpoint include the axial overhang times the maximum endpoint X span.
    left=name.endswith('L')
    shoulder=(-.402,-.402) if left else (.402,.402)
    elbow=(-.60,0) if left else (0,.8)
    wrist=(-.60,.55) if left else (-.66,1.0)
    tip=(-.60,1.55)
    start,end={'UpperArm':(shoulder,elbow),'ForeArm':(elbow,wrist),'Hand':(wrist,tip)}[name[:-1]]
    def lower(t):
        if name.startswith('Hand'):
            return wrist[0]-.55*max(0,-t,t-1)
        return min((1-t)*a+t*b for a in start for b in end)
    margin=min(lower(-y/length)-math.hypot(x,z)-rack for x,y,z in verts)
    if name=='HandR':
        front=min(z for x,y,z in room['Table'] if x<-.8 and y>.8401 and .28<z<.55)
        guard=max(.075+math.hypot(x,z)+.55*max(0,y/length,-1-y/length) for x,y,z in verts)
        print('Far deal front clearance',round(1000*(front-guard),2),'mm')
        assert guard<front
    print(name,round(margin*1000,2),'mm')
    assert margin>0
# Read the runtime mount rather than testing another copy of the offsets.
scene=(root/'src/SceneSet.cs').read_text(encoding='utf8')
def vector(field):
    values=re.search(r"\b"+field+r" = new Vector3\(([^)]+)\)",scene)[1]
    return tuple(float(x.strip().replace(" + chipSlide","").rstrip("f")) for x in values.split(","))
cx,cy,depth=vector("Grip")
wx,wy,wz=vector("gripWrist")
travel=float(re.search(r"MoveTowards\(chipSlide, ([.0-9]+)f",scene)[1])
assert "token.SetParent(hand[0], false)" in scene
hand=dealer["HandL"]
chip=room["Chip4"]
# The quarter-turn maps hand coordinates (x,y,z) to room (x,-z,y).
# Check the flat pressure shoe against the face and the opposing jaw
# against the outer inlay, using the physical edges of the baked chip.
face=depth-max(y for x,y,z in chip if .05<math.hypot(x,z)<.0575)
rim=cx+max(x for x,y,z in chip)
shoe=[(x,y,z) for x,y,z in hand if .035<x<.095 and math.hypot(x-cx,y-cy)<.05]
jaw=[x for x,y,z in hand if x>.10 and abs(y-cy)<.018 and face<z<depth]
gap=face-max(z for x,y,z in shoe)
edge=min(jaw)-rim
print("Shoe and jaw gaps (mm)",round(1000*gap,2),round(1000*edge,2))
assert abs(gap)<.001 and abs(edge)<.0015
contact=[(x,y) for x,y,z in shoe if abs(z-face)<.001]
assert max(x for x,y in contact)-min(x for x,y in contact)>.03
assert max(z for x,y,z in hand if math.hypot(x-cx,y-cy)<.056)<face+.001
assert min(wy-z for x,y,z in hand)>.84
assert .84<=min(wy-depth+y for x,y,z in chip)<.842
assert min(wx-travel+cx+x for x,y,z in chip)>rack
