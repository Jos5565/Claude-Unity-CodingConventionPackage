#!/usr/bin/env python3
"""figma-serializer.js 결과(data 객체)를 Claude Code 세션 기록에서 찾아 node.json으로 저장.

결과 JSON을 다시 타이핑하지 않기 위한 도구. 세션 기록은 Claude Code 설정 폴더(CLAUDE_CONFIG_DIR, 기본 ~/.claude)의
projects/*/<세션>.jsonl(서브에이전트 기록, 큰 결과 파일 포함)이며, 최근 수정된 기록부터 찾는다. 찾지 못하면 결과 data를 직접 node.json으로 저장한다.

사용: python3 -I save-figma-result.py <노드 ID> <저장 폴더>
예:   python3 -I save-figma-result.py 123:456 <Unity 프로젝트>/Temp/UnityConvFigma/123-456
"""
import glob
import json
import os
import sys


def find_result(node_id):
    config = os.environ.get('CLAUDE_CONFIG_DIR') or os.path.expanduser('~/.claude')
    # 서브에이전트 기록(<세션>/subagents/*.jsonl), 큰 결과 파일(<세션>/tool-results/*.txt)까지 찾는다
    patterns = ['*.jsonl', '*/subagents/*.jsonl', '*/tool-results/*.txt']
    files = []
    for pattern in patterns:
        files.extend(glob.glob(os.path.join(config, 'projects', '*', pattern)))
    files = sorted(files, key=os.path.getmtime, reverse=True)[:20]
    marker = '"nodeId":"%s"' % node_id
    decoder = json.JSONDecoder()
    found = None

    def walk(value):
        nonlocal found
        if isinstance(value, str):
            start = value.find('{"nodeCount"')
            if start >= 0 and marker in value and '"format":"uc1"' in value:
                try:
                    result, _ = decoder.raw_decode(value[start:])
                    if 'data' in result:
                        found = result['data']
                except ValueError:
                    pass
        elif isinstance(value, dict):
            for item in value.values():
                walk(item)
        elif isinstance(value, list):
            for item in value:
                walk(item)

    for path in files:
        with open(path, encoding='utf-8') as f:
            for line in f:
                if marker in line.replace('\\"', '"'):
                    try:
                        walk(json.loads(line))
                    except ValueError:
                        pass
        if found is not None:
            return found
    return None


def main():
    if len(sys.argv) != 3:
        print(__doc__)
        return 2
    node_id, folder = sys.argv[1], sys.argv[2]
    data = find_result(node_id)
    if data is None:
        print('세션 기록에서 %s 결과를 찾지 못했습니다. 결과 data를 직접 node.json으로 저장하세요.' % node_id)
        return 1
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, 'node.json')
    with open(path, 'w', encoding='utf-8') as f:
        json.dump(data, f, ensure_ascii=False)
    print('saved %s (%d bytes)' % (path, os.path.getsize(path)))
    return 0


if __name__ == '__main__':
    sys.exit(main())
