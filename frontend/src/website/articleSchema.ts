export function safeArticleLink(href: string) {
  try { const url = new URL(href); return !Array.from(href).some(c=>c.charCodeAt(0)<=32) && ['https:','http:'].includes(url.protocol) && !url.username && !url.password } catch { return false }
}
export function managedArticleImage(src: string) { return /^\/api\/media\/[a-f0-9]{32}\.(png|jpg)$/.test(src) }
export function hasArticleContent(html: string) {
  const document = new DOMParser().parseFromString(normalizePastedArticle(html), 'text/html')
  const text = (document.body.textContent || '').replace(/[\s\p{Cf}]/gu, '')
  return Boolean(text || Array.from(document.images).some(image => managedArticleImage(image.getAttribute('src') || '')))
}
export const articleTags = new Set(['p','h2','h3','strong','em','ul','ol','li','blockquote','br','a','figure','figcaption','img'])
const dropTags = new Set(['script','style','iframe','object','embed','svg','math','template','form','input','button','textarea','select','video','audio','noscript'])
export function dropArticleTag(tag: string) { return dropTags.has(tag) }
export function escapeArticleText(text: string) { return text.replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;') }
export function legacyArticleHtml(text: string) {
  const linked = (s: string) => s.split(/(https?:\/\/[^\s<>]+)/g).map(p=>safeArticleLink(p)?`<a href="${escapeArticleText(p)}">${escapeArticleText(p)}</a>`:escapeArticleText(p).replace(/\r?\n/g,'<br>')).join('')
  return text.split(/\r?\n\s*\r?\n/).filter(Boolean).map(block=>{
    const lines=block.split(/\r?\n/), heading=lines.length>1 && lines[0].length<100 && !lines[0].includes('http') && !/^\d+[.)]/.test(lines[0])
    return heading?`<h2>${linked(lines[0])}</h2><p>${linked(lines.slice(1).join('\n'))}</p>`:`<p>${linked(block)}</p>`
  }).join('') || '<p></p>'
}
// Word/Docs inline style is reduced to semantic bold/italic; fonts/colors/layout are discarded.
export function normalizePastedArticle(html: string) {
  const document = new DOMParser().parseFromString(html,'text/html')
  function clean(node: Node, depth=0): string {
    if(depth>64)return ''
    if (node.nodeType===Node.TEXT_NODE) return escapeArticleText(node.textContent || '')
    if (!(node instanceof Element)) return ''
    let tag=node.tagName.toLowerCase(); if(dropArticleTag(tag)) return ''
    let children=Array.from(node.childNodes).map(child=>clean(child,depth+1)).join('')
    const style=(node as HTMLElement).style
    if(tag==='span' && (style.fontWeight==='bold' || Number(style.fontWeight)>=600)) children=`<strong>${children}</strong>`
    if(tag==='span' && style.fontStyle==='italic') children=`<em>${children}</em>`
    if(tag==='b')tag=style.fontWeight==='normal'||style.fontWeight==='400'?'span':'strong'; if(tag==='i')tag='em'
    if(tag==='div'&&!Array.from(node.children).some(child=>['div','p','h2','h3','ul','ol','blockquote','figure'].includes(child.tagName.toLowerCase())))tag='p'
    if(tag==='img')return managedArticleImage(node.getAttribute('src') || '')?`<figure><img src="${node.getAttribute('src')}" alt="${escapeArticleText(node.getAttribute('alt') || '')}"></figure>`:''
    if(tag==='a')return safeArticleLink(node.getAttribute('href') || '')?`<a href="${escapeArticleText(node.getAttribute('href')!)}">${children}</a>`:children
    if(tag==='br')return '<br>'
    return articleTags.has(tag)?`<${tag}>${children}</${tag}>`:children
  }
  return Array.from(document.body.childNodes).map(node=>clean(node)).join('')
}
