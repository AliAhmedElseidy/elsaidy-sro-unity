#!/usr/bin/env python3
"""
Repeatable read-only vSRO 1.188 Map Region Converter.
Reads ONLY from /opt/sro-mobile/extracted_pk2/Map/ and /opt/sro-mobile/extracted_pk2/Data/.
Writes ALL output strictly under --out-dir (default: /opt/sro-mobile/tools/converter_test_out/).
Never modifies any live server, CDN, or Unity files.

Usage:
  python3 /opt/sro-mobile/tools/convert_sro_region.py --region 168 97 --verify
  python3 /opt/sro-mobile/tools/convert_sro_region.py --region 168 97 --region 168 96
  python3 /opt/sro-mobile/tools/convert_sro_region.py --box 167 96 169 98 --out-dir /opt/sro-mobile/tools/converter_test_out
"""

import argparse
import io
import json
import math
import os
import re
import struct
import sys
from typing import Dict, List, Optional, Tuple

from PIL import Image

PK2_MAP_DIR = "/opt/sro-mobile/extracted_pk2/Map"
PK2_DATA_DIR = "/opt/sro-mobile/extracted_pk2/Data"
DEFAULT_OUT_DIR = "/opt/sro-mobile/tools/converter_test_out"

# Live paths used ONLY for read-only --verify comparison
LIVE_ASSETS = "/opt/sro-mobile/app/client/assets"
LIVE_WORLD_JSON = "/opt/sro-mobile/app/server/world.json"
LIVE_LOADER_CS = "/opt/sro-mobile/unity-app/Assets/Scripts/World/JanganWorldLoader.cs"

UNIT_SCALE = 0.15
REGION_UNITS = 1920.0
REGION_GAME_SIZE = REGION_UNITS * UNIT_SCALE  # 288.0
CELL_GAME_SIZE = 3.0  # 20.0 * 0.15
XSEC0 = 135
ZSEC0 = 92
Y_OFFSET_OMIT_THRESHOLD = 0.02
MAP_BLOCK_BYTES = 2575
MAP_BLOCKS_PER_SIDE = 6
MAP_VERTS_PER_BLOCK = 17
REGION_CELLS = 96  # 6 * 16
REGION_VERTS = 97  # 96 + 1
O2_RECORD_BYTES = 30
O2_BUCKETS = 144  # 12 * 12
LIGHTMAP_DDS_OFFSET = 9236


def wrap_pi(angle: float) -> float:
    while angle > math.pi:
        angle -= 2.0 * math.pi
    while angle < -math.pi:
        angle += 2.0 * math.pi
    return angle


class Pk2Lookup:
    """Read-only caches for tile2d.ifo, object.ifo, case-insensitive Data paths, and .bms union centroids."""

    def __init__(self, map_dir: str = PK2_MAP_DIR, data_dir: str = PK2_DATA_DIR):
        self.map_dir = map_dir
        self.data_dir = data_dir
        self._dir_cache: Dict[str, Dict[str, str]] = {}
        self.tile2d: Dict[int, str] = {}
        self.objects: Dict[int, str] = {}
        self._bms_bbox_cache: Dict[str, Optional[Tuple[float, float, float, float, float, float]]] = {}
        self._bounds_cache: Dict[int, Tuple[float, float, float, float]] = {}
        self._m_height_cache: Dict[Tuple[int, int], Optional[List[List[float]]]] = {}
        self._load_ifos()

    def _load_ifos(self) -> None:
        t_path = os.path.join(self.map_dir, "tile2d.ifo")
        with open(t_path, "r", encoding="latin-1", errors="replace") as f:
            for line in f:
                s = line.strip()
                m = re.match(r'^(\d+)\s+0x[0-9a-fA-F]+\s+"[^"]*"\s+"([^"]+)"', s)
                if m:
                    self.tile2d[int(m.group(1))] = m.group(2).replace(".ddj", ".png").lower()

        o_path = os.path.join(self.data_dir, "navmesh", "object.ifo")
        with open(o_path, "r", encoding="latin-1", errors="replace") as f:
            for line in f:
                s = line.strip()
                m = re.match(r'^(\d+)\s+0x[0-9a-fA-F]+\s+"([^"]+)"', s)
                if m:
                    self.objects[int(m.group(1))] = m.group(2)

    def resolve_ci(self, base: str, rel_path: str) -> Optional[str]:
        cur = base
        parts = [p for p in rel_path.replace("\\", "/").split("/") if p]
        for seg in parts:
            if cur not in self._dir_cache:
                try:
                    self._dir_cache[cur] = {fn.lower(): fn for fn in os.listdir(cur)}
                except OSError:
                    return None
            actual = self._dir_cache[cur].get(seg.lower())
            if not actual:
                return None
            cur = os.path.join(cur, actual)
        return cur if os.path.isfile(cur) else None

    def get_bms_bbox(self, bms_rel: str) -> Optional[Tuple[float, float, float, float, float, float]]:
        key = bms_rel.lower()
        if key in self._bms_bbox_cache:
            return self._bms_bbox_cache[key]
        fp = self.resolve_ci(self.data_dir, bms_rel)
        res = None
        if fp:
            with open(fp, "rb") as f:
                data = f.read()
            if len(data) >= 36 and data[:7] == b"JMXVBMS":
                p_bbox = struct.unpack_from("<I", data, 32)[0]
                if p_bbox and p_bbox + 24 <= len(data):
                    res = struct.unpack_from("<6f", data, p_bbox)
        self._bms_bbox_cache[key] = res
        return res

    def get_object_bms_bounds(self, oid: int) -> Tuple[float, float, float, float]:
        """Returns (center_x, center_y, center_z, min_y) across all referenced .bms bboxes."""
        if oid in self._bounds_cache:
            return self._bounds_cache[oid]
        bsr_rel = self.objects.get(oid)
        if not bsr_rel:
            self._bounds_cache[oid] = (0.0, 0.0, 0.0, 0.0)
            return (0.0, 0.0, 0.0, 0.0)
        fp = self.resolve_ci(self.data_dir, bsr_rel)
        if not fp:
            self._bounds_cache[oid] = (0.0, 0.0, 0.0, 0.0)
            return (0.0, 0.0, 0.0, 0.0)

        with open(fp, "rb") as f:
            bsr_bytes = f.read()

        # Match mesh paths inside JMXVRES 0109, stripping any trailing control byte/digit right after .bms
        raw_matches = re.findall(rb'prim\\mesh\\[^\x00-\x1f"]+?\.bms(?![a-zA-Z])', bsr_bytes, flags=re.I)
        seen_bms = set()
        bms_list: List[str] = []
        for rm in raw_matches:
            rel = rm.decode("ascii", errors="ignore")
            rl = rel.lower()
            if rl not in seen_bms:
                seen_bms.add(rl)
                bms_list.append(rel)

        mn = [1e18, 1e18, 1e18]
        mx = [-1e18, -1e18, -1e18]
        found_any = False
        for rel in bms_list:
            bb = self.get_bms_bbox(rel)
            if bb is None:
                continue
            found_any = True
            for i in range(3):
                if bb[i] < mn[i]:
                    mn[i] = bb[i]
                if bb[i + 3] > mx[i]:
                    mx[i] = bb[i + 3]

        bounds = (
            ((mn[0] + mx[0]) * 0.5, (mn[1] + mx[1]) * 0.5, (mn[2] + mx[2]) * 0.5, mn[1])
            if found_any
            else (0.0, 0.0, 0.0, 0.0)
        )
        self._bounds_cache[oid] = bounds
        return bounds

    def get_object_bms_centroid(self, oid: int) -> Tuple[float, float, float]:
        cx, cy, cz, _ = self.get_object_bms_bounds(oid)
        return (cx, cy, cz)

    def get_region_heights_game(self, xsec: int, zsec: int) -> Optional[List[List[float]]]:
        key = (xsec, zsec)
        if key in self._m_height_cache:
            return self._m_height_cache[key]
        mp = os.path.join(self.map_dir, str(zsec), f"{xsec}.m")
        if not os.path.isfile(mp):
            self._m_height_cache[key] = None
            return None
        with open(mp, "rb") as f:
            b = f.read()
        if len(b) < 12 + 36 * MAP_BLOCK_BYTES or b[:12] != b"JMXVMAPM1000":
            self._m_height_cache[key] = None
            return None
        hgrid = [[0.0] * REGION_VERTS for _ in range(REGION_VERTS)]
        for bi in range(36):
            bx, bz = bi % MAP_BLOCKS_PER_SIDE, bi // MAP_BLOCKS_PER_SIDE
            bk_off = 12 + bi * MAP_BLOCK_BYTES
            for vz in range(MAP_VERTS_PER_BLOCK):
                gz = bz * 16 + vz
                for vx in range(MAP_VERTS_PER_BLOCK):
                    gx = bx * 16 + vx
                    h_sro = struct.unpack_from("<f", b, bk_off + 6 + (vz * 17 + vx) * 7)[0]
                    hgrid[gz][gx] = h_sro * UNIT_SCALE
        self._m_height_cache[key] = hgrid
        return hgrid

    def sample_world_height(self, wx: float, wz: float) -> Optional[float]:
        fx_reg = wx / REGION_GAME_SIZE
        fz_reg = wz / REGION_GAME_SIZE
        xsec = XSEC0 + math.floor(fx_reg)
        zsec = ZSEC0 + math.floor(fz_reg)
        hgrid = self.get_region_heights_game(xsec, zsec)
        if hgrid is None:
            return None
        ox = (xsec - XSEC0) * REGION_GAME_SIZE
        oz = (zsec - ZSEC0) * REGION_GAME_SIZE
        fx = max(0.0, min(float(REGION_CELLS), (wx - ox) / CELL_GAME_SIZE))
        fz = max(0.0, min(float(REGION_CELLS), (wz - oz) / CELL_GAME_SIZE))
        ci = min(REGION_CELLS - 1, int(fx))
        ri = min(REGION_CELLS - 1, int(fz))
        p = fx - ci
        m = fz - ri
        g = hgrid[ri][ci]
        a = hgrid[ri][ci + 1]
        v = hgrid[ri + 1][ci]
        y = hgrid[ri + 1][ci + 1]
        if p + m <= 1.0:
            return g + (a - g) * p + (v - g) * m
        return y + (v - y) * (1.0 - p) + (a - y) * (1.0 - m)


def parse_m_file(lookup: Pk2Lookup, xsec: int, zsec: int) -> dict:
    mp = os.path.join(lookup.map_dir, str(zsec), f"{xsec}.m")
    with open(mp, "rb") as f:
        b = f.read()
    if len(b) < 12 + 36 * MAP_BLOCK_BYTES or b[:12] != b"JMXVMAPM1000":
        raise ValueError(f"Invalid .m file: {mp} (len={len(b)}, magic={b[:12]!r})")

    ox = int(round((xsec - XSEC0) * REGION_GAME_SIZE))
    oz = int(round((zsec - ZSEC0) * REGION_GAME_SIZE))
    heights_game = [[0.0] * REGION_VERTS for _ in range(REGION_VERTS)]
    tile_ids = [[0] * REGION_VERTS for _ in range(REGION_VERTS)]
    tile_flags = [[0] * REGION_VERTS for _ in range(REGION_VERTS)]
    brightness = [[0] * REGION_VERTS for _ in range(REGION_VERTS)]
    water_blocks = []

    for bi in range(36):
        bx, bz = bi % MAP_BLOCKS_PER_SIDE, bi // MAP_BLOCKS_PER_SIDE
        bk_off = 12 + bi * MAP_BLOCK_BYTES
        for vz in range(MAP_VERTS_PER_BLOCK):
            gz = bz * 16 + vz
            for vx in range(MAP_VERTS_PER_BLOCK):
                gx = bx * 16 + vx
                h_sro, tex, br = struct.unpack_from("<f H B", b, bk_off + 6 + (vz * 17 + vx) * 7)
                heights_game[gz][gx] = h_sro * UNIT_SCALE
                tile_ids[gz][gx] = tex & 0x03FF
                tile_flags[gz][gx] = (tex >> 10) & 0x3F
                brightness[gz][gx] = br

        w_flag = b[bk_off + 2029]
        w_wave = b[bk_off + 2030]
        w_height_sro = struct.unpack_from("<f", b, bk_off + 2031)[0]
        if w_flag != 0xFF:
            x0 = ox + bx * 48
            z0 = oz + bz * 48
            water_blocks.append({
                "blockIndex": bi,
                "bx": bx,
                "bz": bz,
                "x0": x0,
                "z0": z0,
                "x1": x0 + 48,
                "z1": z0 + 48,
                "y": round(w_height_sro * UNIT_SCALE, 4),
                "rawWaterHeightSro": round(w_height_sro, 4),
                "waterFlag": w_flag,
                "waveType": w_wave,
            })

    # Unique tile table referenced by this region
    used_tids = sorted({tid for row in tile_ids for tid in row})
    tile_table = {str(tid): lookup.tile2d.get(tid, f"UNKNOWN_{tid}") for tid in used_tids}

    return {
        "xsec": xsec,
        "zsec": zsec,
        "originX": ox,
        "originZ": oz,
        "cellSizeU": int(CELL_GAME_SIZE),
        "cols": REGION_CELLS,
        "rows": REGION_CELLS,
        "heightsGame": heights_game,
        "tileIds": tile_ids,
        "tileFlags": tile_flags,
        "brightness": brightness,
        "tileTable": tile_table,
        "waterBlocks": water_blocks,
    }


def parse_o2_objects(lookup: Pk2Lookup, xsec: int, zsec: int) -> Tuple[List[dict], int]:
    op = os.path.join(lookup.map_dir, str(zsec), f"{xsec}.o2")
    with open(op, "rb") as f:
        b = f.read()
    if b[:12] != b"JMXVMAPO1001":
        raise ValueError(f"Invalid .o2 file: {op} (magic={b[:12]!r})")

    off = 12
    raw_count = 0
    seen = {}
    for _ in range(O2_BUCKETS):
        cnt = struct.unpack_from("<H", b, off)[0]
        off += 2
        raw_count += cnt
        for _ in range(cnt):
            rec = b[off : off + O2_RECORD_BYTES]
            off += O2_RECORD_BYTES
            oid = struct.unpack_from("<I", rec, 0)[0]
            ox_sro, oy_sro, oz_sro = struct.unpack_from("<fff", rec, 4)
            flag_i16 = struct.unpack_from("<h", rec, 16)[0]
            yaw = struct.unpack_from("<f", rec, 18)[0]
            uid = struct.unpack_from("<I", rec, 22)[0]
            s26_i16 = struct.unpack_from("<h", rec, 26)[0]
            reg_x = rec[28]
            reg_z = rec[29]
            key = (oid, uid, reg_x, reg_z, round(ox_sro, 3), round(oy_sro, 3), round(oz_sro, 3))
            if key not in seen:
                seen[key] = (oid, uid, reg_x, reg_z, ox_sro, oy_sro, oz_sro, yaw, flag_i16, s26_i16)

    placements: List[dict] = []
    for oid, uid, reg_x, reg_z, ox_sro, oy_sro, oz_sro, yaw, flag_i16, s26_i16 in seen.values():
        bsr_path = lookup.objects.get(oid, "")
        stem = os.path.splitext(bsr_path.replace("\\", "/").split("/")[-1])[0].lower() if bsr_path else f"oid_{oid}"
        raw_game_x = ((reg_x - XSEC0) * REGION_UNITS + ox_sro) * UNIT_SCALE
        raw_game_z = ((reg_z - ZSEC0) * REGION_UNITS + oz_sro) * UNIT_SCALE
        raw_game_y = oy_sro * UNIT_SCALE

        cx, _, cz, bms_min_y = lookup.get_object_bms_bounds(oid)
        dx = (cx * math.cos(yaw) - cz * math.sin(yaw)) * UNIT_SCALE
        dz = (cx * math.sin(yaw) + cz * math.cos(yaw)) * UNIT_SCALE
        sx = raw_game_x + dx
        sz = raw_game_z + dz
        rot_y = wrap_pi(math.pi - yaw)
        # Existing converted .glb files with positive .bms minY were grounded to Y=0; negative minY meshes keep original pivot.
        y_pivot_comp = max(0.0, bms_min_y) * UNIT_SCALE

        terrain_y = lookup.sample_world_height(sx, sz)
        entry = {
            "modelStem": stem,
            "bsrPath": bsr_path,
            "oid": oid,
            "uid": uid,
            "regX": reg_x,
            "regZ": reg_z,
            "flag": flag_i16,
            "s26": s26_i16,
            "rawO2": [round(ox_sro, 3), round(oy_sro, 3), round(oz_sro, 3)],
            "rawYawRad": round(yaw, 5),
            "bmsCentroidGame": [round(cx * UNIT_SCALE, 3), round(cz * UNIT_SCALE, 3)],
            "bmsMinYGame": round(bms_min_y * UNIT_SCALE, 3),
            "yPivotCompGame": round(y_pivot_comp, 3),
            "x": round(sx, 3),
            "z": round(sz, 3),
            "rotY": round(rot_y, 3),
            "scale": [UNIT_SCALE, UNIT_SCALE, UNIT_SCALE],
            "rawGameY": round(raw_game_y, 3),
        }
        if terrain_y is not None:
            y_off = (raw_game_y - terrain_y) + y_pivot_comp
            entry["terrainY"] = round(terrain_y, 3)
            if abs(y_off) >= Y_OFFSET_OMIT_THRESHOLD:
                entry["yOffset"] = round(y_off, 3)
        placements.append(entry)

    placements.sort(key=lambda p: (p["regZ"], p["regX"], p["uid"], p["oid"]))
    return placements, raw_count


def extract_t_lightmap(lookup: Pk2Lookup, xsec: int, zsec: int, out_jpg: str) -> dict:
    tp = os.path.join(lookup.map_dir, str(zsec), f"{xsec}.t")
    with open(tp, "rb") as f:
        tb = f.read()
    if tb[:12] != b"JMXVMAPT1001" or tb[LIGHTMAP_DDS_OFFSET : LIGHTMAP_DDS_OFFSET + 4] != b"DDS ":
        raise ValueError(f"Invalid .t lightmap at {tp}")

    im = Image.open(io.BytesIO(tb[LIGHTMAP_DDS_OFFSET:])).convert("RGB")
    im_unity = im.transpose(Image.FLIP_TOP_BOTTOM)
    os.makedirs(os.path.dirname(out_jpg), exist_ok=True)
    im_unity.save(out_jpg, "JPEG", quality=92, optimize=True)

    lums = [(r + g + b) / 3.0 for r, g, b in im_unity.getdata()]
    lums.sort()
    n = len(lums)
    return {
        "source": tp,
        "ddsOffset": LIGHTMAP_DDS_OFFSET,
        "size": [im_unity.size[0], im_unity.size[1]],
        "orientation": "FLIP_TOP_BOTTOM_UNITY_UV",
        "uv00WorldXZ": [round((xsec - XSEC0) * REGION_GAME_SIZE, 1), round((zsec - ZSEC0) * REGION_GAME_SIZE, 1)],
        "uv11WorldXZ": [round((xsec - XSEC0 + 1) * REGION_GAME_SIZE, 1), round((zsec - ZSEC0 + 1) * REGION_GAME_SIZE, 1)],
        "outputJpg": out_jpg,
        "outputBytes": os.path.getsize(out_jpg),
        "lumMin": round(lums[0], 2),
        "lumMedian": round(lums[n // 2], 2),
        "lumMax": round(lums[-1], 2),
    }


def write_region_outputs(m_data: dict, objects: List[dict], raw_o2_count: int, lm_meta: dict, reg_dir: str) -> None:
    os.makedirs(reg_dir, exist_ok=True)

    # 1. MMHF v1 heights.bin (exact binary format used by Unity & server)
    h_buf = bytearray(32 + REGION_VERTS * REGION_VERTS * 4)
    struct.pack_into(
        "<I H H i i I I I I",
        h_buf,
        0,
        1179143501,  # 'MMHF'
        1,
        0,
        m_data["originX"],
        m_data["originZ"],
        m_data["cellSizeU"],
        m_data["cols"],
        m_data["rows"],
        0,
    )
    pos = 32
    for gz in range(REGION_VERTS):
        for gx in range(REGION_VERTS):
            struct.pack_into("<i", h_buf, pos, int(round(m_data["heightsGame"][gz][gx] * 100.0)))
            pos += 4
    with open(os.path.join(reg_dir, "heights.bin"), "wb") as f:
        f.write(h_buf)

    # 2. Raw tile2d IDs + flags + vertex brightness JSON (informational; brightness not baked into lightmap)
    with open(os.path.join(reg_dir, "tiles.json"), "w", encoding="utf-8") as f:
        json.dump(
            {
                "xsec": m_data["xsec"],
                "zsec": m_data["zsec"],
                "originX": m_data["originX"],
                "originZ": m_data["originZ"],
                "cols": REGION_CELLS,
                "rows": REGION_CELLS,
                "tileTable": m_data["tileTable"],
                "tileIds": m_data["tileIds"],
                "tileFlags": m_data["tileFlags"],
            },
            f,
        )
    with open(os.path.join(reg_dir, "brightness_97x97.bin"), "wb") as f:
        f.write(bytes(br for row in m_data["brightness"] for br in row))

    # 3. ALL water blocks (never omitting moat segments)
    with open(os.path.join(reg_dir, "water.json"), "w", encoding="utf-8") as f:
        json.dump({"xsec": m_data["xsec"], "zsec": m_data["zsec"], "blocks": m_data["waterBlocks"]}, f, indent=2)

    # 4. Statics (clean schema + full audit metadata file)
    statics_compact = []
    for p in objects:
        item = {
            "modelKey": p["modelStem"],
            "x": p["x"],
            "z": p["z"],
            "rotY": p["rotY"],
            "scale": p["scale"],
        }
        if "yOffset" in p:
            item["yOffset"] = p["yOffset"]
        statics_compact.append(item)
    with open(os.path.join(reg_dir, "statics.json"), "w", encoding="utf-8") as f:
        json.dump(statics_compact, f, indent=2)
    with open(os.path.join(reg_dir, "statics_audit.json"), "w", encoding="utf-8") as f:
        json.dump({"rawBucketEntries": raw_o2_count, "uniqueObjects": len(objects), "objects": objects}, f, indent=2)

    # 5. Lightmap meta
    with open(os.path.join(reg_dir, "lightmap_meta.json"), "w", encoding="utf-8") as f:
        json.dump(lm_meta, f, indent=2)


def load_jangan_palette() -> List[str]:
    src = open(LIVE_LOADER_CS, encoding="utf-8").read()
    m = re.search(r"JanganPalette\s*=\s*\{([^}]*)\}", src, re.S)
    return re.findall(r'"([^"]+)"', m.group(1)) if m else []


def verify_against_live(m_data: dict, objects: List[dict], lm_jpg: str) -> None:
    xsec, zsec = m_data["xsec"], m_data["zsec"]
    ox, oz = m_data["originX"], m_data["originZ"]
    x1, z1 = ox + REGION_GAME_SIZE, oz + REGION_GAME_SIZE
    print(f"\n================ VERIFICATION DIFF: region ({xsec}, {zsec}) X=[{ox}..{int(x1)}] Z=[{oz}..{int(z1)}] ================")

    # 1. Heights vs live heights.bin
    hb_path = os.path.join(LIVE_ASSETS, "zones/jangan_province/heights.bin")
    if os.path.isfile(hb_path):
        hb = open(hb_path, "rb").read()
        magic, ver, lox, loz, lcs, lcols, lrows, _ = struct.unpack_from("<I H 2x i i I I I I", hb, 0)
        hgrid = struct.unpack_from(f"<{(lcols + 1) * (lrows + 1)}i", hb, 32)
        if ox >= lox and oz >= loz and x1 <= lox + lcols * lcs and z1 <= loz + lrows * lcs:
            gx0 = (ox - lox) // lcs
            gz0 = (oz - loz) // lcs
            diffs = []
            max_info = None
            for vz in range(REGION_VERTS):
                for vx in range(REGION_VERTS):
                    gen_y = m_data["heightsGame"][vz][vx]
                    live_y = hgrid[(gz0 + vz) * (lcols + 1) + (gx0 + vx)] * 0.01
                    d = abs(gen_y - live_y)
                    diffs.append(d)
                    if max_info is None or d > max_info[0]:
                        max_info = (d, vx, vz, round(gen_y, 4), round(live_y, 4))
            print(f"[HEIGHTS] verts={len(diffs)}  max_err={max(diffs):.5f}m  mean_err={sum(diffs)/len(diffs):.5f}m  worst={max_info}")
        else:
            print("[HEIGHTS] Region outside live jangan_province/heights.bin bounds.")
    else:
        print("[HEIGHTS] Live heights.bin not found.")

    # 2. Tile2d match % vs live splat/jangan_province.bin
    sp_path = os.path.join(LIVE_ASSETS, "ground/splat/jangan_province.bin")
    jpal = load_jangan_palette()
    if os.path.isfile(sp_path) and os.path.isfile(hb_path) and jpal:
        hb = open(hb_path, "rb").read()
        _, _, lox, loz, lcs, lcols, lrows, _ = struct.unpack_from("<I H 2x i i I I I I", hb, 0)
        sb = open(sp_path, "rb").read()
        gx0 = (ox - lox) // lcs
        gz0 = (oz - loz) // lcs
        matched = 0
        mismatches = {}
        for vz in range(REGION_CELLS):
            for vx in range(REGION_CELLS):
                tid = m_data["tileIds"][vz][vx]
                gen_fn = m_data["tileTable"].get(str(tid), f"UNK_{tid}")
                sp_idx = sb[((gz0 + vz) * (lcols + 1) + (gx0 + vx)) * 2]
                live_fn = jpal[sp_idx].lower() if sp_idx < len(jpal) else f"OOB_{sp_idx}"
                if gen_fn == live_fn:
                    matched += 1
                else:
                    k = (tid, gen_fn, sp_idx, live_fn)
                    mismatches[k] = mismatches.get(k, 0) + 1
        total_cells = REGION_CELLS * REGION_CELLS
        print(f"[TILES]   matched={matched}/{total_cells} ({matched*100.0/total_cells:.2f}%)  mismatches={len(mismatches)}")
        for k, v in sorted(mismatches.items(), key=lambda x: -x[1])[:5]:
            print(f"          DIFF: {k} x{v}")

    # 3. Objects vs live statics.json (match within 0.25m by normalized stem suffix)
    st_path = os.path.join(LIVE_ASSETS, "zones/jangan_province/statics.json")
    if os.path.isfile(st_path):
        live_all = json.load(open(st_path, encoding="utf-8"))
        live_in_reg = [s for s in live_all if ox <= s["x"] < x1 and oz <= s["z"] < z1]
        gen_in_reg = [p for p in objects if ox <= p["x"] < x1 and oz <= p["z"] < z1]

        def norm_key(mk: str) -> str:
            low = mk.lower()
            for pref in ("wall_", "bld_", "env_", "prop_", "npc_", "portal_"):
                if low.startswith(pref):
                    return low[len(pref):]
            return low

        used_live = set()
        dxs, dzs, drots, dyoffs = [], [], [], []
        yoff_outliers = []
        omitted_yoff = 0
        key_prefix_diffs = 0
        unmatched_gen = []
        for g in gen_in_reg:
            gn = norm_key(g["modelStem"])
            best_i, best_d2 = None, 1e18
            for i, lv in enumerate(live_in_reg):
                if i in used_live:
                    continue
                d2 = (lv["x"] - g["x"]) ** 2 + (lv["z"] - g["z"]) ** 2
                if d2 > 2.25:
                    continue
                ln = norm_key(lv["modelKey"])
                # Allow exact normalized match or prefix-stripped substring (e.g. cj_jang_gaobj01)
                if gn == ln or (len(gn) >= 5 and (gn in ln or ln in gn)) or d2 < 0.01:
                    if d2 < best_d2:
                        best_d2 = d2
                        best_i = i
            if best_i is None:
                unmatched_gen.append(g)
                continue
            used_live.add(best_i)
            lv = live_in_reg[best_i]
            if gn != norm_key(lv["modelKey"]):
                key_prefix_diffs += 1
            dxs.append(abs(lv["x"] - g["x"]))
            dzs.append(abs(lv["z"] - g["z"]))
            drots.append(abs(wrap_pi(lv["rotY"] - g["rotY"])))
            gy = g.get("yOffset", 0.0)
            ly = lv.get("yOffset", 0.0)
            if "yOffset" in g and "yOffset" not in lv:
                omitted_yoff += 1
            dy = abs(ly - gy)
            dyoffs.append(dy)
            if dy > 0.05:
                yoff_outliers.append((
                    dy,
                    g["modelStem"],
                    lv["modelKey"],
                    round(gy, 3),
                    round(ly, 3),
                    "yOffset" in lv,
                    g.get("bmsMinYGame", 0.0),
                    g.get("yPivotCompGame", 0.0),
                    round(g["x"], 2),
                    round(g["z"], 2),
                ))

        unmatched_live = len(live_in_reg) - len(used_live)
        print(
            f"[OBJECTS] gen_in_reg={len(gen_in_reg)}  live_in_reg={len(live_in_reg)}  matched={len(dxs)}  "
            f"unmatched_gen={len(unmatched_gen)}  unmatched_live={unmatched_live}  abbrev_name_diffs={key_prefix_diffs}"
        )
        if dxs:
            print(
                f"          max|dX|={max(dxs):.4f}  max|dZ|={max(dzs):.4f}  "
                f"max|dRot|={max(drots):.4f}rad  max|dYOff|={max(dyoffs):.4f}m  "
                f"live_omitted_yOff_ge_0.02m={omitted_yoff}"
            )
            print(
                f"          med|dX|={sorted(dxs)[len(dxs)//2]:.4f}  med|dZ|={sorted(dzs)[len(dzs)//2]:.4f}  "
                f"med|dYOff|={sorted(dyoffs)[len(dyoffs)//2]:.4f}m"
            )
            if yoff_outliers:
                yoff_outliers.sort(key=lambda t: -t[0])
                print(f"          yOff outliers (|dYOff|>0.05m): {len(yoff_outliers)}")
                for row in yoff_outliers[:15]:
                    dy, gs, lk, gy, ly, in_lv, bmin, comp, gx, gz = row
                    print(
                        f"            |d|={dy:.3f}m  {gs} (live={lk})  "
                        f"gen={gy:+.3f}  live={ly:+.3f} (hasLive={in_lv})  "
                        f"bmsMinY*0.15={bmin:+.3f} comp={comp:+.3f} @ ({gx},{gz})"
                    )
            if unmatched_gen:
                print(f"          sample unmatched_gen: {[(u['modelStem'], u['x'], u['z'], u['oid']) for u in unmatched_gen[:5]]}")

    # 4. Water blocks vs live world.json
    if os.path.isfile(LIVE_WORLD_JSON):
        wj = json.load(open(LIVE_WORLD_JSON, encoding="utf-8"))
        live_rects = [
            r for r in wj["zones"]["jangan_province"]["water"]
            if r["x1"] > ox and r["x0"] < x1 and r["z1"] > oz and r["z0"] < z1
        ]
        # Compare on 48x48 block grid (6x6 = 36 blocks)
        gen_cells = {(wb["x0"], wb["z0"]): wb["y"] for wb in m_data["waterBlocks"]}
        live_cells = {}
        for r in live_rects:
            for bz in range(6):
                cz0 = oz + bz * 48
                for bx in range(6):
                    cx0 = ox + bx * 48
                    if r["x0"] <= cx0 and r["x1"] >= cx0 + 48 and r["z0"] <= cz0 and r["z1"] >= cz0 + 48:
                        live_cells[(cx0, cz0)] = r["y"]
        missing_in_live = sorted(set(gen_cells) - set(live_cells))
        extra_in_live = sorted(set(live_cells) - set(gen_cells))
        y_mismatches = [
            (k, gen_cells[k], live_cells[k])
            for k in sorted(set(gen_cells) & set(live_cells))
            if abs(gen_cells[k] - live_cells[k]) > 0.01
        ]
        print(
            f"[WATER]   gen_blocks={len(gen_cells)}  live_blocks={len(live_cells)}  "
            f"missing_in_live={missing_in_live}  extra_in_live={extra_in_live}  y_diffs={y_mismatches}"
        )

    # 5. Lightmap pixel match vs live lightmaps/<z>_<x>.jpg
    live_lm = os.path.join(LIVE_ASSETS, f"lightmaps/{zsec}_{xsec}.jpg")
    if os.path.isfile(live_lm):
        im_g = Image.open(lm_jpg).convert("RGB")
        im_l = Image.open(live_lm).convert("RGB")
        if im_g.size != im_l.size:
            print(f"[LMAP]    SIZE MISMATCH gen={im_g.size} live={im_l.size}")
        else:
            pg = list(im_g.getdata())
            pl = list(im_l.getdata())
            abs_sum = 0
            sq_sum = 0
            max_d = 0
            exact_px = 0
            for a, b in zip(pg, pl):
                dr, dg, db = abs(a[0] - b[0]), abs(a[1] - b[1]), abs(a[2] - b[2])
                if dr == 0 and dg == 0 and db == 0:
                    exact_px += 1
                m = max(dr, dg, db)
                if m > max_d:
                    max_d = m
                abs_sum += dr + dg + db
                sq_sum += dr * dr + dg * dg + db * db
            nch = len(pg) * 3
            mae = abs_sum / nch
            mse = sq_sum / nch
            psnr = 999.0 if mse == 0 else 10.0 * math.log10((255.0 * 255.0) / mse)
            print(
                f"[LMAP]    size={im_g.size[0]}x{im_g.size[1]}  exact_px={exact_px}/{len(pg)} ({exact_px*100.0/len(pg):.2f}%)  "
                f"MAE={mae:.4f}  max_ch_diff={max_d}  PSNR={'inf' if psnr > 900 else f'{psnr:.2f}dB'}"
            )
    else:
        print(f"[LMAP]    No live lightmap at {live_lm} to compare.")


def main() -> int:
    ap = argparse.ArgumentParser(description="Repeatable read-only vSRO 1.188 map region converter.")
    ap.add_argument("--region", nargs=2, type=int, action="append", metavar=("XSEC", "ZSEC"), help="Region coordinate (repeatable).")
    ap.add_argument("--box", nargs=4, type=int, metavar=("X1", "Z1", "X2", "Z2"), help="Inclusive box of regions.")
    ap.add_argument("--out-dir", default=DEFAULT_OUT_DIR, help="Output directory (strictly never overwrites live assets).")
    ap.add_argument("--verify", action="store_true", help="Compare generated output read-only against live assets.")
    args = ap.parse_args()

    out_abs = os.path.abspath(args.out_dir)
    if out_abs.startswith("/opt/sro-mobile/app") or out_abs.startswith("/opt/sro-mobile/unity-app"):
        print(f"SAFETY REFUSAL: --out-dir must not point into live app/ or unity-app/: {out_abs}", file=sys.stderr)
        return 2

    regions: List[Tuple[int, int]] = []
    if args.region:
        regions.extend((x, z) for x, z in args.region)
    if args.box:
        x1, z1, x2, z2 = args.box
        for z in range(min(z1, z2), max(z1, z2) + 1):
            for x in range(min(x1, x2), max(x1, x2) + 1):
                regions.append((x, z))
    regions = list(dict.fromkeys(regions))
    if not regions:
        ap.error("Provide at least one --region X Z or --box X1 Z1 X2 Z2.")

    lookup = Pk2Lookup()
    for xsec, zsec in regions:
        reg_dir = os.path.join(out_abs, f"{xsec}_{zsec}")
        m_data = parse_m_file(lookup, xsec, zsec)
        objects, raw_cnt = parse_o2_objects(lookup, xsec, zsec)
        lm_jpg = os.path.join(reg_dir, "lightmaps", f"{zsec}_{xsec}.jpg")
        lm_meta = extract_t_lightmap(lookup, xsec, zsec, lm_jpg)
        write_region_outputs(m_data, objects, raw_cnt, lm_meta, reg_dir)
        print(
            f"[CONVERTED] ({xsec},{zsec}) -> {reg_dir} | "
            f"heights=97x97, tiles={len(m_data['tileTable'])}, waterBlocks={len(m_data['waterBlocks'])}, "
            f"o2Raw={raw_cnt}, o2Unique={len(objects)}, lightmap={lm_meta['outputBytes']}B"
        )
        if args.verify:
            verify_against_live(m_data, objects, lm_jpg)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
