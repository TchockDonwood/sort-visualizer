import { useState } from 'react';
import InternalSort from './modules/InternalSort';
import ExternalSort from './modules/ExternalSort';
import WordSort from './modules/WordSort';

const TABS = [
  { id: 'internal', label: 'Внутренние сортировки' },
  { id: 'external', label: 'Внешние сортировки' },
  { id: 'words', label: 'Сортировка слов' }
];

export default function App() {
  const [tab, setTab] = useState('internal');
  return (
    <div className="app">
      <header className="topbar">
        <div className="logo">Sort<span>Visualizer</span></div>
        <nav>
          {TABS.map(t => (
            <button key={t.id}
                    className={tab === t.id ? 'active' : ''}
                    onClick={() => setTab(t.id)}>
              {t.label}
            </button>
          ))}
        </nav>
      </header>
      <main>
        {tab === 'internal' && <InternalSort />}
        {tab === 'external' && <ExternalSort />}
        {tab === 'words' && <WordSort />}
      </main>
    </div>
  );
}