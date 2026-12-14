import { Node } from '@tiptap/core'
import type { DOMOutputSpec } from '@tiptap/pm/model'
import { ReactNodeViewRenderer } from '@tiptap/react'
import { ArticleFigureView } from './ArticleFigureView'
import { managedArticleImage } from './articleSchema'
export const ArticleImageNode=Node.create({
  name:'articleImage',group:'block',atom:true,draggable:true,
  addAttributes(){return {src:{default:''},alt:{default:''},caption:{default:''}}},
  parseHTML(){return [{tag:'figure',getAttrs:element=>{const image=element.querySelector('img');return image && managedArticleImage(image.getAttribute('src') || '')?{src:image.getAttribute('src'),alt:image.getAttribute('alt') || '',caption:element.querySelector('figcaption')?.textContent || ''}:false}},{tag:'img',getAttrs:element=>managedArticleImage(element.getAttribute('src') || '')?{src:element.getAttribute('src'),alt:element.getAttribute('alt') || ''}:false}]},
  renderHTML({node}){const image:DOMOutputSpec=['img',{src:String(node.attrs.src),alt:String(node.attrs.alt || '')}];return node.attrs.caption?['figure',{},image,['figcaption',{},String(node.attrs.caption)]]:['figure',{},image]},
  addNodeView(){return ReactNodeViewRenderer(ArticleFigureView)},
})
export const ArticleUploadNode=Node.create({
  name:'articleUpload',group:'block',atom:true,
  addAttributes(){return {uploadId:{default:''}}},
  parseHTML(){return [{tag:'div[data-article-upload]'}]},
  renderHTML({node}){return ['div',{'data-article-upload':String(node.attrs.uploadId),class:'article-upload-placeholder'},"Loading image…"]},
})
