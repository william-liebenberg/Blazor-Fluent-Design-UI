export function attach(reference, key) {
 const handler = e => { if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); reference.invokeMethodAsync('OpenSearch').catch(()=>{}); } else if (e.key === 'Escape') reference.invokeMethodAsync('CloseSearch').catch(()=>{}); };
 document.addEventListener('keydown', handler);
 return {getDark(){try{return localStorage.getItem(key)==='true'}catch{return false}},setDark(value){try{localStorage.setItem(key,String(value))}catch{}},dispose(){document.removeEventListener('keydown',handler)}};
}
