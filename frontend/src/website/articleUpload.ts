import { apiBaseUrl } from '../api/client'
import { getSession } from '../auth/session'
export function uploadArticleImage(file:File,onProgress:(value:number)=>void,signal:AbortSignal):Promise<string> {
  return new Promise((resolve,reject)=>{
    const xhr=new XMLHttpRequest(),form=new FormData();form.set('file',file)
    xhr.open('POST',apiBaseUrl+'/api/admin/article-images');xhr.timeout=60000
    const token=getSession()?.accessToken;if(token)xhr.setRequestHeader('Authorization','Bearer '+token)
    xhr.setRequestHeader('Accept-Language','en-US');xhr.setRequestHeader('Accept','application/json')
    const abort=()=>xhr.abort();signal.addEventListener('abort',abort,{once:true})
    xhr.upload.onprogress=e=>{if(e.lengthComputable)onProgress(Math.round(e.loaded/e.total*100))}
    xhr.onloadend=()=>signal.removeEventListener('abort',abort)
    xhr.onload=()=>{let body:{imageUrl?:string;title?:string;errors?:Record<string,string[]>}={};try{body=JSON.parse(xhr.responseText)}catch{/* Safe generic network error. */}
      if(xhr.status>=200&&xhr.status<300&&body.imageUrl)resolve(body.imageUrl)
      else reject(new Error(body.title || Object.values(body.errors || {}).flat().join(' ') || "The image could not upload. Your draft is still available."))}
    xhr.onerror=()=>reject(new Error("Connection lost while uploading the image. Try again."))
    xhr.ontimeout=()=>reject(new Error("Image upload timed out. Check your connection and try again."))
    xhr.onabort=()=>reject(new Error("Image upload stopped."))
    if(signal.aborted){reject(new Error("Image upload stopped."));return}xhr.send(form)
  })
}
