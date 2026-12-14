import { useEffect, useId, useRef, useState } from 'react'
import { EditorContent, useEditor, useEditorState } from '@tiptap/react'
import StarterKit from '@tiptap/starter-kit'
import { TextSelection } from '@tiptap/pm/state'
import { Bold, Italic, List, ListOrdered, Quote, Link2, ImagePlus, Undo2, Redo2, RemoveFormatting } from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { ArticleImageNode, ArticleUploadNode } from './articleNodes'
import { legacyArticleHtml, normalizePastedArticle, safeArticleLink } from './articleSchema'
import { uploadArticleImage } from './articleUpload'
import './campaign-rich-editor.css'

const english = {
  body: 'Article body', toolbar: 'Article formatting', style: 'Paragraph style', paragraph: 'Paragraph', h2: 'Heading 2', h3: 'Heading 3',
  bold: 'Bold', italic: 'Italic', bullet: 'Bulleted List', ordered: 'Numbered List', quote: 'Quote', link: 'Link',
  insert: 'Insert Image', replace: 'Replace Image', undo: 'Undo', redo: 'Redo', clear: 'Clear Formatting',
  linkUrl: 'HTTP(S) link URL', applyLink: 'Apply Link', removeLink: 'Remove Link', cancel: 'Cancel',
  upload: 'Upload Inline Image', selected: 'Selected Image', alt: 'Alternative Text', caption: 'Caption', removeImage: 'Remove Image',
  placeholder: 'Start writing your article…', loading: 'Loading editor…', validating: 'Validating and saving image…',
  invalidFile: 'Choose a valid PNG or JPEG up to 5 MB.', invalidLink: 'Use an HTTP or HTTPS link without embedded credentials.',
  moved: 'The insertion point has moved. Choose a new position and upload the image again.',
  hint: 'Drop or paste a PNG/JPEG image up to 5 MB. Select an image to edit its alternative text or caption.',
  words: 'words', characters: 'characters',
}
export interface ArticleDraft { html: string; text: string }
export function CampaignRichEditor({ initialHtml, legacy, onChange, onUploading, disabled = false, label }: {
  initialHtml?: string | null; legacy: string; onChange: (value: ArticleDraft) => void; onUploading: (value: boolean) => void;
  disabled?: boolean; label?: string;
}) {
  const copy = english
  const blockId = useId()
  const [error, setError] = useState(''), [progress, setProgress] = useState<number | null>(null)
  const [linkOpen, setLinkOpen] = useState(false), [link, setLink] = useState('')
  const input = useRef<HTMLInputElement>(null), upload = useRef<AbortController | null>(null)
  const change = useRef(onChange), pending = useRef(onUploading), locked = useRef(disabled)
  change.current = onChange; pending.current = onUploading; locked.current = disabled
  const insertFile = useRef<(file: File) => void>(() => {})
  const editor = useEditor({
    extensions: [StarterKit.configure({ heading: { levels: [2, 3] }, code: false, codeBlock: false, strike: false, underline: false, horizontalRule: false, link: { openOnClick: false, autolink: false, HTMLAttributes: { target: '_blank', rel: 'noopener noreferrer' } } }), ArticleImageNode, ArticleUploadNode],
    content: initialHtml || legacyArticleHtml(legacy), immediatelyRender: false,
    editorProps: {
      attributes: { role: 'textbox', 'aria-label': label || copy.body, 'aria-multiline': 'true', 'aria-placeholder': copy.placeholder, 'data-placeholder': copy.placeholder },
      transformPastedHTML: normalizePastedArticle,
      handlePaste: (_view, event) => {
        if (locked.current) return true
        const file = Array.from(event.clipboardData?.files || []).find(value => value.type.startsWith('image/'))
        if (file) { event.preventDefault(); insertFile.current(file); return true }
        return false
      },
      handleDrop: (view, event, _slice, moved) => {
        if (locked.current) return true
        const file = event.dataTransfer?.files[0]
        if (file && !moved) {
          event.preventDefault()
          const at = view.posAtCoords({ left: event.clientX, top: event.clientY })
          if (at) view.dispatch(view.state.tr.setSelection(TextSelection.near(view.state.doc.resolve(at.pos))))
          insertFile.current(file); return true
        }
        return false
      },
    },
    onUpdate: ({ editor }) => change.current({ html: editor.getHTML(), text: editor.getText({ blockSeparator: '\n\n' }) }),
  })
  const state = useEditorState({ editor, selector: ({ editor }) => {
    if (!editor) return null
    const text = editor.getText({ blockSeparator: ' ' })
    return {
      bold: editor.isActive('bold'), italic: editor.isActive('italic'), bullet: editor.isActive('bulletList'), ordered: editor.isActive('orderedList'),
      quote: editor.isActive('blockquote'), link: editor.isActive('link'), empty: editor.isEmpty,
      heading: editor.isActive('heading', { level: 2 }) ? '2' : editor.isActive('heading', { level: 3 }) ? '3' : 'p',
      image: editor.isActive('articleImage') ? { alt: String(editor.getAttributes('articleImage').alt || ''), caption: String(editor.getAttributes('articleImage').caption || '') } : null,
      undo: editor.can().undo(), redo: editor.can().redo(), characters: text.length, words: text.trim() ? text.trim().split(/\s+/).length : 0,
    }
  } })
  useEffect(() => { editor?.setEditable(!disabled, false) }, [editor, disabled])
  useEffect(() => () => upload.current?.abort(), [])

  async function insert(file: File) {
    if (!editor || locked.current || upload.current) return
    if (!['image/png', 'image/jpeg'].includes(file.type) || file.size <= 0 || file.size > 5 * 1024 * 1024) { setError(copy.invalidFile); return }
    setError(''); setProgress(0); pending.current(true)
    const id = crypto.randomUUID(), controller = new AbortController(); upload.current = controller
    const previous = editor.isActive('articleImage') ? editor.state.selection.content().toJSON() : null
    const imageAttributes = editor.isActive('articleImage') ? editor.getAttributes('articleImage') : { alt: '', caption: '' }
    editor.chain().focus().insertContent({ type: 'articleUpload', attrs: { uploadId: id } }).run()
    function position() { let found: number | null = null; editor!.state.doc.descendants((node, pos) => { if (node.type.name === 'articleUpload' && node.attrs.uploadId === id) found = pos }); return found }
    try {
      const src = await uploadArticleImage(file, setProgress, controller.signal)
      if (controller.signal.aborted || editor.isDestroyed) return
      const at = position()
      if (at !== null) editor.chain().focus().insertContentAt({ from: at, to: at + 1 }, { type: 'articleImage', attrs: { ...imageAttributes, src } }).setNodeSelection(at).run()
      else setError(copy.moved)
    } catch (failure) {
      if (!controller.signal.aborted && !editor.isDestroyed) {
        const at = position()
        if (at !== null) { editor.commands.deleteRange({ from: at, to: at + 1 }); if (previous?.content) editor.commands.insertContentAt(at, previous.content) }
        setError((failure as Error).message)
      }
    } finally {
      if (!controller.signal.aborted) { upload.current = null; setProgress(null); pending.current(false) }
    }
  }
  insertFile.current = file => { void insert(file) }
  if (!editor) return <p role="status">{copy.loading}</p>
  function applyLink() {
    if (!editor || disabled) return
    const href = link.trim()
    if (!safeArticleLink(href)) { setError(copy.invalidLink); return }
    editor.chain().focus().extendMarkRange('link').setLink({ href }).run(); setLinkOpen(false); setError('')
  }
  const tool = (name: keyof typeof english, Icon: LucideIcon, active: boolean | null, action: () => void, off = false, shortcut?: string) => <button type="button" aria-label={copy[name]} title={copy[name] + (shortcut ? ' (' + shortcut + ')' : '')} aria-pressed={active ?? undefined} disabled={disabled || off} onMouseDown={event => event.preventDefault()} onClick={action}><Icon size={18} strokeWidth={1.8} aria-hidden="true" /></button>
  return <section className="article-writing" data-empty={state?.empty} aria-label={label || copy.body}>
    <div className="article-toolbar" role="toolbar" aria-label={copy.toolbar}>
      <label className="sr-only" htmlFor={blockId}>{copy.style}</label>
      <select id={blockId} value={state?.heading || 'p'} disabled={disabled} onChange={event => { if (event.target.value === 'p') editor.chain().focus().setParagraph().run(); else editor.chain().focus().toggleHeading({ level: Number(event.target.value) as 2 | 3 }).run() }}><option value="p">{copy.paragraph}</option><option value="2">{copy.h2}</option><option value="3">{copy.h3}</option></select>
      <span className="article-tool-separator" aria-hidden="true" />
      {tool('bold', Bold, !!state?.bold, () => { editor.chain().focus().toggleBold().run() }, false, 'Ctrl+B')}
      {tool('italic', Italic, !!state?.italic, () => { editor.chain().focus().toggleItalic().run() }, false, 'Ctrl+I')}
      {tool('bullet', List, !!state?.bullet, () => { editor.chain().focus().toggleBulletList().run() })}
      {tool('ordered', ListOrdered, !!state?.ordered, () => { editor.chain().focus().toggleOrderedList().run() })}
      {tool('quote', Quote, !!state?.quote, () => { editor.chain().focus().toggleBlockquote().run() })}
      <span className="article-tool-separator" aria-hidden="true" />
      {tool('link', Link2, !!state?.link, () => { setLink(String(editor.getAttributes('link').href || '')); setLinkOpen(value => !value) })}
      {tool(state?.image ? 'replace' : 'insert', ImagePlus, null, () => input.current?.click(), progress !== null)}
      {tool('clear', RemoveFormatting, null, () => { editor.chain().focus().unsetAllMarks().clearNodes().run() }, !!state?.image || progress !== null)}
      <span className="article-tool-separator" aria-hidden="true" />
      {tool('undo', Undo2, null, () => { editor.chain().focus().undo().run() }, !state?.undo || progress !== null, 'Ctrl+Z')}
      {tool('redo', Redo2, null, () => { editor.chain().focus().redo().run() }, !state?.redo || progress !== null, 'Ctrl+Shift+Z')}
    </div>
    {linkOpen && <div className="article-link-control"><label>{copy.linkUrl}<input type="url" value={link} disabled={disabled} placeholder="https://" onChange={event => setLink(event.target.value)} onKeyDown={event => { if (event.key === 'Enter') { event.preventDefault(); applyLink() } else if (event.key === 'Escape') { event.preventDefault(); setLinkOpen(false); editor.commands.focus() } }} /></label>
      <button type="button" className="button" disabled={disabled} onClick={applyLink}>{copy.applyLink}</button>
      <button type="button" className="button" disabled={disabled} onClick={() => { editor.chain().focus().extendMarkRange('link').unsetLink().run(); setLinkOpen(false) }}>{copy.removeLink}</button>
      <button type="button" className="button button-quiet" disabled={disabled} onClick={() => { setLinkOpen(false); editor.commands.focus() }}>{copy.cancel}</button>
    </div>}
    <input ref={input} type="file" accept="image/png,image/jpeg" className="sr-only" disabled={disabled || progress !== null} aria-label={copy.upload} onChange={event => { const file = event.target.files?.[0]; if (file) void insert(file); event.target.value = '' }} />
    {progress !== null && <div className="article-upload-progress" role="status"><progress value={progress} max={100} aria-label="Image upload progress" />{progress < 100 ? 'Uploading image ' + progress + '%' : copy.validating}</div>}
    {error && <p role="alert" className="form-error">{error}</p>}
    <EditorContent editor={editor} />
    {state?.image && <div className="article-image-settings"><h4>{copy.selected}</h4><label>{copy.alt}<input value={state.image.alt} maxLength={300} disabled={disabled} onChange={event => editor.commands.updateAttributes('articleImage', { alt: event.target.value })} /></label><label>{copy.caption}<input value={state.image.caption} maxLength={1000} disabled={disabled} onChange={event => editor.commands.updateAttributes('articleImage', { caption: event.target.value })} /></label><button type="button" className="button" disabled={disabled} onClick={() => editor.chain().focus().deleteSelection().run()}>{copy.removeImage}</button></div>}
    <footer className="article-editor-footer"><p>{copy.hint}</p><span>{state?.words || 0} {copy.words} · {state?.characters || 0} {copy.characters}</span></footer>
  </section>
}
