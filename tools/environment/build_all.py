"""Generate every harbor environment asset as GLB plus a manifest.

Usage: /tmp/bpyenv/bin/python tools/environment/build_all.py [asset_id ...]

World-placed assets (ground, walls, stairs, arch, pier, rocks) are authored in Unity world
coordinates and instantiated at the origin; everything else is authored at its own pivot.
Layout numbers mirror HarborBuilder.cs constants.
"""

import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import envkit  # noqa: E402
import buildings  # noqa: E402
import plants  # noqa: E402
import props  # noqa: E402
import terrain  # noqa: E402

PLAZA_TOP, WATER = 2.4, -0.35
ARCH = (5.25, 3.76, 4.6, 2.6)

RECIPES = {
    "cobble_plaza": lambda: terrain.cobble_field(
        "cobble_plaza", -16.0, 3.0, -3.6, 7.0, PLAZA_TOP,
        paths=[((-13.3, 6.8), (-6.0, 1.0), 1.1), ((-6.0, 1.0), (2.8, 1.0), 1.3), ((-2.5, 6.8), (-4.0, 1.0), 0.9)],
        mossy_edges=("x0", "z1"), border=("z0", "x1"),
        zone=lambda x, z: "residential" if x < -9.0 else "market"),
    "cobble_quay": lambda: terrain.cobble_field(
        "cobble_quay", 7.5, 18.0, -3.6, 7.0, 0.0,
        paths=[((7.6, 1.0), (12.25, -3.4), 1.2), ((7.6, 1.0), (13.5, 6.8), 1.0)], mossy_edges=("x1",),
        zone="harbor", border=("z0",)),
    "seawall_plaza": lambda: terrain.sea_wall("seawall_plaza", -16.0, 3.0, -1.0, PLAZA_TOP, -4.04, WATER),
    "seawall_quay": lambda: terrain.sea_wall("seawall_quay", 7.5, 18.0, -1.0, 0.0, -4.04, WATER),
    "harbor_stairs": lambda: terrain.staircase("harbor_stairs", 8, 3.0, 7.5, PLAZA_TOP, -1.5, 3.5),
    "signal_arch": lambda: terrain.signal_arch("signal_arch", ARCH[0], ARCH[1], ARCH[2], ARCH[3]),
    "pier": lambda: terrain.pier("pier", 12.25, -12.0, -4.05, 2.8, 0.0, WATER),
    "shore_rocks": lambda: terrain.rocks("shore_rocks", 16, -16.0, 18.0, -5.3, -4.4, WATER, (0.45, 0.85)),
    "crystal_cluster": lambda: terrain.crystal_cluster("crystal_cluster"),
    "house_inn": lambda: buildings.building("house_inn", 5.2, 5.4, 5.0, envkit.hexc("efe3cf"), envkit.hexc("3a8a94"), "inn", door_x=0.6),
    "house_moonhouse": lambda: buildings.building("house_moonhouse", 5.4, 6.0, 5.0, envkit.hexc("e9c3b6"), envkit.hexc("3f6fa8"), "moonhouse"),
    "house_grocer": lambda: buildings.building("house_grocer", 5.0, 5.2, 5.0, envkit.hexc("ead7ae"), envkit.hexc("3a8a94"), "grocer", door_x=-0.4),
    "house_workshop": lambda: buildings.building("house_workshop", 8.0, 6.2, 5.0, envkit.hexc("e2b9aa"), envkit.hexc("3f6fa8"), "workshop", door_x=-1.2),
    "barrel": lambda: props.barrel("barrel"),
    "crate_large": lambda: props.crate("crate_large", (0.8, 0.8, 0.8)),
    "crate_small": lambda: props.crate("crate_small", (0.65, 0.6, 0.65)),
    "lamp_post": lambda: props.lamp_post("lamp_post"),
    "wall_lantern": lambda: props.wall_lantern("wall_lantern"),
    "market_stall": lambda: props.market_stall("market_stall"),
    "sack": lambda: props.sack("sack"),
    "radio": lambda: props.radio("radio"),
    "fishing_boat": lambda: props.boat("fishing_boat"),
    "fence_3m": lambda: props.fence("fence_3m", 3.0),
    "fence_4m": lambda: props.fence("fence_4m", 4.0),
    "armillary": lambda: props.armillary("armillary"),
    "dormant_engine": lambda: props.dormant_engine("dormant_engine"),
    "shrub_round": lambda: plants.shrub("shrub_round", 0.55, 0.8),
    "shrub_flowering": lambda: plants.shrub("shrub_flowering", 0.6, 0.9, flowers="magenta"),
    "shrub_hydrangea": lambda: plants.shrub("shrub_hydrangea", 0.5, 0.75, flowers="blue"),
    "grass_tuft": lambda: plants.grass_tuft("grass_tuft"),
    "planter_box": lambda: plants.planter("planter_box", 1.2),
    "hanging_vines": lambda: plants.hanging_vines("hanging_vines"),
    "ivy_patch": lambda: plants.ivy("ivy_patch"),
    "tree_small": lambda: plants.tree("tree_small"),
    # Visual standard v1: scenery past the playable edges, so no camera position exposes the void.
    "cobble_west": lambda: terrain.cobble_field("cobble_west", -30.0, -16.0, -3.6, 14.0, PLAZA_TOP, mossy_edges=("z0",), zone="residential"),
    "seawall_west": lambda: terrain.sea_wall("seawall_west", -30.0, -16.0, -1.0, PLAZA_TOP, -4.04, WATER),
    "cobble_east": lambda: terrain.cobble_field("cobble_east", 18.0, 32.0, -3.6, 14.0, 0.0, mossy_edges=("z0",), zone="harbor"),
    "seawall_east": lambda: terrain.sea_wall("seawall_east", 18.0, 32.0, -1.0, 0.0, -4.04, WATER),
    "beacon_islet": lambda: terrain.beacon_islet("beacon_islet"),
    # Harbor storytelling props.
    "rope_coil": lambda: props.rope_coil("rope_coil"),
    "mooring_bollard": lambda: props.mooring_bollard("mooring_bollard"),
    "net_rack": lambda: props.net_rack("net_rack"),
    "fish_crate": lambda: props.fish_crate("fish_crate"),
    "hanging_sign": lambda: props.hanging_sign("hanging_sign"),
    "conduit_pylon": lambda: props.conduit_pylon("conduit_pylon"),
}


def main(ids):
    manifest_path = envkit.OUT.parent / "manifest.json"
    manifest = json.loads(manifest_path.read_text()) if manifest_path.exists() else {}
    for asset_id in ids or RECIPES:
        manifest[asset_id] = RECIPES[asset_id]().export()
    manifest_path.write_text(json.dumps(dict(sorted(manifest.items())), indent=2) + "\n")
    total = sum(v["triangles"] for v in manifest.values())
    print(f"[env] {len(manifest)} assets, {total} triangles total -> {manifest_path}")


if __name__ == "__main__":
    main(sys.argv[1:])
