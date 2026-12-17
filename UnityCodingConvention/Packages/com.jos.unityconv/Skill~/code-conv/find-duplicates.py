#!/usr/bin/env python3
"""code-conv 4절 8단계 중복 점검: 본문이 같은 메서드를 파일 사이에서 찾는다.

이름만 같은 메서드(GetRow, SetTable 등)는 내용이 달라 후보가 너무 많다.
공백을 무시하고 시그니처와 본문이 모두 같은 메서드만 묶어 보여 준다.

사용: python3 find-duplicates.py <스크립트 폴더> [최소 개수(기본 2)]
예:   python3 find-duplicates.py Assets/<프로젝트 폴더>/Scripts
"""
import collections
import os
import re
import sys

# Unity, UIBase 수명 주기처럼 같은 본문이 자연스러운 메서드는 뺀다
SKIP_NAMES = {
    "Awake", "Start", "OnEnable", "OnDisable", "OnDestroy", "Update",
    "OnOpened", "OnClosed", "OnInitialize", "SetData", "ResetView",
}

METHOD = re.compile(
    r"\n(?P<indent>[ \t]+)(?:public|private|protected|internal)(?P<static> static)?(?: override| virtual)?"
    r" (?P<type>[\w<>\[\], ]+?) (?P<name>\w+)\((?P<params>[^)]*)\)\s*\n(?P=indent)\{\n(?P<body>.*?)\n(?P=indent)\}",
    re.S,
)


def get_layer(path):
    """Data / UI / Manager / Network 등 폴더 이름 (보고에서 어디로 옮길지 판단용)"""
    parts = path.replace("\\", "/").split("/")
    return parts[-2] if len(parts) > 1 else ""


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        return 1
    root = sys.argv[1]
    min_count = int(sys.argv[2]) if len(sys.argv) > 2 else 2

    groups = collections.defaultdict(list)
    for folder, _, files in os.walk(root):
        for file_name in files:
            if not file_name.endswith(".cs"):
                continue
            path = os.path.join(folder, file_name)
            with open(path, encoding="utf-8") as source:
                text = source.read()
            for match in METHOD.finditer(text):
                name = match.group("name")
                if name in SKIP_NAMES:
                    continue
                body = re.sub(r"\s+", " ", match.group("body")).strip()
                params = re.sub(r"\s+", " ", match.group("params")).strip()
                key = (name, match.group("type").strip(), params, body)
                groups[key].append(path)

    found = [(key, paths) for key, paths in groups.items() if len(set(paths)) >= min_count]
    found.sort(key=lambda item: -len(item[1]))
    for (name, return_type, params, body), paths in found:
        layers = sorted({get_layer(path) for path in paths})
        print(f"{len(paths)}x {return_type} {name}({params})  [{', '.join(layers)}]")
        for path in paths:
            print(f"    {os.path.relpath(path, root)}")
        print(f"    본문: {body[:160]}")
    if not found:
        print("본문이 같은 메서드 없음")
    return 0


if __name__ == "__main__":
    sys.exit(main())
