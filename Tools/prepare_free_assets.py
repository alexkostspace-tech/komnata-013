#!/usr/bin/env python3
"""Download pinned CC0 Poly Haven models and PBR textures for the Unity build."""
import hashlib
import json
import os
from pathlib import Path
from urllib.parse import urlparse
from urllib.request import Request, urlopen

ROOT = Path(__file__).resolve().parents[1]
USER_AGENT = "Komnata013-FreeAssetPipeline/1.0 (Unity Android game build)"
RESOLUTION = "2k"

MODELS = {
    "metal_office_desk": "13ee4406fb7e01400933d6fb6fc0a852faebe799",
    "cassette_player": "05aa0f3714214b4fdedf6c01b0ecdaad262a30ab",
    "caged_hanging_light": "3b600bb173b5c3711e15e83775d6aa63f6ea93e7",
    "metal_stool_01": "9438c0ee7ccb347d32a6b1fc5acaf27443d6c137",
    "worn_metal_rack": "5bed308294006c2efe5bb02212e72fb8c4192628",
    "power_box_01": "4df156d1369da9a74510ad2ff012212cea3d4cfa",
}

TEXTURES = {
    "concrete_floor_02": "b047f5c1c115638de280913cdfb646c35048e503",
    "yellow_plaster": "7415835df3c77a9a0ead6b0684e62641fcc7039e",
}


def request_bytes(url):
    req = Request(url, headers={"User-Agent": USER_AGENT})
    with urlopen(req, timeout=90) as response:
        return response.read()


def request_json(url):
    return json.loads(request_bytes(url).decode("utf-8"))


def save_verified(file_info, destination):
    url = file_info["url"]
    expected_md5 = file_info.get("md5")
    destination = Path(destination)
    destination.parent.mkdir(parents=True, exist_ok=True)

    if destination.exists() and expected_md5:
        current = hashlib.md5(destination.read_bytes()).hexdigest()
        if current == expected_md5:
            return

    payload = request_bytes(url)
    if expected_md5:
        actual = hashlib.md5(payload).hexdigest()
        if actual.lower() != expected_md5.lower():
            raise RuntimeError("MD5 mismatch for " + url)

    destination.write_bytes(payload)


CURRENT_HASHES = {}


def check_asset(slug, expected_hash):
    actual_hash = CURRENT_HASHES.get(slug)
    if actual_hash is None:
        info = request_json("https://api.polyhaven.com/info/" + slug)
        actual_hash = info.get("files_hash")
    if actual_hash != expected_hash:
        raise RuntimeError(
            "Poly Haven asset changed: " + slug +
            " (expected files_hash " + expected_hash +
            ", got " + str(actual_hash) + ")"
        )
    return request_json("https://api.polyhaven.com/files/" + slug)


def download_model(slug, expected_hash):
    files = check_asset(slug, expected_hash)
    formats = files.get("fbx", {})
    resolution = RESOLUTION if RESOLUTION in formats else "1k"
    if resolution not in formats or "fbx" not in formats[resolution]:
        raise RuntimeError("No FBX download found for " + slug)

    model = formats[resolution]["fbx"]
    folder = ROOT / "Assets/Resources/Environment/PolyHaven" / slug
    folder.mkdir(parents=True, exist_ok=True)
    save_verified(model, folder / "Model.fbx")

    for relative_path, file_info in (model.get("include") or {}).items():
        safe_path = Path(relative_path)
        if safe_path.is_absolute() or ".." in safe_path.parts:
            raise RuntimeError("Unsafe dependency path in " + slug)
        save_verified(file_info, folder / safe_path)

    metadata = {
        "provider": "Poly Haven",
        "asset": slug,
        "files_hash": expected_hash,
        "resolution": resolution,
        "format": "FBX",
        "license": "CC0 1.0",
        "source": "https://polyhaven.com/a/" + slug,
    }
    (folder / "asset-source.json").write_text(
        json.dumps(metadata, ensure_ascii=False, indent=2), encoding="utf-8"
    )
    print("Prepared CC0 model:", slug, resolution)


def download_texture(slug, expected_hash):
    files = check_asset(slug, expected_hash)
    folder = ROOT / "Assets/Resources/Materials/PolyHaven" / slug
    folder.mkdir(parents=True, exist_ok=True)
    downloaded = 0

    for map_name, resolutions in files.items():
        if map_name in ("blend", "gltf", "mtlx") or not isinstance(resolutions, dict):
            continue
        selected = resolutions.get(RESOLUTION) or resolutions.get("1k")
        if not isinstance(selected, dict):
            continue
        file_info = selected.get("jpg") or selected.get("png")
        if not isinstance(file_info, dict) or "url" not in file_info:
            continue
        safe_name = "".join(c if c.isalnum() or c in "-_" else "_" for c in map_name).lower()
        extension = Path(urlparse(file_info["url"]).path).suffix or ".jpg"
        save_verified(file_info, folder / (safe_name + extension))
        downloaded += 1

    if downloaded == 0:
        raise RuntimeError("No JPG/PNG texture maps found for " + slug)

    metadata = {
        "provider": "Poly Haven",
        "asset": slug,
        "files_hash": expected_hash,
        "resolution": RESOLUTION,
        "license": "CC0 1.0",
        "source": "https://polyhaven.com/a/" + slug,
        "maps_downloaded": downloaded,
    }
    (folder / "asset-source.json").write_text(
        json.dumps(metadata, ensure_ascii=False, indent=2), encoding="utf-8"
    )
    print("Prepared CC0 PBR texture:", slug, "maps:", downloaded)


def main():
    all_assets = {**MODELS, **TEXTURES}
    mismatches = []
    for slug, expected_hash in all_assets.items():
        info = request_json("https://api.polyhaven.com/info/" + slug)
        actual_hash = info.get("files_hash")
        CURRENT_HASHES[slug] = actual_hash
        print("Poly Haven hash:", slug, actual_hash)
        if actual_hash != expected_hash:
            mismatches.append(slug + ": expected " + expected_hash + ", got " + str(actual_hash))
    if mismatches:
        raise RuntimeError("Pinned Poly Haven hashes need updating:\\n" + "\\n".join(mismatches))

    for slug, expected_hash in MODELS.items():
        download_model(slug, expected_hash)
    for slug, expected_hash in TEXTURES.items():
        download_texture(slug, expected_hash)


if __name__ == "__main__":
    main()
