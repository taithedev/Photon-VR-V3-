#!/usr/bin/env python3
import hashlib, struct, zlib, re
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def validate_png(p, expected_size):
    b=p.read_bytes()
    assert b[:8]==b"\x89PNG\r\n\x1a\n",p
    loc=8;idat=[];end=False
    while loc<len(b):
        size=struct.unpack(">I",b[loc:loc+4])[0];kind=b[loc+4:loc+8];data=b[loc+8:loc+8+size];crc=struct.unpack(">I",b[loc+8+size:loc+12+size])[0]
        assert zlib.crc32(kind+data)&0xffffffff==crc,p
        if kind==b"IHDR":assert struct.unpack(">II",data[:8])==expected_size,p
        if kind==b"IDAT":idat.append(data)
        if kind==b"IEND":end=True;break
        loc+=size+12
    assert end and idat and zlib.decompress(b"".join(idat)),p
    return hashlib.sha256(b).hexdigest()
def verify_branding():
    files=sorted((ROOT/"Editor/Branding").glob("*.png"))
    assert len(files)==21,len(files)
    seen=set()
    for p in files:
        digest=validate_png(p,(96,96));assert digest not in seen,p;seen.add(digest)
        meta=Path(str(p)+".meta").read_text()
        guid=re.search(r"^guid: ([a-f0-9]{32})$",meta,re.M).group(1)
        if p.stem!="Logo":
            script=ROOT/"Runtime"/(p.stem+".cs.meta")
            assert f"icon: {{fileID: 2800000, guid: {guid}, type: 3}}" in script.read_text(),script
    validate_png(ROOT/"Tools~/Branding/preview.png",(1040,850))
    folder=(ROOT/"Editor/Branding.meta").read_text()
    guid=re.search(r"^guid: ([a-f0-9]{32})$",folder,re.M).group(1)
    assert guid in (ROOT/"Editor/PhotonVRBranding.cs").read_text()
    names=[]
    for script in (ROOT/"Editor").glob("*.cs"):
        names.extend(re.findall(r"\[CustomEditor\(typeof\((\w+)\)\)",script.read_text()))
    assert len(names)==len(set(names)),names
    assert set(p.stem for p in files if p.stem!="Logo")==set(names),(names,files)
    print(f"Verified {len(files)} unique PNGs, 20 icon GUID bindings, 20 custom inspectors, preview and branding folder.")
if __name__=="__main__":verify_branding()
