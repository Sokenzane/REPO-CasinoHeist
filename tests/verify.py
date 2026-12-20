"""Verify the shipped files after building, installing and packaging. Python standard library only."""
import gzip
import hashlib
import io
import json
import math
import os
import re
from pathlib import Path
import struct
import zipfile

root = Path(__file__).resolve().parents[1]
profile = Path(os.environ["APPDATA"]) / r"r2modmanPlus-local\REPO\profiles\Taxman Dev"
mod = profile / r"BepInEx\plugins\Sokenzane-CasinoHeist"
manifest = json.loads((root / "manifest.json").read_bytes())
version = manifest["version_number"]
dll = (root / "bin/Release/CasinoHeist.dll").read_bytes()
assert f"<Version>{version}</Version>" in (root/"CasinoHeist.csproj").read_text()
plugin = (root/"src/Plugin.cs").read_text()
assert f'"CasinoHeist", "{version}"' in plugin and f'Casino Heist {version} loaded.' in plugin
assert f"## {version}" in (root/"CHANGELOG.md").read_text(encoding="utf8")
archive = root / f"dist/CasinoHeist-{version}.zip"
expected = {name:(root/name).read_bytes() for name in
            ["manifest.json", "README.md", "CHANGELOG.md", "LICENSE", "icon.png"]}
expected["BepInEx/plugins/CasinoHeist/CasinoHeist.dll"] = dll
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    assert sorted(z.namelist()) == sorted(expected)
    for name, data in expected.items():
        assert z.read(name) == data
        for token in [b"c2pa",b"Content Credentials",b"codex-run",b"Users\\Sokenzane",b"E:\\Projects"]:
            assert token.lower() not in data.lower()
        if name.endswith((".dll",".png",".json")):
            assert (mod / Path(name).name).read_bytes() == data
assert struct.unpack(">2I", expected["icon.png"][16:24]) == (256,256)

before = (profile / "mods.yml.bak-casino").read_bytes()
after = (profile / "mods.yml").read_bytes()
# Other packages can be upgraded independently after the original backup.
# Compare the rest of the profile with only version triples normalized.
def blocks(data):
    return [s.strip() for s in re.split(r"(?m)(?=^- manifestVersion: )", data.decode("utf-8-sig")) if s.strip()]
entries = blocks(after)
ours = [s for s in entries if "  name: Sokenzane-CasinoHeist" in s.splitlines()]
assert len(ours) == 1
def without_version(s):
    return re.sub(r"(?m)^    (major|minor|patch): [0-9]+$", r"    \1: #", s)
assert [without_version(s) for s in entries if s != ours[0]] == [without_version(s) for s in blocks(before)]
entry = ours[0].splitlines()
assert entry[0] == "- manifestVersion: 1"
for line in ["name: Sokenzane-CasinoHeist", "installMode: managed", "enabled: true", "onlineSource: false",
             "authorName: Sokenzane", "displayName: CasinoHeist"]:
    assert "  "+line in entry
for dep in manifest["dependencies"]:
    assert "    - "+dep in entry
for key,number in zip(("major","minor","patch"),version.split(".")):
    assert f"    {key}: {number}" in entry

nodes = set()
total = 0
for key in ["room","dealer"]:
    def blob(part):
        b = (root / f"assets/{key}_{part}.bin.gz").read_bytes()
        assert b in dll
        return gzip.decompress(b)
    atlas = blob("atlas")
    size = 2048 if key == "dealer" else 1024
    assert atlas[:8] == b"BMA1"+struct.pack("<i",size) and len(atlas)==8+3*size**2
    mesh = io.BytesIO(blob("mesh"))
    def integer():
        return struct.unpack("<i",mesh.read(4))[0]
    assert mesh.read(4)==b"BMV1"
    for _ in range(integer()):
        name=mesh.read(integer()).decode()
        assert name not in nodes
        nodes.add(name)
        n,ic=integer(),integer()
        assert 0<n<65536 and ic%3==0
        total+=ic//3
        vertices = list(struct.iter_unpack("<8f",mesh.read(n*32)))
        if key == "dealer":
            # Unity Y is the rest axis. Both ends of each segment must reach
            # their pivots, with a small overlap so the joint can bend.
            lengths = {"UpperArm":.43, "ForeArm":.43, "Hand":.30}
            if name[:-1] in lengths:
                length = lengths[name[:-1]]
                bottom,top = min(v[1] for v in vertices),max(v[1] for v in vertices)
                # Both robot wrists overlap the cuffs. The sliding hand has
                # a bent jaw, while the dealing hand extends to the card.
                if name.startswith("Hand"):
                    reach = .272 if name == "HandL" else .301
                    assert abs(bottom + reach)<.002 and abs(top-.026)<.001, name
                    # Three distinct pressure pads across the knuckle row.
                    for center in (-.070, -.004, .063):
                        x = center if name == "HandL" else -center
                        assert any(abs(v[0]-x)<.027 and v[1]<-.21 and v[2]>.03 for v in vertices), name
                else:
                    assert -length-.09 < bottom < -length+.025 and 0 < top < .14, name
                assert max(abs(v[0]) for v in vertices) < .18, name
            assert all(.97 < sum(x*x for x in v[3:6]) < 1.03 for v in vertices), name
        for v in vertices:
            assert all(math.isfinite(x) for x in v)
            assert all(-.001<=x<=1.001 for x in v[-2:])
        assert all(0<=idx[0]<n for idx in struct.iter_unpack("<i",mesh.read(4*ic)))
    assert not mesh.read()
assert nodes == set(("Room Marquee Ladder Table Stool Spot Glow Bulb Hatch HatchFrame Rug Box Card Back "
                     "Chip0 Chip1 Chip2 Chip3 Chip4 Hips Chest Head UpperArmL UpperArmR "
                     "ForeArmL ForeArmR HandL HandR").split())
assert total<80000
print(f"Verified package, profile, {len(nodes)} meshes and {total} triangles.")
for f in [archive,root/"bin/Release/CasinoHeist.dll",profile/"mods.yml.bak-casino"]:
    print(f.name,hashlib.sha256(f.read_bytes()).hexdigest())
