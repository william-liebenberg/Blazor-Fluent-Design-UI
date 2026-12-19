export function attach(reference, key) {
 const handler = e => { if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); reference.invokeMethodAsync('OpenSearch').catch(()=>{}); } else if (e.key === 'Escape') reference.invokeMethodAsync('CloseSearch').catch(()=>{}); };
 document.addEventListener('keydown', handler);
 // Pointer reveal: expose the pointer position to the hovered glass surface as --fw-mx/--fw-my (one update per frame).
 const finePointer = window.matchMedia('(hover: hover) and (pointer: fine)').matches;
 let frame = 0, last = null;
 const reveal = () => { frame = 0; const card = last?.target instanceof Element ? last.target.closest('.workspace .glass') : null; if (!card) return; const r = card.getBoundingClientRect(); card.style.setProperty('--fw-mx', `${last.clientX - r.left}px`); card.style.setProperty('--fw-my', `${last.clientY - r.top}px`); };
 const move = e => { last = e; if (!frame) frame = requestAnimationFrame(reveal); };
 if (finePointer) document.addEventListener('pointermove', move, { passive: true });
 return {getDark(){try{return localStorage.getItem(key)==='true'}catch{return false}},setDark(value){try{localStorage.setItem(key,String(value))}catch{}},dispose(){document.removeEventListener('keydown',handler);document.removeEventListener('pointermove',move);if(frame)cancelAnimationFrame(frame);last=null}};
}
