import { NodeViewWrapper } from '@tiptap/react'
import type { NodeViewProps } from '@tiptap/react'
import { ArticlePicture } from './CampaignArticle'
export function ArticleFigureView({node,selected}:NodeViewProps) {
  return <NodeViewWrapper as="figure" className={selected?'ProseMirror-selectednode':''} contentEditable={false}>
    <ArticlePicture src={String(node.attrs.src)} alt={String(node.attrs.alt || '')}/>
    {node.attrs.caption && <figcaption>{String(node.attrs.caption)}</figcaption>}
  </NodeViewWrapper>
}
