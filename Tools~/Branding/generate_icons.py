#!/usr/bin/env python3
"""Original vector artwork for the community Photon VR V3 package.
Requires Inkscape and Pillow to export PNGs and a preview contact sheet.
No third-party logos or artwork are embedded.
"""
from pathlib import Path
import subprocess, uuid, tempfile, re
from PIL import Image, ImageDraw, ImageFont
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/"Editor/Branding"
NS=uuid.UUID("53ef9e4c-9e03-42cc-80f3-8e647468c3bb")
def guid(name):return uuid.uuid5(NS,name).hex
# Rounded geometric strokes remain readable in the Project window at 16–32px.
ICONS={
"Logo":("#3c91ff",'<path d="M24 48V17h18c11 0 16 6 16 14s-6 14-16 14H31"/><path d="M33 49l9 14 18-29"/><circle cx="24" cy="17" r="2" fill="white"/>'),
"NetworkSession":("#4f9cff",'<path d="M40 16v15m-22 17 22-17 23 17"/><circle cx="40" cy="14" r="8"/><circle cx="17" cy="52" r="8"/><circle cx="63" cy="52" r="8"/>'),
"SessionController":("#538dff",'<rect x="16" y="19" width="48" height="42" rx="8"/><path d="M26 30h28m-28 10h18m-18 10h24"/><circle cx="56" cy="50" r="2" fill="white"/>'),
"VRPlayer":("#6ac5ff",'<path d="M26 31c0-8 6-15 14-15s14 7 14 15v4H26z"/><path d="M29 35v5c0 7 5 13 11 13s11-6 11-13v-5M20 65c3-8 10-12 20-12s17 4 20 12"/><path d="M33 28h14"/>'),
"LocalVRRig":("#43d9c9",'<rect x="20" y="18" width="40" height="23" rx="9"/><path d="M40 41v11m-19 0h38"/><rect x="14" y="50" width="12" height="17" rx="4"/><rect x="54" y="50" width="12" height="17" rx="4"/>'),
"AvatarIdentity":("#60cff5",'<rect x="14" y="19" width="52" height="44" rx="7"/><circle cx="29" cy="34" r="7"/><path d="M19 52c2-7 7-11 10-11s8 4 10 11m6-20h13m-13 10h13m-13 10h9"/>'),
"AvatarNameBillboard":("#60b2f7",'<rect x="15" y="21" width="50" height="20" rx="5"/><path d="M24 31h32m-16 10v23m-12-10h24"/><circle cx="40" cy="56" r="10"/>'),
"PlayerAppearance":("#a78bfa",'<path d="M40 16c-15 0-25 10-25 24s12 24 25 24c6 0 9-4 6-8-3-5 1-9 6-8 7 1 12-4 12-10C64 24 53 16 40 16z"/><circle cx="27" cy="29" r="3" fill="white"/><circle cx="43" cy="25" r="3" fill="white"/><circle cx="53" cy="36" r="3" fill="white"/><circle cx="25" cy="45" r="3" fill="white"/>'),
"Wardrobe":("#cf9bff",'<path d="M31 22l-15 9 9 14 8-5v25h14V40l8 5 9-14-15-9c-2 5-5 7-9 7s-7-2-9-7z"/>'),
"WardrobeStation":("#c5a0ff",'<rect x="18" y="17" width="44" height="47" rx="5"/><path d="M40 18v46m-10-24v8m20-8v8m-26-21h5m22 0h5"/>'),
"HandTag":("#45e1ad",'<path d="M24 45V30c0-4 6-4 6 0v12-22c0-4 7-4 7 0v22-25c0-4 7-4 7 0v25-18c0-4 7-4 7 0v20-8c0-4 7-4 7 0v13c0 9-5 15-13 15H34c-7 0-15-9-19-17-3-5 3-9 9-2z"/>'),
"HandButton":("#5ce7a9",'<rect x="15" y="39" width="50" height="24" rx="7"/><path d="M24 39V26h32v13m-16-22v-6m-17 8-5-5m39 5 5-5"/><path d="M24 49h32"/>'),
"NetworkTrigger":("#ffba66",'<path d="M44 10 17 44h20l-1 26 27-36H43z"/>'),
"NetworkTriggerVisual":("#ffca7d",'<path d="M40 14c-10 0-18 8-18 18 0 8 6 12 10 18h16c4-6 10-10 10-18 0-10-8-18-18-18zM32 58h16m-13 7h10m-25-40-7-3m54 0-7 3"/>'),
"EasyNetwork":("#47c5fa",'<path d="m40 13 25 14v29L40 70 15 56V27zM15 27l25 15 25-15M40 42v28m-12-49 25 15"/>'),
"RoomQueueProfile":("#639aff",'<rect x="15" y="17" width="50" height="13" rx="4"/><rect x="15" y="35" width="50" height="13" rx="4"/><rect x="15" y="53" width="50" height="13" rx="4"/><path d="M24 23h10m-10 18h17m-17 18h24"/>'),
"OSConsole":("#78ddf5",'<rect x="12" y="17" width="56" height="46" rx="7"/><path d="m22 31 11 10-11 10m17 0h17"/>'),
"OSTerminal":("#79e0dc",'<rect x="14" y="17" width="52" height="36" rx="5"/><path d="m23 28 8 7-8 7m13 0h16m-17 11v11m-14 0h38"/>'),
"GlobalTitleState":("#48c3f1",'<circle cx="40" cy="40" r="26"/><path d="M14 40h52M40 14c-17 14-17 38 0 52m0-52c17 14 17 38 0 52m-19-39h38m-38 25h38"/>'),
"DemoRigDriver":("#72e7c9",'<path d="M19 27h42v35H19zM28 17h24v10m-25 12h7v10h-7m19-10h7v10h-7m-13 7h14"/>'),
"PlayFabLogin":("#62e8ad",'<rect x="17" y="31" width="46" height="32" rx="6"/><path d="M28 31v-7a12 12 0 0 1 24 0v7m-12 13v11"/><circle cx="40" cy="42" r="3" fill="white"/>'),
"RuntimeDeveloperPanel":("#8db5ff",'<rect x="12" y="17" width="56" height="47" rx="6"/><path d="M12 29h56m-35 0v35m-13-14h5m17-10h17m-17 10h12m-12 9h17"/>'),
"DemoRoomPanel":("#73c6ff",'<rect x="14" y="17" width="52" height="46" rx="7"/><path d="M14 29h52m-42 11h21m-21 12h33"/><circle cx="23" cy="23" r="2" fill="white"/>'),
}
def svg(name,color,glyph):
    stamp='' if name=="Logo" else '<rect x="64" y="64" width="26" height="26" rx="8" fill="#0c172c" stroke="#b4dcff" stroke-width="2"/><path d="M70 82V70h6c4 0 6 2 6 5s-2 5-6 5h-3l3 4 7-10" fill="none" stroke="#ffffff" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"/>'
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="96" height="96" viewBox="0 0 96 96">
    <defs><linearGradient id="bg" x1="0" y1="0" x2="1" y2="1"><stop stop-color="#233653"/><stop offset="1" stop-color="#10182a"/></linearGradient></defs>
    <rect x="4" y="4" width="88" height="88" rx="21" fill="url(#bg)" stroke="{color}" stroke-width="3"/>
    <path d="M22 11h51" stroke="{color}" stroke-opacity=".75" stroke-width="2" stroke-linecap="round"/>
    <g transform="translate(8 6)" stroke="{color}" stroke-width="4.8" stroke-linecap="round" stroke-linejoin="round" fill="none">{glyph}</g>{stamp}</svg>'''
def meta_texture(name):
    return f"""fileFormatVersion: 2
guid: {guid(name)}
TextureImporter:
  serializedVersion: 12
  mipmaps:
    enableMipMap: 0
  isReadable: 0
  textureType: 0
  alphaIsTransparency: 1
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    wrapU: 1
    wrapV: 1
    wrapW: 1
  maxTextureSize: 256
  textureCompression: 0
  nPOTScale: 0
  sRGBTexture: 1
  userData:
  assetBundleName:
  assetBundleVariant:
"""
def main():
    OUT.mkdir(exist_ok=True)
    if not (ROOT/"Editor/Branding.meta").exists():
        (ROOT/"Editor/Branding.meta").write_text(f"fileFormatVersion: 2\nguid: {guid('BrandingFolder')}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n")
    with tempfile.TemporaryDirectory() as tmp:
        for name,(color,glyph) in ICONS.items():
            v=Path(tmp)/f"{name}.svg";v.write_text(svg(name,color,glyph))
            png=OUT/f"{name}.png"
            subprocess.run(["inkscape",str(v),"--export-type=png",f"--export-filename={png}","--export-width=96","--export-height=96"],check=True,capture_output=True)
            # Canonical RGBA and no exporter metadata.
            img=Image.open(png).convert("RGBA");img.save(png,optimize=True)
            (OUT/f"{name}.png.meta").write_text(meta_texture(name))
            if name!="Logo":
                script=ROOT/f"Runtime/{name}.cs.meta"
                old=script.read_text()
                icon=f"  icon: {{fileID: 2800000, guid: {guid(name)}, type: 3}}"
                if re.search(r"^  icon:.*$",old,re.M):old=re.sub(r"^  icon:.*$",icon,old,flags=re.M)
                else:old=old.replace("MonoImporter:\n","MonoImporter:\n"+icon+"\n")
                script.write_text(old)
    w,h=1040,850
    canvas=Image.new("RGB",(w,h),"#0e1727");d=ImageDraw.Draw(canvas)
    font=ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",15)
    head=ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",29)
    sub=ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",18)
    d.text((36,25),"PHOTON VR V3 / ICON SYSTEM",font=head,fill="#e8f7ff")
    d.text((36,68),"Original community package artwork • Unity Inspector & Project window",font=sub,fill="#9bb5d7")
    for i,name in enumerate(ICONS):
        x=36+(i%5)*199;y=115+(i//5)*142
        d.rounded_rectangle((x,y,x+187,y+130),radius=13,fill="#17253b",outline="#314567")
        img=Image.open(OUT/f"{name}.png").resize((70,70),Image.Resampling.LANCZOS)
        canvas.paste(img,(x+58,y+12),img)
        d.text((x+93,y+96),name,font=font,anchor="mt",fill="#d9eaff")
    canvas.save(ROOT/"Tools~/Branding/preview.png",optimize=True)
    print(f"Generated {len(ICONS)} original PNG icons and linked {len(ICONS)-1} MonoScript metadata files.")
if __name__=="__main__":main()
