import bpy

def pigment(light,dark,scale=18,**options):
    def linear(rgb):
        return tuple(((v/255+.055)/1.055)**2.4 for v in bytes.fromhex(rgb))
    return dict(c=linear(light),c2=linear(dark),scale=scale,**options)

PAL={
    "shirt":pigment("fff2d6","d9c5ad",145),
    "pearl":pigment("fff9e8","e4d7ba",92),
    "seam":pigment("d3b694","bc9f86",90),
    "glove":pigment("ece2c1","c1aa91",105),
    "botPaint":pigment("ffdf91","cc863c",85,wear=True),
    "botTrim":pigment("238579","0a473f",65,wear=True),
    "joint":pigment("393440","12121b",105),
    "twill":pigment("49334c","281d39",96),
    "trouser":pigment("32283a","1d192b",114),
    "leather":pigment("32232b","15121b",75),
    "brass":pigment("e7b655","824d21",78),
    "silk":pigment("ff3930","a90624",65),
    "satin":pigment("9d193a","540c25",99),
    "midnight":pigment("211629","100b17",72),
    "lime":pigment("f6ff90","c0fd43",12),
    "iris":pigment("80da55","1b9f4f",38),
    "spark":pigment("ffffff","ffffed"),
    "enamel":pigment("fffce0","fff0bb",60),
    "visor":pigment("159668","06614d",68),
    "jade":pigment("66db90","2f966c",66),
    "stone":pigment("777365","333b43",3,grime=True,streak=True),
    "tile":pigment("494f52","25202b",5,grime=True),
    "wood":pigment("a26239","51292a",wood=True),
    "oak":pigment("67362b","311620",wood=True),
    "carton":pigment("c8965c","815333"),
    "iron":pigment("665758","282837",12),
    "rust":pigment("b8592b","463034",8),
    "black":pigment("231b26","090810"),
    "ink":pigment("090511","020105"),
    "gold":pigment("ffdf80","ae5f28",26),
    "ivory":pigment("fffbdf","e7c696"),
    "wine":pigment("98273a","461125"),
    "red":pigment("fb4841","aa122c"),
    "blue":pigment("4ebdff","2b4576"),
    "felt":pigment("328864","0b4538",42),
    "glass":pigment("1e6046","092726"),
    "cap":pigment("24aa79","044338",9),
    "suit":pigment("433043","1b1229",38),
    "linen":pigment("e6d9bb","938784",35),
    "sage":pigment("c1b895","75625f",42),
    "eyes":pigment("ebffcd","95ffaf"),
    "tape":pigment("ffac1c","17101a",stripes=4,dir="DIAGONAL",thr=.52)
}

def batch(parts):
    groups={}
    for o in parts:
        groups.setdefault((o["node"],o["mat"]),[]).append(o)
    bpy.ops.object.select_all(action="DESELECT")
    result=[]
    for group in groups.values():
        for o in group:
            o.select_set(True)
        active=group[0]
        bpy.context.view_layer.objects.active=active
        if len(group)>1:
            bpy.ops.object.join()
        active.select_set(False)
        result.append(active)
    print("Baking",len(result),"surfaces",flush=True)
    return result
