export function attach(reference, key) {
 const handler = e => { if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); reference.invokeMethodAsync('OpenSearch').catch(()=>{}); } else if (e.key === 'Escape') reference.invokeMethodAsync('CloseSearch').catch(()=>{}); };
 document.addEventListener('keydown', handler);
 // Pointer reveal: expose the pointer position to the hovered glass surface as --fw-mx/--fw-my (one update per frame). Flat themes have no reveal.
 const finePointer = window.matchMedia('(hover: hover) and (pointer: fine)').matches;
 let frame = 0, last = null;
 const reveal = () => { frame = 0; const card = last?.target instanceof Element ? last.target.closest('.workspace:not(.fw-flat) .glass') : null; if (!card) return; const r = card.getBoundingClientRect(); card.style.setProperty('--fw-mx', `${last.clientX - r.left}px`); card.style.setProperty('--fw-my', `${last.clientY - r.top}px`); };
 const move = e => { last = e; if (!frame) frame = requestAnimationFrame(reveal); };
 if (finePointer) document.addEventListener('pointermove', move, { passive: true });
 // Theme changes cross-fade as one compositor animation (View Transitions) instead of transitioning colours under every blurred surface.
 // begin resolves once the old frame is captured; the page stays frozen on it until end() (called after Blazor renders) or a timeout.
 let release = null;
 const root = document.documentElement;
 const end = () => { const r = release; release = null; r?.(); };
 const begin = () => new Promise(started => {
  end();
  if (typeof document.startViewTransition !== 'function' || document.hidden || window.matchMedia('(prefers-reduced-motion: reduce)').matches) { started(); return; }
  const done = new Promise(r => { release = r; });
  try {
   root.classList.add('fw-theme-change');
   const vt = document.startViewTransition(() => { started(); return Promise.race([done, new Promise(r => setTimeout(r, 1000))]); });
   vt.finished.catch(() => {}).finally(() => { if (!release) root.classList.remove('fw-theme-change'); });
  } catch { release = null; root.classList.remove('fw-theme-change'); started(); }
 });
 return {
  getDark(){try{const v=localStorage.getItem(key);return v===null?null:v==='true'}catch{return null}},
  setDark(value){try{localStorage.setItem(key,String(value))}catch{}},
  // Mirrors the display preference into a cookie so the first render (server prerendering or WebAssembly) uses the right mode and theme. Not sensitive.
  remember(value){try{document.cookie=`${encodeURIComponent(key)}=${encodeURIComponent(value)}; path=/; max-age=31536000; samesite=lax${location.protocol==='https:'?'; secure':''}`}catch{}},
  beginThemeChange: begin,
  endThemeChange: end,
  dispose(){end();root.classList.remove('fw-theme-change');document.removeEventListener('keydown',handler);document.removeEventListener('pointermove',move);if(frame)cancelAnimationFrame(frame);last=null}
 };
}
