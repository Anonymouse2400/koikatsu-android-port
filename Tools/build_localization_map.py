#!/usr/bin/env python3
"""Build the runtime Japanese-to-Chinese override table.

The large translation file used by the static bundle patcher is deliberately
not bundled into the APK.  This script selects:

* every string that the static patcher could not translate, and
* short UI strings plus Japanese string literals that exist in the C# source.

The result is a small UTF-8 tab-separated asset.  The runtime component in
StaticChineseCompat uses it as a last line of defence for text created after a
scene has loaded.  The audit script fails a build if a text field needs a key
that is absent from this file.
"""

from __future__ import annotations

import argparse
import json
import os
import re
import sys

KANA = re.compile(r"[\u3040-\u30ff]")
CS_LITERAL = re.compile(r'"((?:[^"\\]|\\.){1,600})"')

# Terms that occur inside otherwise translated sentences.  They are emitted
# with an @inline marker so the C# runtime and the build audit share exactly
# the same table.
INLINE = {
    "ウムヤー": "恋人",
    "だからよー": "是啊",
    "かなさんどー": "爱你哟",
    "ちばりよー": "加油哟",
    "ゆんたく": "闲聊",
    "てーげー": "差不多",
    "あがっ": "啊痛",
    "はいさい": "海赛",
    "はいたい": "海泰",
    "キジムナー": "木精灵",
    "ぜんざい": "善哉",
    "サンニン": "月桃",
    "ウムイ": "思念",
    "オモイ": "思念",
    "想い": "思念",
    "小ヨ": "小夜",
    "大好き": "最喜欢",
    "たにゅ": "小不点",
    "こそばい": "痒痒",
    "ー": "～",
    "です": "啦",
}


def read_dict(path: str) -> dict[str, str]:
    out: dict[str, str] = {}
    with open(path, encoding="utf-8", errors="replace") as fh:
        for line in fh:
            line = line.rstrip("\n")
            if "=" not in line:
                continue
            key, value = line.split("=", 1)
            if key and value and value != key:
                out.setdefault(key, value)
    return out


def read_tsv(path: str) -> dict[str, str]:
    out: dict[str, str] = {}
    with open(path, encoding="utf-8", errors="replace") as fh:
        for line in fh:
            line = line.rstrip("\n")
            if not line:
                continue
            try:
                key, value = line.split("\t", 1)
                key = json.loads(key)
                value = json.loads(value)
            except Exception:
                continue
            if key and value and value != key:
                out.setdefault(key, value)
    return out


def unescape_csharp(value: str) -> str:
    out: list[str] = []
    i = 0
    while i < len(value):
        ch = value[i]
        if ch != "\\" or i + 1 >= len(value):
            out.append(ch)
            i += 1
            continue
        nxt = value[i + 1]
        simple = {
            "n": "\n",
            "r": "\r",
            "t": "\t",
            "\"": '"',
            "\\": "\\",
            "0": "\0",
        }
        if nxt in simple:
            out.append(simple[nxt])
            i += 2
            continue
        if nxt == "u" and i + 5 < len(value):
            try:
                out.append(chr(int(value[i + 2:i + 6], 16)))
                i += 6
                continue
            except ValueError:
                pass
        out.append(nxt)
        i += 2
    return "".join(out)


def csharp_literals(root: str) -> set[str]:
    found: set[str] = set()
    for dirpath, _, filenames in os.walk(root):
        for filename in filenames:
            if not filename.endswith(".cs"):
                continue
            path = os.path.join(dirpath, filename)
            with open(path, encoding="utf-8", errors="ignore") as fh:
                for line in fh:
                    if not KANA.search(line):
                        continue
                    for match in CS_LITERAL.finditer(line):
                        value = unescape_csharp(match.group(1))
                        if KANA.search(value):
                            found.add(value)
    return found


def escape(value: str) -> str:
    return (value.replace("\\", "\\\\")
                 .replace("\t", "\\t")
                 .replace("\r", "\\r")
                 .replace("\n", "\\n"))


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--dict", required=True, help="zh_translations_final.txt")
    parser.add_argument("--static", required=True, help="static_text_zh.tsv")
    parser.add_argument("--project-scripts", required=True)
    parser.add_argument("--out", required=True)
    parser.add_argument("--max-short", type=int, default=12)
    args = parser.parse_args()

    full = read_dict(args.dict)
    selected = read_tsv(args.static)
    literals = csharp_literals(args.project_scripts)

    for key, value in full.items():
        if not KANA.search(key) or not value or value == key:
            continue
        if len(key) <= args.max_short or key in literals:
            selected.setdefault(key, value)

    for key in literals:
        value = full.get(key)
        if value and value != key:
            selected.setdefault(key, value)

    # A few core labels are used before the external data bundle is ready.
    manual = {
        "なし": "无",
        "髪": "头发",
        "頭": "头部",
        "顔": "脸部",
        "首": "颈部",
        "胴": "躯干",
        "腰": "腰部",
        "脚": "腿部",
        "腕": "手臂",
        "手": "手部",
        "股間周り": "裆部周围",
        "戻る": "返回",
        "決定": "确定",
        "保存": "保存",
        "読込": "读取",
        "キャンセル": "取消",
        "カメラ": "相机",
        "アニメ": "动画",
        "デフォルト": "默认",
        "パターン": "模式",
    }
    selected.update(manual)

    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    with open(args.out, "w", encoding="utf-8", newline="\n") as fh:
        fh.write("#KKS_JA_ZH_RUNTIME\t1\n")
        for source in sorted(INLINE, key=lambda item: (-len(item), item)):
            fh.write("@inline\t" + escape(source) + "\t" + escape(INLINE[source]) + "\n")
        for key in sorted(selected):
            fh.write(escape(key) + "\t" + escape(selected[key]) + "\n")

    size = os.path.getsize(args.out)
    print("runtime translations:", len(selected), "bytes:", size, "out:", args.out)
    print("csharp literals:", len(literals), "short dictionary entries:", sum(
        1 for key in full if KANA.search(key) and len(key) <= args.max_short))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
