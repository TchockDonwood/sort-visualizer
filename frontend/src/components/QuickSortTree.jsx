import { useMemo, useState, useLayoutEffect, useRef } from 'react';
import gsap from 'gsap';

// Константы для дерева
const X_STEP = 64;     // Ширина узла + отступ
const LEVEL_H = 56;    // Высота между уровнями дерева

function computeLayout(tree) {
  if (tree.length === 0) return { positions: new Map(), width: 0, maxDepth: 0 };

  const childrenMap = new Map();
  tree.forEach(n => {
    if (!childrenMap.has(n.parentId)) childrenMap.set(n.parentId, []);
    childrenMap.get(n.parentId).push(n);
  });

  const positions = new Map();
  let leafCounter = 0;

  function visit(node) {
    const kids = childrenMap.get(node.id) || [];
    if (kids.length === 0) {
      positions.set(node.id, { x: leafCounter * X_STEP, y: node.depth * LEVEL_H });
      leafCounter++;
    } else {
      kids.forEach(visit);
      const xs = kids.map(k => positions.get(k.id).x);
      const midX = (Math.min(...xs) + Math.max(...xs)) / 2;
      positions.set(node.id, { x: midX, y: node.depth * LEVEL_H });
    }
  }

  const roots = tree.filter(n => n.parentId === -1);
  roots.forEach(visit);

  let minX = Infinity, maxX = -Infinity, maxDepth = 0;
  positions.forEach(p => {
    if (p.x < minX) minX = p.x;
    if (p.x > maxX) maxX = p.x;
  });
  tree.forEach(n => { if (n.depth > maxDepth) maxDepth = n.depth; });

  // Центрируем корень, оставляя отступы по краям
  const offsetX = 60;
  positions.forEach((p, id) => positions.set(id, { x: p.x - minX + offsetX, y: p.y + 40 }));

  return { positions, width: maxX - minX + offsetX * 2, maxDepth };
}

function RootBars({ state, action, focusRange }) {
  const els = useRef(new Map());
  const prevRects = useRef(new Map());
  const n = state.array.length;
  const max = Math.max(...state.array, 1);

  useLayoutEffect(() => {
    const now = new Map();
    state.ids.forEach(id => {
      const el = els.current.get(id);
      if (el) now.set(id, el.getBoundingClientRect());
    });

    state.ids.forEach(id => {
      const el = els.current.get(id);
      const before = prevRects.current.get(id);
      const after = now.get(id);
      if (!el || !before || !after) return;
      const dx = before.left - after.left;
      if (Math.abs(dx) < 0.5) return;

      if (action === 'swap') {
        gsap.fromTo(el,
          { x: dx, scaleX: 0.85, scaleY: 1.1 },
          { x: 0, scaleX: 1, scaleY: 1, duration: 0.5, ease: 'elastic.out(1, 0.5)' }
        );
      } else {
        gsap.fromTo(el, { x: dx }, { x: 0, duration: 0.4, ease: 'power2.out' });
      }
    });
    prevRects.current = now;
  }, [state.ids, action]);

  const range = focusRange || (state.activeRange && {
    lo: state.activeRange[0],
    hi: state.activeRange[1],
  });

  return (
    <div className="quick-root-wrap">
      <div className="quick-root-label">
        <span className="root-tag">КОРЕНЬ</span>
        <span>полный массив · любые изменения в листьях видны здесь</span>
        {range && (
          <span className="root-range">
            активный диапазон: [{range.lo}..{range.hi}]
          </span>
        )}
      </div>

      <div className="quick-root-bars">
        {state.ids.map((id, i) => {
          const value = state.array[i];
          const hPx = Math.max(10, (value / max) * 100);
          const inRange = !range || (i >= range.lo && i <= range.hi);
          const isHL = state.highlights?.includes(i);
          const isSorted = state.sorted?.includes(i);
          const isPivotPtr = state.pointers?.some(p => p.label === 'pivot' && p.index === i);

          const isFoundI = action === 'i-stop' && isHL;
          const isFoundJ = action === 'j-stop' && isHL;

          return (
            <div key={id}
                 ref={el => { if (el) els.current.set(id, el); else els.current.delete(id); }}
                 className={[
                   'quick-root-bar',
                   inRange ? '' : 'dim',
                   isHL && !isFoundI && !isFoundJ ? 'hl' : '',
                   isSorted ? 'sorted' : '',
                   isPivotPtr ? 'pivot' : '',
                   isFoundI ? 'found-i' : '',
                   isFoundJ ? 'found-j' : '',
                 ].filter(Boolean).join(' ')}
                 style={{ width: `${100 / n}%`, left: `${(i * 100) / n}%` }}>
              <div className="quick-root-fill" style={{ height: `${hPx}px` }}>
                <span>{value}</span>
              </div>
              <span className="quick-root-idx">{i}</span>
            </div>
          );
        })}

        {range && (
          <div className="quick-root-bracket" style={{
            left: `${(range.lo / n) * 100}%`,
            width: `${((range.hi - range.lo + 1) / n) * 100}%`,
          }} />
        )}

        <div className="pointers-layer" style={{ position: 'absolute', inset: 0, pointerEvents: 'none' }}>
          {state.pointers?.map(p => {
            const idx = p.index;
            if (idx < 0 || idx >= n) return null;
            const value = state.array[idx];
            const hPx = Math.max(10, (value / max) * 100);
            return (
              <div key={p.label} className={`pointer pointer-${p.label}`} style={{
                left: `${((idx + 0.5) * 100) / n}%`,
                bottom: `calc(20px + ${hPx}px + 8px)`,
                transform: 'translateX(-50%)',
              }}>
                <span className="pointer-label">{p.label}</span>
                <span className="pointer-arrow">▼</span>
              </div>
            );
          })}
        </div>
      </div>
    </div>
  );
}

function TreeGraph({ tree, activeNodeId, onHover }) {
  const { positions, width, maxDepth } = useMemo(() => computeLayout(tree), [tree]);
  const height = (maxDepth + 1) * LEVEL_H + 60;

  const edges = [];
  tree.forEach(n => {
    if (n.parentId === -1) return;
    const from = positions.get(n.parentId);
    const to = positions.get(n.id);
    if (!from || !to) return;
    edges.push({ id: `${n.parentId}-${n.id}`, from, to, child: n });
  });

  return (
    <div className="quick-tree-scroll">
      <svg className="quick-tree-svg"
           viewBox={`0 0 ${width} ${height}`}
           style={{ minWidth: width, height: `${height}px` }}
           preserveAspectRatio="xMidYMin meet">
        {edges.map(e => (
          <line key={e.id}
                x1={e.from.x} y1={e.from.y}
                x2={e.to.x} y2={e.to.y}
                stroke={e.child.state === 'done' ? '#2c4a48' : '#3a4553'}
                strokeWidth={1.5}
                opacity={e.child.state === 'pending' ? 0.45 : 0.8} />
        ))}

        {tree.map(n => {
          const p = positions.get(n.id);
          if (!p) return null;
          const isActive = n.id === activeNodeId;
          const isPending = n.state === 'pending';
          const isDone = n.state === 'done';

          const label = `[${n.lo}..${n.hi}]`;
          const size = n.hi - n.lo + 1;
          const subLabel = `n=${size}`;

          const w = isActive ? 64 : 54; 
          const h = isActive ? 30 : 26;

          let fill = '#1e252d', stroke = '#3a4553', textColor = '#d9e1ea';
          
          // Обновленные цвета для завершенных узлов (зеленая подсветка)
          if (isDone)    { fill = '#0f2a27'; stroke = '#4fd1c5'; textColor = '#4fd1c5'; }
          if (isPending) { fill = '#1a1f26'; stroke = '#3a4553'; textColor = '#7d8b9c'; }
          if (isActive)  { fill = '#14332f'; stroke = '#4fd1c5'; textColor = '#4fd1c5'; }

          return (
            <g key={n.id}
               className={`tree-node ${n.state}`}
               onMouseEnter={() => onHover(n.id)}
               onMouseLeave={() => onHover(null)}
               style={{ cursor: 'pointer' }}>
              <rect x={p.x - w / 2} y={p.y - h / 2} width={w} height={h}
                    rx={5} ry={5}
                    fill={fill} stroke={stroke}
                    strokeWidth={isActive ? 2.5 : (isDone ? 2 : 1.2)} />
              
              {/* Основной текст (сдвинули чуть выше) */}
              <text x={p.x} y={p.y - 1} textAnchor="middle"
                    fontSize="10" fontWeight={isActive || isDone ? 700 : 600}
                    fill={textColor}
                    style={{ pointerEvents: 'none', fontFamily: 'JetBrains Mono, monospace' }}>
                {label}
              </text>
              
              {/* Размер подмассива (сдвинули чуть ниже) */}
              <text x={p.x} y={p.y + 10} textAnchor="middle"
                    fontSize="10" fontWeight={500}
                    fill={textColor} opacity={0.7}
                    style={{ pointerEvents: 'none', fontFamily: 'JetBrains Mono, monospace' }}>
                {subLabel}
              </text>
            </g>
          );
        })}
      </svg>
    </div>
  );
}

function Breadcrumb({ tree, activeNodeId }) {
  const path = useMemo(() => {
    if (activeNodeId < 0) return [];
    const byId = new Map(tree.map(n => [n.id, n]));
    const chain = [];
    let cur = byId.get(activeNodeId);
    while (cur) {
      chain.unshift(cur);
      cur = cur.parentId >= 0 ? byId.get(cur.parentId) : null;
    }
    return chain;
  }, [tree, activeNodeId]);

  if (path.length === 0) return null;

  return (
    <div className="quick-breadcrumb">
      <span className="bc-label">Текущий путь:</span>
      {path.map((n, i) => (
        <span key={n.id} className="bc-item">
          <span className={`bc-chip ${n.state}`}>[{n.lo}..{n.hi}]</span>
          {i < path.length - 1 && <span className="bc-arrow">→</span>}
        </span>
      ))}
    </div>
  );
}

export default function QuickSortTree({ state, action }) {
  const [hoveredId, setHoveredId] = useState(null);
  const tree = state.tree || [];
  const activeNodeId = state.activeNodeId ?? -1;

  const focusRange = useMemo(() => {
    if (hoveredId == null) return null;
    const n = tree.find(x => x.id === hoveredId);
    return n ? { lo: n.lo, hi: n.hi } : null;
  }, [hoveredId, tree]);

  return (
    <div className="quick-tree-view">
      <RootBars state={state} action={action} focusRange={focusRange} />
      <TreeGraph tree={tree} activeNodeId={activeNodeId} onHover={setHoveredId} />
      <Breadcrumb tree={tree} activeNodeId={activeNodeId} />
    </div>
  );
}