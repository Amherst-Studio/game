#!/usr/bin/env python3
"""Restore eight locally licensed Store textures, without demo scenes, shaders or scripts.

Download the four free packs in Package Manager > My Assets. With Unity closed,
run python3 scripts/restore-store22.py [--cache PATH] from the game checkout.
Use only with a licensed account. Raw files stay out of source control.
"""
import argparse
import hashlib
import json
from pathlib import Path
import tarfile
import tempfile
import shutil

def sha(path):
    h=hashlib.sha256()
    with path.open('rb') as src:
        for block in iter(lambda:src.read(1024*1024), b''):
            h.update(block)
    return h.hexdigest()

def restore(cache, dest, manifest):
    if dest.is_symlink():
        raise SystemExit(f"Unexpected link {dest}")
    missing={}
    for name,(package, member, guid, digest) in manifest.items():
        if Path(name).name!=name or Path(name).suffix not in {'.tif','.png','.exr'}:
            raise SystemExit(f"Unexpected texture {name}")
        target=dest/name
        if target.exists():
            if target.is_symlink() or sha(target)!=digest:
                raise SystemExit(f"Existing file differs, keeping {target}")
            continue
        missing.setdefault(package,{})[guid+'/asset']=(name,member,digest)
    if not missing:
        print(f"Verified {len(manifest)} local textures")
        return
    with tempfile.TemporaryDirectory() as tmp:
        for package, required in missing.items():
            matches=list(cache.rglob(package+'.unitypackage'))
            if len(matches)!=1:
                raise SystemExit(f"Expected one {package} in {cache}, found {len(matches)}")
            with tarfile.open(matches[0],'r:gz') as archive:
                for info in archive:
                    if info.name not in required:continue
                    name,path,digest=required.pop(info.name)
                    if not info.isfile() or info.size>128*1024*1024:
                        raise SystemExit(f"Invalid asset {path}")
                    temp=Path(tmp)/name
                    with temp.open('xb') as out:
                        shutil.copyfileobj(archive.extractfile(info),out)
                    if sha(temp)!=digest:
                        raise SystemExit(f"Package version differs for {path}")
                    if not required:break
                if required:raise SystemExit(f"Missing files in {package}: {list(required)}")
        dest.mkdir(exist_ok=True,parents=True)
        for f in Path(tmp).iterdir():
            with (dest/f.name).open('xb') as dst, f.open('rb') as src:
                shutil.copyfileobj(src,dst)
            print(f"Restored {f.name}")

if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--cache',type=Path,default=Path.home()/'Library/Unity/Asset Store-5.x')
    args=cli.parse_args()
    here=Path(__file__).resolve().parent
    restore(args.cache,here.parent/'Assets/Resources/Store22',json.loads((here/'store22.json').read_text()))
