export default function Controls({
  index, total, playing, delay, setDelay,
  onPlay, onPrev, onNext, onReset
}) {
  return (
    <div className="controls">
      <button onClick={onReset}>⟲ Reset</button>
      <button onClick={onPrev} disabled={index <= 0}>◀ Шаг назад</button>
      <button className="primary" onClick={onPlay} disabled={total === 0}>
        {playing ? '❚❚ Пауза' : '▶ Play'}
      </button>
      <button onClick={onNext} disabled={index >= total - 1}>Шаг вперёд ▶</button>
      <span className="counter">{total ? index + 1 : 0} / {total}</span>
      <label className="speed">
        Задержка: <b>{delay} мс</b>
        <input type="range" min="50" max="1500" step="50"
               value={delay} onChange={e => setDelay(Number(e.target.value))} />
      </label>
    </div>
  );
}