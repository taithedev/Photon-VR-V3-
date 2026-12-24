#!/usr/bin/env python3
"""Build a Unity Assets-importable package from the tracked UPM sources."""
import argparse
import gzip
import io
import json
import re
import tarfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DEST = "Assets/PhotonVRV3"
ROOT_GUID = "f309619cf96d4f36b93e8ba9b7582f67"

def build(output):
    from verify_branding import verify_branding
    verify_branding()
    assets = {}
    root_meta = (
        "fileFormatVersion: 2\nguid: " + ROOT_GUID +
        "\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n"
        "  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    ).encode()
    assets[DEST] = (root_meta, None)
    paths = [ROOT / "Runtime.meta", ROOT / "Editor.meta",
             ROOT / "README.md.meta", ROOT / "SETUP.md.meta"]
    for directory in ("Runtime", "Editor"):
        paths.extend((ROOT / directory).rglob("*.meta"))
    for meta in sorted(paths):
        target = meta.with_suffix("")
        path = DEST + "/" + target.relative_to(ROOT).as_posix()
        metadata = meta.read_bytes()
        if not target.exists():
            raise ValueError(f"Missing asset: {target}")
        assets[path] = (metadata, target.read_bytes() if target.is_file() else None)
    for directory in ("Runtime", "Editor"):
        for path in (ROOT / directory).rglob("*"):
            if not path.name.endswith(".meta") and not Path(str(path) + ".meta").is_file():
                raise ValueError(f"Missing metadata: {path}")
    seen = set()
    output.parent.mkdir(parents=True, exist_ok=True)
    with output.open("wb") as raw, gzip.GzipFile(fileobj=raw, mode="wb", mtime=0, filename="") as compressed, tarfile.open(fileobj=compressed, mode="w") as archive:
        def add(name, value):
            item = tarfile.TarInfo(name)
            item.size = len(value)
            item.mode = 0o644
            archive.addfile(item, io.BytesIO(value))
        for path, (meta, body) in sorted(assets.items()):
            guid = re.search(rb"^guid:\s*([a-f0-9]{32})\s*$", meta, re.M)
            if not guid or guid[1] in seen:
                raise ValueError(f"Missing or duplicate GUID: {path}")
            seen.add(guid[1])
            prefix = guid[1].decode()
            folder = tarfile.TarInfo(prefix)
            folder.type = tarfile.DIRTYPE
            folder.mode = 0o755
            archive.addfile(folder)
            add(prefix + "/pathname", path.encode())
            add(prefix + "/asset.meta", meta)
            if body is not None:
                add(prefix + "/asset", body)
    with tarfile.open(output, "r:gz") as archive:
        names = set(archive.getnames())
        for path, (meta, body) in assets.items():
            guid = re.search(rb"^guid:\s*([a-f0-9]{32})\s*$", meta, re.M)[1].decode()
            assert archive.extractfile(guid + "/pathname").read() == path.encode()
            assert archive.extractfile(guid + "/asset.meta").read() == meta
            if body is not None:
                assert archive.extractfile(guid + "/asset").read() == body
            else:
                assert guid + "/asset" not in names
    print(f"Verified {len(assets)} assets: {output} ({output.stat().st_size} bytes)")

if __name__ == "__main__":
    version = json.loads((ROOT / "package.json").read_text())["version"]
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=Path, default=ROOT / "dist" / f"Photon-VR-V3-{version}.unitypackage")
    build(parser.parse_args().output)
