#!/usr/bin/env python3
"""Verify the pinned Poly Haven downloads are complete before Unity import."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MODELS = (
    "metal_office_desk",
    "cassette_player",
    "caged_hanging_light",
    "metal_stool_01",
    "worn_metal_rack",
    "power_box_01",
)
TEXTURES = ("concrete_floor_02", "yellow_plaster")


def require(condition, message):
    if not condition:
        raise RuntimeError(message)


def main():
    for slug in MODELS:
        folder = ROOT / "Assets/Resources/Environment/PolyHaven" / slug
        model = folder / "Model.fbx"
        metadata = folder / "asset-source.json"
        require(model.is_file() and model.stat().st_size > 10_000,
                "Missing or suspiciously small FBX: " + slug)
        require(metadata.is_file(), "Missing model provenance: " + slug)
        data = json.loads(metadata.read_text(encoding="utf-8"))
        require(data.get("license") == "CC0 1.0" and data.get("files_hash"),
                "Missing CC0 provenance/hash: " + slug)
        print("OK model:", slug, model.stat().st_size, "bytes")

    for slug in TEXTURES:
        folder = ROOT / "Assets/Resources/Materials/PolyHaven" / slug
        metadata = folder / "asset-source.json"
        require(metadata.is_file(), "Missing texture provenance: " + slug)
        maps = {p.stem.lower() for p in folder.iterdir() if p.suffix.lower() in (".jpg", ".png")}
        print("Texture maps:", slug, sorted(maps))
        require(bool({"diff", "diffuse", "albedo"} & maps), "Missing albedo/diff map: " + slug)
        require(bool({"nor_gl", "nor_dx", "normal", "normal_gl"} & maps),
                "Missing normal map: " + slug)
        data = json.loads(metadata.read_text(encoding="utf-8"))
        require(data.get("license") == "CC0 1.0" and data.get("maps_downloaded", 0) >= 2,
                "Incomplete texture provenance/maps: " + slug)
        print("OK texture:", slug, "maps:", len(maps))

    print("All pinned CC0 assets downloaded and verified. Unity import is the next gate.")


if __name__ == "__main__":
    main()
