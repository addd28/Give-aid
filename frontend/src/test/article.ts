import { fireEvent,screen } from '@testing-library/react'
export function setupArticleDom(){
  if(!Range.prototype.getClientRects)Range.prototype.getClientRects=()=>[] as unknown as DOMRectList
  if(!Range.prototype.getBoundingClientRect)Range.prototype.getBoundingClientRect=()=>new DOMRect()
  if(!document.elementFromPoint)document.elementFromPoint=()=>document.body
}
export async function pasteArticle(text:string,html?:string){
  const editor=await screen.findByRole('textbox',{name:'Article body'})
  editor.focus()
  fireEvent.paste(editor,{clipboardData:{types:['text/plain','text/html'],files:[],getData:(type:string)=>type==='text/html'?(html || `<p>${text}</p>`):text}})
}
