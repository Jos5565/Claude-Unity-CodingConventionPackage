// Figma MCP use_figma용 읽기 전용 스크립트: 노드를 PNG로 내보내 base64로 돌려줌
// download_assets가 받지 못하는 인스턴스 하위 노드 ID(I123:4;5:6)의 아이콘, 선처럼 작은 이미지에만 쓴다 (합계 40KB 이하)
// 사용: IDS에 FigmaClaudeImport.Prepare가 [필요]로 알려준 노드 ID를 넣고 실행 → 각 png를 base64 -d로 renders/<파일 이름>.png에 저장
const IDS = ['I0:0;0:0'];
const SCALE = 2;
const MAX_BYTES = 40000;

const B64 = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/';
function b64(bytes) {
  let s = '';
  for (let i = 0; i < bytes.length; i += 3) {
    const a = bytes[i], b = bytes[i + 1], c = bytes[i + 2];
    s += B64[a >> 2] + B64[((a & 3) << 4) | ((b ?? 0) >> 4)] + (b === undefined ? '=' : B64[((b & 15) << 2) | ((c ?? 0) >> 6)]) + (c === undefined ? '=' : B64[c & 63]);
  }
  return s;
}
const out = [];
let total = 0;
for (const id of IDS) {
  const n = await figma.getNodeByIdAsync(id);
  if (!n || !('exportAsync' in n)) { out.push({ id, error: 'notFound' }); continue; }
  const bytes = await n.exportAsync({ format: 'PNG', constraint: { type: 'SCALE', value: SCALE } });
  total += bytes.length;
  if (total > MAX_BYTES) { out.push({ id, error: 'budget', bytes: bytes.length }); continue; }
  out.push({ id, file: id.replace(/:/g, '-').replace(/;/g, '_') + '.png', bytes: bytes.length, png: b64(bytes) });
}
return { exports: out };
