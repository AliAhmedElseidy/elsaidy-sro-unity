#!/usr/bin/env python3
"""
Phase 1 Reusable vSRO 1.188 Media/resinfo/*.txt Layout Compiler.
Priority: Media/resinfo/*.txt over Media/res_ui/*.2dt.
Outputs compact JSON consumed by Assets/Scripts/UI/ResInfoLayoutRenderer.cs.

Strict hygiene rules:
- Zero extracted PK2 textures, copyrights, or commercial fonts bundled into git.
- Skips copyright sprites listed in exe_only_overrides.json.
- Flags/replaces Vietnamese-baked outer sprites with clean English / ELSAIDY metadata.
- Stores all sro_client.exe-only rects & camera values from exe_only_overrides.json
  with explicit "source": "our estimate".

Usage:
  python3 /opt/sro-mobile/tools/compile_resinfo_layout.py --screen pstitle --out /opt/sro-mobile/tools/resinfo_out/resinfo_layouts_v49.json
"""
import argparse
import json
import os
import re
from typing import Dict, List, Optional

RESINFO_DIR = "/opt/sro-mobile/extracted_pk2/Media/resinfo"
TEXTUI_PATH = "/opt/sro-mobile/extracted_pk2/Media/server_dep/silkroad/textdata/textuisystem.txt"
OVERRIDES_PATH = "/opt/sro-mobile/tools/exe_only_overrides.json"


def read_text_auto(path: str) -> str:
    raw = open(path, "rb").read()
    if raw[:2] == b"\xff\xfe":
        return raw.decode("utf-16-le", errors="replace")
    return raw.decode("latin-1", errors="replace")


def load_textui_en(path: str = TEXTUI_PATH) -> Dict[str, str]:
    out: Dict[str, str] = {}
    if not os.path.isfile(path):
        return out
    for ln in read_text_auto(path).splitlines():
        cols = ln.split("\t")
        if len(cols) > 8 and cols[1].strip():
            out[cols[1].strip()] = cols[8].strip()
    return out


def parse_typed_value(raw: str):
    raw = raw.strip()
    m = re.match(r'^([A-Z]+)\s*,\s*"(.*)"$', raw)
    if not m:
        return ("RAW", raw)
    return (m.group(1), m.group(2))


def parse_rect(val: str) -> List[int]:
    parts = [int(float(x.strip())) for x in val.split(",") if x.strip()]
    while len(parts) < 4:
        parts.append(0)
    return parts[:4]


def parse_color_hex(val: str) -> str:
    # resinfo stores A,R,G,B
    parts = [max(0, min(255, int(float(x.strip())))) for x in val.split(",") if x.strip()]
    while len(parts) < 4:
        parts.append(255)
    a, r, g, b = parts[:4]
    return f"#{r:02X}{g:02X}{b:02X}{a:02X}"


def parse_point(val: str) -> List[float]:
    parts = [float(x.strip()) for x in val.split(",") if x.strip()]
    while len(parts) < 2:
        parts.append(0.0)
    return parts[:2]


def eval_ifdef(name: str, defines: Dict[str, bool]) -> bool:
    return bool(defines.get(name, False))


def parse_resinfo_file(
    path: str,
    defines: Dict[str, bool],
    textui: Dict[str, str],
    overrides: dict,
    screen_key: str,
) -> dict:
    txt = read_text_auto(path)
    scr_ovr = overrides.get("screens", {}).get(screen_key, {})
    ctrl_ovr = scr_ovr.get("controls", {})
    hidden_set = set(scr_ovr.get("hiddenControls", []))
    skip_cp = {s.lower() for s in overrides.get("skipCopyrightSprites", [])}
    vn_ovr = {k.lower(): v for k, v in overrides.get("vietnameseTextSpriteOverrides", {}).items()}
    font_sizes = overrides.get("fontIndexSizes", {})

    # Stack of (parent_active, branch_taken, current_active)
    if_stack: List[List[bool]] = []

    def is_active() -> bool:
        return all(frame[2] for frame in if_stack)

    sections = []
    cur_sec = None
    cur_ctrl = None
    skipped_copyright = []
    replaced_vietnamese = []

    for raw_ln in txt.splitlines():
        s = raw_ln.strip()
        if not s or s.startswith("//") or s == "Interface Text":
            continue
        if s.startswith("#ifdef"):
            macro = s.split()[1] if len(s.split()) > 1 else ""
            parent_on = is_active()
            cond = parent_on and eval_ifdef(macro, defines)
            if_stack.append([parent_on, cond, cond])
            continue
        if s.startswith("#else"):
            if if_stack:
                parent_on, taken, _ = if_stack[-1]
                cur = parent_on and not taken
                if_stack[-1] = [parent_on, True, cur]
            continue
        if s.startswith("#endif"):
            if if_stack:
                if_stack.pop()
            continue

        if not is_active():
            continue

        m_sec = re.match(r'^Section\s*=\s*([A-Za-z0-9_]+)\s*,\s*"([^"]*)"\s*,\s*"([^"]*)"', s)
        if m_sec:
            cur_sec = {
                "name": m_sec.group(1),
                "rect": parse_rect(m_sec.group(2)),
                "id": int(m_sec.group(3)) if m_sec.group(3).lstrip("-").isdigit() else 0,
                "controls": [],
            }
            sections.append(cur_sec)
            cur_ctrl = None
            continue

        m_ctrl = re.match(r'^([A-Za-z0-9_]+):([A-Za-z0-9_]+)$', s)
        if m_ctrl and cur_sec is not None:
            cur_ctrl = {
                "name": m_ctrl.group(1),
                "cls": m_ctrl.group(2),
                "props": {},
            }
            continue

        if s == "{":
            continue
        if s == "}":
            if cur_ctrl is not None and cur_sec is not None:
                p = cur_ctrl["props"]
                name = cur_ctrl["name"]
                rect = parse_rect(p.get("Rect", ("RECT", "0,0,0,0"))[1])
                ddj_raw = p.get("DDJ", ("STRING", ""))[1]
                ddj_norm = re.sub(r'\\+', r'\\', ddj_raw).replace("/", "\\")
                ddj_key = ddj_norm.lower()
                text_key = p.get("Text", ("STRING", ""))[1]
                text_en = textui.get(text_key, text_key) if text_key else ""
                font_idx = int(p.get("FontIndex", ("INTEGER", "0"))[1] or 0)
                font_meta = font_sizes.get(str(font_idx), {"px": 12, "source": "our estimate"})
                rect_source = "resinfo"

                if name in ctrl_ovr:
                    rect = list(ctrl_ovr[name]["rect"])
                    rect_source = ctrl_ovr[name].get("source", "our estimate")

                skip_sprite = False
                clean_sprite_id = ""
                if ddj_key in skip_cp:
                    skip_sprite = True
                    skipped_copyright.append({"control": name, "ddj": ddj_raw})
                elif ddj_key in vn_ovr:
                    vo = vn_ovr[ddj_key]
                    skip_sprite = bool(vo.get("skipSprite", True))
                    clean_sprite_id = vo.get("useCleanSprite", "")
                    if vo.get("replaceText"):
                        text_en = vo["replaceText"]
                    replaced_vietnamese.append({"control": name, "ddj": ddj_raw, "replaceText": text_en, "cleanSprite": clean_sprite_id})

                cur_sec["controls"].append({
                    "name": name,
                    "cls": cur_ctrl["cls"],
                    "id": int(p.get("ID", ("INTEGER", "0"))[1] or 0),
                    "x": rect[0],
                    "y": rect[1],
                    "w": rect[2],
                    "h": rect[3],
                    "rectSource": rect_source,
                    "hidden": name in hidden_set,
                    "ddj": "" if skip_sprite else ddj_norm,
                    "skipSprite": skip_sprite,
                    "cleanSpriteId": clean_sprite_id,
                    "textKey": text_key,
                    "text": text_en,
                    "fontIndex": font_idx,
                    "fontSize": int(font_meta["px"]),
                    "fontColor": parse_color_hex(p.get("FontColor", ("COLOR", "255,255,255,255"))[1]),
                    "hAlign": int(p.get("HAlign", ("INTEGER", "0"))[1] or 0),
                    "vAlign": int(p.get("VAlign", ("INTEGER", "0"))[1] or 0),
                    "style": int(p.get("Style", ("INTEGER", "0"))[1] or 0),
                    "subSection": p.get("SubSection", ("STRING", ""))[1],
                    "uvLT": parse_point(p.get("UV_LT", ("POINT", "0,0"))[1]),
                    "uvRB": parse_point(p.get("UV_RB", ("POINT", "1,1"))[1]),
                })
                cur_ctrl = None
            else:
                cur_sec = None
            continue

        if cur_ctrl is not None and "=" in s:
            k, v = s.split("=", 1)
            key = k.strip()
            if key not in cur_ctrl["props"]:
                cur_ctrl["props"][key] = parse_typed_value(v)

    mob = scr_ovr.get("mobileLandscape1280x720", {})
    cam = scr_ovr.get("loginCamera", {})
    return {
        "screen": screen_key,
        "resinfoFile": os.path.basename(path),
        "baseWidth": int(scr_ovr.get("baseWidth", 1600)),
        "baseHeight": int(scr_ovr.get("baseHeight", 1200)),
        "touchMinPx": int(mob.get("touchMinPx", 48)),
        "defines": defines,
        "skippedCopyrightSprites": skipped_copyright,
        "replacedVietnameseSprites": replaced_vietnamese,
        "cameraOverride": cam,
        "mobile": mob,
        "sections": sections,
    }


def main() -> int:
    ap = argparse.ArgumentParser(description="Compile vSRO Media/resinfo/*.txt layouts into compact JSON.")
    ap.add_argument("--screen", action="append", default=[], help="Resinfo stem (e.g. pstitle). Defaults to pstitle.")
    ap.add_argument("--europe", action="store_true", help="Enable EUROPE_SYSTEM define.")
    ap.add_argument("--overrides", default=OVERRIDES_PATH)
    ap.add_argument("--out", required=True)
    args = ap.parse_args()

    screens = args.screen or ["pstitle"]
    overrides = json.load(open(args.overrides, encoding="utf-8"))
    textui = load_textui_en()
    defines = {"EUROPE_SYSTEM": bool(args.europe), "APPLY_GNGWC_SYSTEM_2007": False}

    compiled_screens = []
    for sk in screens:
        rp = os.path.join(RESINFO_DIR, f"{sk}.txt")
        if not os.path.isfile(rp):
            raise FileNotFoundError(f"Missing resinfo file: {rp}")
        compiled_screens.append(parse_resinfo_file(rp, defines, textui, overrides, sk))

    payload = {
        "version": 49,
        "priority": "Media/resinfo/*.txt",
        "fontNote": overrides.get("fontLicenseNote", {}),
        "screens": compiled_screens,
    }
    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    with open(args.out, "w", encoding="utf-8") as f:
        json.dump(payload, f, indent=2, ensure_ascii=False)

    total_ctrls = sum(len(sec["controls"]) for sc in compiled_screens for sec in sc["sections"])
    total_cp = sum(len(sc["skippedCopyrightSprites"]) for sc in compiled_screens)
    total_vn = sum(len(sc["replacedVietnameseSprites"]) for sc in compiled_screens)
    print(f"COMPILED {len(compiled_screens)} screen(s), {total_ctrls} controls -> {args.out} ({os.path.getsize(args.out):,} B)")
    print(f"  skippedCopyrightSprites={total_cp}, replacedVietnameseSprites={total_vn}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
