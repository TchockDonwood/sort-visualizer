import { useEffect, useRef } from 'react';
import gsap from 'gsap';
import Prism from 'prismjs';
import 'prismjs/components/prism-csharp';

export default function CodeViewer({ code, activeLine }) {
  const containerRef = useRef(null);
  const lastRef = useRef({ code: '', line: 0 });
  const lines = (code ?? '').split('\n');

  useEffect(() => {
    const container = containerRef.current;
    if (!container || !activeLine) return;
    if (lastRef.current.code === code && lastRef.current.line === activeLine) return;

    const lineEl = container.querySelector(`[data-line="${activeLine}"]`);
    if (lineEl) {
      const cTop = container.getBoundingClientRect().top;
      const lTop = lineEl.getBoundingClientRect().top;
      const offset =
        container.scrollTop +
        (lTop - cTop) -
        container.clientHeight / 2 +
        lineEl.clientHeight / 2;

      const max = container.scrollHeight - container.clientHeight;
      const target = Math.max(0, Math.min(max, offset));

      gsap.to(container, {
        scrollTop: target,
        duration: 0.35,
        ease: 'power2.out',
        overwrite: 'auto',
      });
    }

    lastRef.current = { code, line: activeLine };
  }, [activeLine, code]);

  return (
    <div className="code-viewer" ref={containerRef}>
      <pre>
        {lines.map((line, i) => {
          const n = i + 1;
          const html = Prism.highlight(line, Prism.languages.csharp, 'csharp') || '&nbsp;';
          return (
            <div key={n} data-line={n}
                 className={`code-line ${n === activeLine ? 'active' : ''}`}>
              <span className="ln">{n}</span>
              <span className="lc" dangerouslySetInnerHTML={{ __html: html }} />
            </div>
          );
        })}
      </pre>
    </div>
  );
}