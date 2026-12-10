#!/usr/bin/env python3
"""Fail when a user-facing Japanese string has no runtime translation.

This is intentionally a build gate rather than a one-off report.  It scans
scene/prefab YAML text fields and the small UI/data bundles that are loaded
before or outside the normal localization table.
"""

from __future__ import annotations

import argparse
import json
import os
import re
import sys

KANA = re.compile(r"[\u3040-\u30fa\u30fc-\u30ff\u31f0-\u31ff]")
TEXT_LINE = re.compile(r"^\s*(?:-\s+)?(?:m_Text|m_text|_text|text):\s*(.+?)\s*$")
WS = " \t\r\n\u3000"


def unescape(value: str) -> str:
    out = []
    i = 0
    while i < len(value):
        ch = value[i]
        if ch != "\\" or i + 1 >= len(value):
            out.append(ch)
            i += 1
            continue
        nxt = value[i + 1]
        if nxt == "n":
            out.append("\n")
        elif nxt == "r":
            out.append("\r")
        elif nxt == "t":
            out.append("\t")
        elif nxt == "\\":
            out.append("\\")
        else:
            out.append(nxt)
        i += 2
    return "".join(out)


def load_map(path: str) -> tuple[set[str], list[tuple[str, str]]]:
    keys = set()
    inline: list[tuple[str, str]] = []
    with open(path, encoding="utf-8", errors="replace") as fh:
        for line in fh:
            if not line or line.startswith("#"):
                continue
            line = line.rstrip("\n")
            if line.startswith("@inline\t"):
                parts = line.split("\t")
                if len(parts) >= 3:
                    inline.append((unescape(parts[1]), unescape(parts[2])))
                continue
            if "\t" not in line:
                continue
            key, _ = line.split("\t", 1)
            keys.add(unescape(key))
    inline.sort(key=lambda item: -len(item[0]))
    return keys, inline


def normalize_path(path: str) -> str:
    return re.sub(r"\[\d+\]", "[]", path)


def candidate(path: str) -> bool:
    p = normalize_path(path)
    if p in (".m_text", ".m_Text"):
        return True
    if p.endswith(".param[].text") or p.endswith(".param[].Text"):
        return True
    if p.endswith(".param[].name") or p.endswith(".param[].Name"):
        return True
    if p.endswith(".param[].data[].info[].word"):
        return True
    for suffix in (
        ".param[].ShowName", ".param[].DisplayName", ".param[].MapName",
        ".param[].mapName", ".param[].Place", ".param[].Explan",
        ".param[].Personality", ".param[].personality[]",
        ".Patterns[].Name", ".param[].title", ".Comment",
        ".selectionTitleLabels[]", "._title", "._names[]",
        ".param[].supplement", ".param[].NumText",
        ".param[].voiceAssets[].voice", ".m_Clips[].m_DisplayName",
    ):
        if p.endswith(suffix):
            return True
    return False


def strip_tags(value: str) -> str:
    return re.sub(r"<[^>]*>", "", value)


def display_value(value: str, inline: list[tuple[str, str]]) -> str:
    # These are replaced by CommandController with the player/heroine name.
    # They must be preserved verbatim, not translated.
    value = value.replace("[Hあだ名]", "").replace("[Pあだ名]", "")
    value = value.replace("・", "")
    for source, target in inline:
        value = value.replace(source, target)
    return value


def covered(value: str, keys: set[str]) -> bool:
    if value in keys:
        return True
    trimmed = value.strip(WS)
    if trimmed in keys:
        return True
    plain = strip_tags(value).strip(WS)
    return plain in keys


def yaml_text(path: str, inline: list[tuple[str, str]]) -> list[tuple[str, str, int]]:
    found = []
    with open(path, encoding="utf-8", errors="ignore") as fh:
        for lineno, line in enumerate(fh, 1):
            match = TEXT_LINE.match(line)
            if not match:
                continue
            raw = match.group(1).strip()
            if raw.startswith('"') and raw.endswith('"'):
                try:
                    value = json.loads(raw)
                except Exception:
                    value = raw[1:-1]
            elif raw.startswith("'") and raw.endswith("'"):
                value = raw[1:-1].replace("''", "'")
            else:
                value = raw
            if KANA.search(display_value(value, inline)):
                found.append((path, value, lineno))
    return found


def scan_project(project: str, inline: list[tuple[str, str]]) -> list[tuple[str, str, int]]:
    roots = [
        os.path.join(project, "Assets", "Scenes"),
        os.path.join(project, "Assets", "GameObject"),
        os.path.join(project, "Assets", "Resources"),
    ]
    out = []
    for root in roots:
        if not os.path.isdir(root):
            continue
        for dirpath, _, filenames in os.walk(root):
            for filename in filenames:
                if not filename.endswith((".unity", ".prefab", ".asset")):
                    continue
                out.extend(yaml_text(os.path.join(dirpath, filename), inline))
    return out


def scan_bundle(path: str, keys: set[str], inline: list[tuple[str, str]]) -> list[tuple[str, str, str]]:
    import UnityPy

    out = []
    env = UnityPy.load(path)
    for obj in env.objects:
        if obj.type.name != "MonoBehaviour":
            continue
        try:
            tree = obj.read_typetree()
        except Exception:
            continue

        def walk(value, field_path):
            if isinstance(value, str):
                if candidate(field_path) and KANA.search(display_value(value, inline)) and not covered(value, keys):
                    out.append((path, field_path, value))
            elif isinstance(value, dict):
                for key, child in value.items():
                    if key in ("m_Script", "m_GameObject", "m_FileID", "m_PathID"):
                        continue
                    walk(child, field_path + "." + str(key))
            elif isinstance(value, list):
                for index, child in enumerate(value):
                    walk(child, field_path + "[" + str(index) + "]")

        walk(tree, "")
    return out


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--project", required=True)
    parser.add_argument("--map", required=True)
    parser.add_argument("--data", help="root containing optional .unity3d bundles")
    parser.add_argument("--bundle-list", help="optional relative paths of data bundles to scan")
    parser.add_argument("--report", required=True)
    parser.add_argument("--fail", action="store_true")
    args = parser.parse_args()

    keys, inline = load_map(args.map)
    if len(keys) < 1000:
        print("translation map is too small:", len(keys), file=sys.stderr)
        return 2

    findings = [("PROJECT", path, str(line), value) for path, value, line in scan_project(args.project, inline)]
    bundle_count = 0
    if args.data:
        bundle_paths = []
        if args.bundle_list:
            with open(args.bundle_list, encoding="utf-8") as fh:
                for line in fh:
                    line = line.strip()
                    if line and not line.startswith("#"):
                        bundle_paths.append(os.path.join(args.data, line))
        else:
            bundle_roots = [
                "custom", "ui", "etcetra", "list", "shortcut", "communication",
                "esthetic", "network", "twoshot", "map/list", "map/datepoint",
                "map/areastatepoint", "map/actionpoint", "map/waitpoint",
            ]
            for relative in bundle_roots:
                root = os.path.join(args.data, relative)
                if not os.path.isdir(root):
                    continue
                for dirpath, _, filenames in os.walk(root):
                    for filename in sorted(filenames):
                        if filename.endswith((".unity3d", ".ab")):
                            bundle_paths.append(os.path.join(dirpath, filename))

        for path in bundle_paths:
            bundle_count += 1
            try:
                for finding in scan_bundle(path, keys, inline):
                    findings.append(("BUNDLE",) + finding)
            except Exception as exc:
                findings.append(("ERROR", path, type(exc).__name__, str(exc)))

    os.makedirs(os.path.dirname(args.report), exist_ok=True)
    with open(args.report, "w", encoding="utf-8") as fh:
        for kind, path, field, value in findings:
            fh.write(json.dumps({
                "kind": kind,
                "path": path,
                "field": field,
                "value": value,
            }, ensure_ascii=False) + "\n")

    print("localization keys:", len(keys))
    print("bundles scanned:", bundle_count)
    print("untranslated findings:", len(findings))
    print("report:", args.report)
    if findings and args.fail:
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
