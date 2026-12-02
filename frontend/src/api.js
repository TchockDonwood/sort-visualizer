const BASE = import.meta.env.VITE_API ?? '';

async function post(url, body) {
  const res = await fetch(BASE + url, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body)
  });
  if (!res.ok) {
    const t = await res.text();
    let msg = t;
    try { msg = JSON.parse(t).error ?? t; } catch { /* ignore */ }
    throw new Error(msg);
  }
  return res.json();
}

export const api = {
  internalTrace: (algorithm, array) => post('/api/internal-sort/trace', { algorithm, array }),
  externalGenerate: (rows, columns) => post('/api/external-sort/generate', { rows, columns }),
  externalTrace: (fileId, algorithm, keyIndex) =>
    post('/api/external-sort/trace', { fileId, algorithm, keyIndex }),
  wordTrace: (text, algorithm) => post('/api/word-sort/trace', { text, algorithm }),

  upload: async (file) => {
    const fd = new FormData();
    fd.append('file', file);
    const res = await fetch(BASE + '/api/external-sort/upload', { method: 'POST', body: fd });
    if (!res.ok) throw new Error(await res.text());
    return res.json();
  },

  downloadUrl: (fileId) => `${BASE}/api/external-sort/download/${fileId}`
};