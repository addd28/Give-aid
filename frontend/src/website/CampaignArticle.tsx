import { createElement, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { request } from '../api/request'
import { PlainContent } from '../components/PlainContent'
import { useUiLanguage } from '../locales/ui'
import { articleTags,dropArticleTag,managedArticleImage,safeArticleLink } from './articleSchema'
import './campaign-article.css'

export function ArticlePicture({src,alt}: {src:string;alt:string}) {
  const [image,setImage]=useState<{source:string;url:string}|null>(null), [failed,setFailed]=useState('')
  const language=useUiLanguage()
  useEffect(()=>{
    if(!managedArticleImage(src))return
    const controller=new AbortController();let url=''
    request<Blob>(src,{signal:controller.signal},'blob').then(blob=>{if(!controller.signal.aborted){url=URL.createObjectURL(blob);setImage({source:src,url})}}).catch(()=>{if(!controller.signal.aborted)setFailed(src)})
    return()=>{controller.abort();if(url)URL.revokeObjectURL(url)}
  },[src])
  if(failed===src)return <span role="status">{language==='vi'?"Image unavailable.":'Image unavailable.'}</span>
  return image?.source===src?<img src={image.url} alt={alt} className="article-picture"/>:<span className="article-picture-loading" role="status">{language==='vi'?"Loading image…":'Loading image…'}</span>
}
// Defense in depth: render an allowlisted React tree, never inject a stored HTML string.
export function CampaignArticle({html,legacy}: {html?:string|null;legacy:string}) {
  const nodes=useMemo(()=>{
    if(!html)return null
    const doc=new DOMParser().parseFromString(html,'text/html')
    function render(node:Node,key:string,depth=0):ReactNode {
      if(depth>64)return null
      if(node.nodeType===Node.TEXT_NODE)return node.textContent
      if(!(node instanceof Element))return null
      const tag=node.tagName.toLowerCase();if(dropArticleTag(tag))return null
      const children=Array.from(node.childNodes).map((child,i)=>render(child,key+'-'+i,depth+1))
      if(tag==='img'){const src=node.getAttribute('src') || '';return managedArticleImage(src)?<ArticlePicture key={key} src={src} alt={node.getAttribute('alt') || ''}/>:null}
      if(tag==='a')return safeArticleLink(node.getAttribute('href') || '')?<a key={key} href={node.getAttribute('href')!} target="_blank" rel="noopener noreferrer">{children}</a>:children
      if(!articleTags.has(tag))return children
      return createElement(tag,{key},tag==='br'?undefined:children)
    }
    return Array.from(doc.body.childNodes).map((node,i)=>render(node,String(i)))
  },[html])
  return <div className="campaign-article">{nodes || <PlainContent text={legacy}/>}</div>
}
