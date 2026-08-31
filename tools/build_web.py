#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""검키우기_웹판.html 을 다시 만든다.

  python tools/build_web.py

읽는 곳 : Sword/Assets/Resources/Tables/*.csv  (정본)
          Sword/Assets/Resources/Sprites/**    (정본)
쓰는 곳 : 검키우기_웹판.html

템플릿은 tools/web_template.html 이고, 그 안의 두 줄
  /*__DATA__*/   ← CSV 를 옮긴 자바스크립트 객체
  /*__ART__*/    ← 스프라이트를 줄여 data: URI 로 박은 것
만 갈아 끼운다. 화면·연출을 고칠 때는 템플릿을 고치고 이 스크립트를 다시 돌린다.

CSV 를 고친 뒤 이 스크립트를 돌리지 않으면 웹판은 옛 수치로 돈다.
"""

import base64
import csv
import io
import json
import os
import sys

try:
    from PIL import Image
except ImportError:
    sys.exit("Pillow 가 필요하다:  python -m pip install pillow")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TABLES = os.path.join(ROOT, "Sword", "Assets", "Resources", "Tables")
SPRITES = os.path.join(ROOT, "Sword", "Assets", "Resources", "Sprites")
TEMPLATE = os.path.join(ROOT, "tools", "web_template.html")
OUT = os.path.join(ROOT, "검키우기_웹판.html")

# 줄이는 크기. 기기 화면이 378px 라 2배까지만 실으면 충분하다.
BG_WIDTH = 400          # 배경   1280x2160 → 400x675  (JPEG)
BG_QUALITY = 72
MON_WIDTH = 200         # 몬스터  512x512  → 200x200  (PNG)
SWORD_WIDTH = 220       # 검     512x1024 → 220x440  (PNG)
UI_WIDTH = 64           # 아이콘  96x96    →  64x64   (PNG)

UI_NAMES = ["Attack", "Cri_Rate", "Cri_Damage", "Attack_Speed", "Scroll", "Timer", "Fail"]

warnings = []


def warn(msg):
    warnings.append(msg)
    print("  주의: " + msg)


# ────────────────────────────────────────────────────────────── 테이블

def read_csv(name):
    """BOM 제거 · 전 필드 Trim. Csv.cs 와 같은 규칙."""
    path = os.path.join(TABLES, name)
    with open(path, encoding="utf-8-sig", newline="") as f:
        rows = list(csv.DictReader(f))
    return [{(k or "").strip(): (v or "").strip() for k, v in r.items()} for r in rows]


def build_data():
    base_rows = read_csv("Base.csv")
    if len(base_rows) != 1:
        warn("Base.csv 가 %d 행이다. 1 행이어야 한다" % len(base_rows))
    b = base_rows[0]
    base = {
        "atk": int(b["Stat_Attack"]),
        "cri": int(b["Stat_Cri_Rate"]),
        "crd": int(b["Stat_Cri_Damage"]),
        "spd": int(b["Stat_Attack_Speed"]),
        "capCri": int(b["Cap_Cri_Rate"]),
        "capSpd": int(b["Cap_Attack_Speed"]),
        "breakFail": int(b["Break_Fail_Cnt"]),
        "offMax": int(b["Off_Max_Sec"]),
    }

    # Enchant — 스탯별 100 단위 구간. [값, 하락값, 성공률, 하락률, 필요 주문서]
    stat_order = ["Attack", "Cri_Rate", "Cri_Damage", "Attack_Speed"]
    buckets = {s: {} for s in stat_order}
    for r in read_csv("Enchant.csv"):
        stat = r["Stat"]
        if stat not in buckets:
            warn("Enchant.csv 에 모르는 Stat: %r" % stat)
            continue
        start = int(r["Start_Lv"])
        if start % 100:
            warn("Enchant Start_Lv %d 가 100 단위가 아니다" % start)
        buckets[stat][start // 100] = [
            int(r["Enchant_Value"]), int(r["Enchant_Down_Value"]),
            int(r["Suc_Rate"]), int(r["Down_Rate"]), int(r["Need_Cnt"]),
        ]
    enchant = []
    for s in stat_order:
        keys = sorted(buckets[s])
        if keys != list(range(len(keys))):
            warn("Enchant %s 구간이 이어지지 않는다" % s)
        enchant.append([buckets[s][k] for k in keys])

    monster = {}
    for r in read_csv("Monster.csv"):
        monster[r["Index"]] = {
            "t": int(r["Monster_Type"]), "n": r["Monster_Name"],
            "img": r["Monster_Image"],
            "hp": float(r["Monster_Hp"]), "df": float(r["Monster_Def"]),
        }

    stage_rows = read_csv("Stage.csv")
    first_index = int(stage_rows[0]["Index"])
    stage = []
    for i, r in enumerate(stage_rows):
        idx = int(r["Index"])
        if idx != first_index + i:
            warn("Stage Index 가 1 씩 이어지지 않는다: %d 행에서 %d" % (i + 1, idx))
        bg = r["Bg_img"]
        if not bg.startswith("Bg_"):
            warn("Stage %d 의 Bg_img 가 Bg_N 꼴이 아니다: %r" % (idx, bg))
        ids = [int(r["Monster_%02d_Id" % s]) for s in range(1, 6)]
        hps = [float(r["Monster_%02d_Hp" % s]) for s in range(1, 6)]
        dfs = [float(r["Monster_%02d_Def" % s]) for s in range(1, 6)]
        # 웹판은 일반 몬스터 배율을 하나로 접어 쓴다. 슬롯마다 다르면 그게 안 통한다.
        if len(set(hps)) > 1 or len(set(dfs)) > 1:
            warn("Stage %d 의 슬롯별 몬스터 배율이 서로 다르다 — 웹판은 슬롯 1 값만 쓴다" % idx)
        for mid in ids + [int(r["Boss_Id"])]:
            if mid != 0 and str(mid) not in monster:
                warn("Stage %d 가 없는 몬스터 %d 를 가리킨다" % (idx, mid))
        stage.append([
            int(bg[3:]), float(r["Touch_Scroll"]), float(r["Off_Scroll"]),
            float(r["Off_Delay"]), float(r["Limit"]),
            ids[0], ids[1], ids[2], ids[3], ids[4], int(r["Boss_Id"]),
            hps[0], dfs[0], float(r["Boss_Hp"]), float(r["Boss_Def"]),
        ])

    sword = []
    for r in read_csv("Sword_Image.csv"):
        sword.append([int(r["Total_Enchant_01"]), int(r["Total_Enchant_02"]), r["Image"]])

    return {
        "base": base, "enchant": enchant, "monster": monster,
        "firstIndex": first_index, "stage": stage, "sword": sword,
    }


# ────────────────────────────────────────────────────────────── 그림

def load(path):
    im = Image.open(path)
    return im.convert("RGBA")


def fit(im, width):
    h = max(1, round(im.height * width / im.width))
    return im.resize((width, h), Image.LANCZOS)


def as_jpeg(im, width, quality):
    im = fit(im, width).convert("RGB")
    buf = io.BytesIO()
    im.save(buf, "JPEG", quality=quality, optimize=True, progressive=True)
    return "data:image/jpeg;base64," + base64.b64encode(buf.getvalue()).decode("ascii")


def as_png(im, width):
    """알파를 살린 채 색을 줄인다. 알파는 팔레트로 못 넣으므로 RGB만 양자화한다."""
    im = fit(im, width)
    alpha = im.getchannel("A")
    rgb = im.convert("RGB").quantize(colors=64, method=Image.MEDIANCUT, dither=Image.NONE)
    out = rgb.convert("RGBA")
    out.putalpha(alpha)
    buf = io.BytesIO()
    out.save(buf, "PNG", optimize=True)
    return "data:image/png;base64," + base64.b64encode(buf.getvalue()).decode("ascii")


def build_art(data):
    art = {"bg": {}, "mon": {}, "sword": {}, "ui": {}}

    used_bg = sorted({row[0] for row in data["stage"]})
    for n in used_bg:
        p = os.path.join(SPRITES, "Bg", "Bg_%d.png" % n)
        if not os.path.exists(p):
            warn("배경 없음: Bg_%d.png" % n)
            continue
        art["bg"][str(n)] = as_jpeg(load(p), BG_WIDTH, BG_QUALITY)

    for m in data["monster"].values():
        name = m["img"]
        p = os.path.join(SPRITES, "Monster", name + ".png")
        if not os.path.exists(p):
            warn("몬스터 그림 없음: %s.png" % name)
            continue
        art["mon"][name] = as_png(load(p), MON_WIDTH)

    for row in data["sword"]:
        name = row[2]
        p = os.path.join(SPRITES, "Sword", name + ".png")
        if not os.path.exists(p):
            warn("검 그림 없음: %s.png" % name)
            continue
        im = load(p)
        # 예전에는 여기서 구워진 격자를 flood fill 로 걷어냈다. 2026-08-28 에
        # 원본이 투명하게 다시 들어와서 그 우회를 걷어냈다. 혹시 되돌아가면 알린다.
        corners = [im.getpixel(c)[3] for c in
                   [(0, 0), (im.width - 1, 0), (0, im.height - 1), (im.width - 1, im.height - 1)]]
        if any(a > 8 for a in corners):
            warn("%s 의 네 귀퉁이가 불투명하다 — 격자가 다시 구워진 것 같다" % name)
        art["sword"][name] = as_png(im, SWORD_WIDTH)

    for name in UI_NAMES:
        p = os.path.join(SPRITES, "UI", name + ".png")
        if not os.path.exists(p):
            warn("UI 아이콘 없음: %s.png" % name)
            continue
        art["ui"][name] = as_png(load(p), UI_WIDTH)

    return art


# ────────────────────────────────────────────────────────────── 조립

def main():
    print("테이블 읽는 중 …")
    data = build_data()
    print("  스테이지 %d · 몬스터 %d · 검 %d · 파괴 실패 %d 회"
          % (len(data["stage"]), len(data["monster"]), len(data["sword"]), data["base"]["breakFail"]))

    print("그림 줄이는 중 …")
    art = build_art(data)
    print("  배경 %d · 몬스터 %d · 검 %d · UI %d"
          % (len(art["bg"]), len(art["mon"]), len(art["sword"]), len(art["ui"])))

    with open(TEMPLATE, encoding="utf-8") as f:
        html = f.read()
    for marker in ("/*__DATA__*/", "/*__ART__*/"):
        if marker not in html:
            sys.exit("템플릿에 %s 가 없다" % marker)

    dump = lambda o: json.dumps(o, ensure_ascii=False, separators=(",", ":"))
    html = html.replace("/*__DATA__*/", "const DATA = " + dump(data) + ";")
    html = html.replace("/*__ART__*/", "const ART = " + dump(art) + ";")

    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write(html)

    size = os.path.getsize(OUT)
    print("\n%s — %.1f MB" % (os.path.basename(OUT), size / 1024 / 1024))
    if warnings:
        print("주의 %d 건 (위 참고)" % len(warnings))
    else:
        print("주의 없음")


if __name__ == "__main__":
    main()
