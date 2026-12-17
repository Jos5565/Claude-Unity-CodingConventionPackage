// Figma MCP use_figma용 읽기 전용 스크립트: 노드를 UnityConv 가져오기 압축 형식(uc1)으로 직렬화
// 사용: 아래 3개 상수를 바꿔 use_figma code 앞부분에 그대로 넣는다 (응답 제한 64KB)
//   ROOT_ID  가져올 노드 ID (예: '123:456')
//   COLLAPSE 같은 구조의 형제가 3개 이상이면 첫 번째만 남김 (막대, 표 행처럼 SetData에서 생성할 반복 요소), x = 원래 개수
//   PART     결과가 64KB를 넘으면 0부터 나눠 받음 (parts 확인), 받은 text를 이어 붙여 node.json으로 저장
const ROOT_ID = '0:0';
const COLLAPSE = true;
const PART = 0;
const CHUNK = 60000;

const r1 = v => Math.round(v * 10) / 10;
const H = { MIN: 'LEFT', MAX: 'RIGHT', CENTER: 'CENTER', STRETCH: 'LEFT_RIGHT', SCALE: 'SCALE' };
const V = { MIN: 'TOP', MAX: 'BOTTOM', CENTER: 'CENTER', STRETCH: 'TOP_BOTTOM', SCALE: 'SCALE' };
const VECTOR_TYPES = ['VECTOR', 'BOOLEAN_OPERATION', 'LINE', 'STAR', 'POLYGON', 'REGULAR_POLYGON', 'ELLIPSE'];
const styles = [], styleKeys = {}, paints = [], paintKeys = {};
const intern = (list, keys, value) => { const k = JSON.stringify(value); if (!(k in keys)) { keys[k] = list.length; list.push(value); } return keys[k]; };
let originX = 0, originY = 0, count = 0, collapsed = 0;
const rect = b => b ? [r1(b.x - originX), r1(b.y - originY), r1(b.width), r1(b.height)] : null;

function toPaints(list) {
  if (!list || list === figma.mixed) return [];
  return list.map(p => {
    const o = { type: p.type };
    if (p.visible === false) o.visible = false;
    if (p.opacity !== undefined && p.opacity !== 1) o.opacity = Math.round(p.opacity * 100) / 100;
    if (p.type === 'SOLID') o.color = { r: Math.round(p.color.r * 1000) / 1000, g: Math.round(p.color.g * 1000) / 1000, b: Math.round(p.color.b * 1000) / 1000, a: 1 };
    if (p.type === 'IMAGE') o.imageRef = p.imageHash;
    if (p.type.startsWith('GRADIENT')) o.gradientStops = p.gradientStops.map(s => ({ position: r1(s.position), color: { r: s.color.r, g: s.color.g, b: s.color.b, a: s.color.a } }));
    return o;
  });
}

function textStyle(n) {
  const segs = n.getStyledTextSegments(['fontName', 'fontSize', 'fontWeight', 'fills', 'letterSpacing', 'lineHeight', 'textCase', 'textDecoration']);
  let best = segs[0];
  for (const s of segs) if (s.end - s.start > best.end - best.start) best = s;
  const st = { fontFamily: best.fontName.family, fontStyle: best.fontName.style, fontWeight: best.fontWeight, fontSize: best.fontSize, textAlignHorizontal: n.textAlignHorizontal, textAlignVertical: n.textAlignVertical, textAutoResize: n.textAutoResize };
  if (/italic/i.test(best.fontName.style)) st.italic = true;
  const ls = best.letterSpacing;
  if (ls && ls.value) st.letterSpacing = r1(ls.unit === 'PERCENT' ? ls.value / 100 * best.fontSize : ls.value);
  const lh = best.lineHeight;
  if (lh && lh.unit === 'PIXELS') st.lineHeightPx = r1(lh.value);
  if (lh && lh.unit === 'PERCENT') st.lineHeightPx = r1(lh.value / 100 * best.fontSize);
  if (best.textCase && best.textCase !== 'ORIGINAL') st.textCase = best.textCase;
  if (best.textDecoration && best.textDecoration !== 'NONE') st.textDecoration = best.textDecoration;
  return { style: st, fills: toPaints(best.fills) };
}

function ser(n) {
  count++;
  const o = { i: n.id, n: n.name, t: n.type };
  if (n.visible === false) o.v = 0;
  if ('opacity' in n && n.opacity !== 1) o.o = Math.round(n.opacity * 100) / 100;
  if ('rotation' in n && Math.abs(n.rotation) > 0.01) o.r = Math.round(n.rotation * Math.PI / 180 * 1000) / 1000;
  o.b = rect(n.absoluteBoundingBox);
  if (VECTOR_TYPES.includes(n.type) && n.absoluteRenderBounds) o.rb = rect(n.absoluteRenderBounds);
  if ('constraints' in n && n.constraints) {
    const h = H[n.constraints.horizontal] || 'LEFT', v = V[n.constraints.vertical] || 'TOP';
    if (h !== 'LEFT' || v !== 'TOP') o.k = [h, v];
  }
  if ('layoutPositioning' in n && n.layoutPositioning === 'ABSOLUTE') o.lp = 1;
  if ('layoutSizingHorizontal' in n && n.layoutSizingHorizontal !== 'FIXED') o.sh = n.layoutSizingHorizontal;
  if ('layoutSizingVertical' in n && n.layoutSizingVertical !== 'FIXED') o.sv = n.layoutSizingVertical;
  if ('layoutMode' in n && n.layoutMode !== 'NONE') o.lm = n.layoutMode;
  if ('clipsContent' in n && n.clipsContent) o.cl = 1;
  if (n.type === 'TEXT') {
    o.c = n.characters;
    const t = textStyle(n);
    o.s = intern(styles, styleKeys, t.style);
    if (t.fills.length) o.f = intern(paints, paintKeys, t.fills);
  } else if ('fills' in n) {
    const f = toPaints(n.fills);
    if (f.length) o.f = intern(paints, paintKeys, f);
  }
  if ('strokes' in n) {
    const s = toPaints(n.strokes);
    if (s.length) {
      o.st = intern(paints, paintKeys, s);
      const sides = 'strokeTopWeight' in n ? [n.strokeTopWeight, n.strokeRightWeight, n.strokeBottomWeight, n.strokeLeftWeight] : null;
      o.sw = n.strokeWeight === figma.mixed || (sides && new Set(sides).size > 1) ? sides : n.strokeWeight;
    }
  }
  if ('cornerRadius' in n) {
    if (n.cornerRadius === figma.mixed) o.cr = [n.topLeftRadius, n.topRightRadius, n.bottomRightRadius, n.bottomLeftRadius];
    else if (n.cornerRadius) o.cr = n.cornerRadius;
  }
  if ('effects' in n && n.effects.length) o.e = n.effects.filter(e => e.visible).map(e => e.type);
  if (n.type !== 'BOOLEAN_OPERATION' && 'children' in n && n.children.length) o.ch = serChildren(n.children);
  return o;
}

// 구조 서명: 종류, 이름, 크기, 칠, 텍스트 스타일, 자식 구조 (값 문자열은 제외)
function signature(n) {
  let sig = `${n.type}|${n.name}|${Math.round(n.width)}x${Math.round(n.height)}`;
  if ('fills' in n && n.fills !== figma.mixed) sig += '|' + JSON.stringify(toPaints(n.fills));
  if (n.type === 'TEXT') sig += '|' + JSON.stringify(textStyle(n).style);
  if ('children' in n) sig += '[' + n.children.map(signature).join(',') + ']';
  return sig;
}

function serChildren(children) {
  if (!COLLAPSE || children.length < 3) return children.map(ser);
  const groups = new Map();
  children.forEach(c => { const s = signature(c); groups.set(s, (groups.get(s) || 0) + 1); });
  const seen = new Set(), result = [];
  for (const c of children) {
    const s = signature(c), total = groups.get(s);
    if (total >= 3) {
      if (seen.has(s)) { collapsed++; continue; }
      seen.add(s);
      const o = ser(c);
      o.x = total;
      result.push(o);
    } else result.push(ser(c));
  }
  return result;
}

const root = await figma.getNodeByIdAsync(ROOT_ID);
if (!root || !('absoluteBoundingBox' in root)) return { notFound: ROOT_ID };
originX = root.absoluteBoundingBox.x;
originY = root.absoluteBoundingBox.y;
const tree = ser(root);
const doc = { format: 'uc1', fileKey: figma.fileKey, nodeId: ROOT_ID, styles, paints, root: tree };
const text = JSON.stringify(doc);
// 한 번에 들어가면 객체 그대로 (문자열 이스케이프 없음), 넘치면 문자열 조각
if (text.length <= CHUNK) return { nodeCount: count, collapsed, chars: text.length, parts: 1, data: doc };
return { nodeCount: count, collapsed, chars: text.length, parts: Math.ceil(text.length / CHUNK), part: PART, text: text.slice(PART * CHUNK, (PART + 1) * CHUNK) };
