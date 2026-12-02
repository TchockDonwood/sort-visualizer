export default function CountingVisualizer({ state }) {
  const inputMax = Math.max(...state.array, 1);
  const countMax = Math.max(...state.counts, 1);

  return (
    <div className="counting-view">
      {/* ВЫХОДНОЙ МАССИВ */}
      <div className="counting-row">
        <div className="counting-label">Выходной массив</div>
        <div className="counting-output">
          {state.output.map((v, i) => {
            const filled = state.sorted.includes(i);
            return (
              <div key={i} className={`output-cell ${filled ? 'filled' : ''}`}>
                {filled ? v : '·'}
              </div>
            );
          })}
        </div>
      </div>

      {/* СЧЁТЧИКИ */}
      <div className="counting-row">
        <div className="counting-label">
          Счётчики — значение → количество
          {state.phase === 'cumulative' && (
            <span className="phase-hint"> (накопленные суммы)</span>
          )}
        </div>
        <div className="counting-counts">
          {state.counts.map((c, i) => {
            const value = state.minValue + i;
            const active = state.activeCount === i;
            return (
              <div
                key={i}
                className={`count-cell ${active ? 'active' : ''} ${c === 0 ? 'zero' : ''}`}
              >
                <div className="count-num">{c}</div>
                <div className="count-bar" style={{ height: `${(c / countMax) * 100}%` }} />
                <div className="count-value">{value}</div>
              </div>
            );
          })}
        </div>
      </div>

      {/* ИСХОДНЫЙ МАССИВ */}
      <div className="counting-row">
        <div className="counting-label">Исходный массив</div>
        <div className="counting-input">
          {state.array.map((v, i) => {
            const isHL = state.highlights.includes(i);
            return (
              <div key={i} className={`input-cell ${isHL ? 'hl' : ''}`}>
                <div className="input-bar" style={{ height: `${(v / inputMax) * 100}%` }}>
                  <span>{v}</span>
                </div>
                <div className="input-idx">{i}</div>
              </div>
            );
          })}
        </div>
      </div>
    </div>
  );
}