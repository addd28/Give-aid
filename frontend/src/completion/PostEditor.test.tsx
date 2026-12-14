import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'
import type { AuthSession } from '../shared/accounts'
import { setupArticleDom } from '../test/article'
import { uploadArticleImage } from '../website/articleUpload'
import type { Post, PostContent } from './Posts'

vi.mock('../website/articleUpload', () => ({ uploadArticleImage: vi.fn() }))

const image = `/api/media/${'b'.repeat(32)}.png`
const version = 'AAAAAAAAAAE='
const originalContent: PostContent = {
  title: 'Community news', summary: 'News from the community.', bodyHtml: '<p>Original paragraph.</p>',
  coverImageUrl: null, openings: null, requirements: '', location: '', timeCommitment: '', benefits: '', deadline: null,
}
const original: Post = {
  id: 7, programmeId: null, programmeTitle: null, programmeSlug: null, kind: 'Article', content: originalContent,
  publicPath: '/posts/7', openingId: null, canApply: false, publishedAtUtc: null, hasUnpublishedChanges: true, rowVersion: version,
}
const session = {
  accessToken: 'post-editor-admin', expiresAtUtc: new Date(Date.now() + 1800000).toISOString(),
  user: { id: 1, fullName: 'Admin', email: 'admin@example.invalid', role: 'Admin' },
} as AuthSession
const json = (value: unknown, status = 200) => new Response(JSON.stringify(value), { status, headers: { 'Content-Type': 'application/json' } })
type Handler = (url: string, options?: RequestInit) => Response | Promise<Response> | undefined

function mockApi(handler: Handler = () => undefined) {
  let stored: Post = structuredClone(original)
  let saves = 0
  const fetcher = vi.fn(async (input: RequestInfo | URL, options?: RequestInit) => {
    const url = String(input)
    const custom = handler(url, options)
    if (custom) return await custom
    if (url.endsWith('/api/settings')) return json({ siteName: 'Give-AID' })
    if (/\/api\/admin\/posts(?:\/7)?$/.test(url)) {
      if (['POST', 'PUT'].includes(options?.method || '')) {
        const payload = JSON.parse(String(options?.body)) as PostContent & { publish: boolean; kind: Post['kind']; programmeId: number | null }
        saves += 1
        stored = { ...stored, kind: payload.kind, programmeId: payload.programmeId, content: { ...payload },
          rowVersion: saves === 1 ? 'AAAAAAAAAAI=' : 'AAAAAAAAAAM=', hasUnpublishedChanges: !payload.publish,
          publishedAtUtc: payload.publish ? '2026-11-30T00:00:00Z' : stored.publishedAtUtc }
        return json(stored, options?.method === 'POST' ? 201 : 200)
      }
      return json(stored)
    }
    if (url.endsWith(image)) return new Response(new Uint8Array([137, 80, 78, 71]), { headers: { 'Content-Type': 'image/png' } })
    return json({ items: [], totalCount: 0, page: 1, pageSize: 12 })
  })
  vi.stubGlobal('fetch', fetcher)
  return { fetcher, read: () => stored }
}

function visit(path: string) { return render(<MemoryRouter initialEntries={[path]}><AppRoutes /></MemoryRouter>) }
function writes(fetcher: ReturnType<typeof mockApi>['fetcher']) { return fetcher.mock.calls.filter(([, options]) => ['POST', 'PUT'].includes(options?.method || '')) }
async function paste(text: string, html = `<p>${text}</p>`) {
  const editor = await screen.findByRole('textbox', { name: 'Article body' })
  editor.focus()
  fireEvent.paste(editor, { clipboardData: { types: ['text/plain', 'text/html'], files: [], getData: (type: string) => type === 'text/html' ? html : text } })
  return editor
}
function chooseImage(name = 'inline.png') {
  fireEvent.change(screen.getByLabelText('Upload Inline Image'), { target: { files: [new File(['png'], name, { type: 'image/png' })] } })
}
async function fillTitleAndSummary() {
  fireEvent.change(await screen.findByLabelText('Title'), { target: { value: 'A community update' } })
  fireEvent.change(screen.getByLabelText('Summary'), { target: { value: 'A short introduction to the update.' } })
}

beforeEach(() => {
  setupArticleDom()
  setSession(session)
  vi.stubGlobal('URL', Object.assign(class extends URL {}, { createObjectURL: vi.fn(() => 'blob:post-image'), revokeObjectURL: vi.fn() }))
  vi.mocked(uploadArticleImage).mockReset()
})
afterEach(() => { setSession(null); vi.unstubAllGlobals(); vi.restoreAllMocks() })

describe('rich text post editor', () => {
  it('creates a draft with real rich text formatting in the JSON body', async () => {
    const api = mockApi(); visit('/admin/posts/new'); await fillTitleAndSummary()
    await paste('The delivery plan', '<h2>The delivery plan</h2><p>Support <strong>local families</strong>.</p><ul><li>Prepare supplies</li><li>Deliver supplies</li></ul>')
    expect(screen.getByRole('button', { name: 'Bold' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Bulleted List' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Save Draft' }))
    await screen.findByText('Draft saved.')
    const [[url, options]] = writes(api.fetcher)
    const payload = JSON.parse(String(options?.body))
    expect(url).toBe('http://localhost:5080/api/admin/posts')
    expect(payload).toMatchObject({ title: 'A community update', summary: 'A short introduction to the update.', kind: 'Article', programmeId: null, publish: false })
    expect(payload.bodyHtml).toContain('<h2>The delivery plan</h2>')
    expect(payload.bodyHtml).toContain('<strong>local families</strong>')
    expect(payload.bodyHtml).toContain('<ul>')
    expect(new Headers(options?.headers).get('Authorization')).toBe('Bearer post-editor-admin')
  })

  it('uses the latest version for subsequent saves and restores formatting on remount', async () => {
    const api = mockApi(); let view = visit('/admin/posts/7/edit')
    await paste('More details', '<h3>More details</h3><p>Keep the <em>formatting</em>.</p>')
    fireEvent.click(screen.getByRole('button', { name: 'Save Draft' }))
    await screen.findByText('Draft saved.')
    fireEvent.change(screen.getByLabelText('Summary'), { target: { value: 'An updated introduction.' } })
    fireEvent.click(screen.getByRole('button', { name: 'Save Draft' }))
    await waitFor(() => expect(writes(api.fetcher)).toHaveLength(2))
    await screen.findByText('Draft saved.')
    expect(JSON.parse(String(writes(api.fetcher)[0][1]?.body)).rowVersion).toBe(version)
    expect(JSON.parse(String(writes(api.fetcher)[1][1]?.body)).rowVersion).toBe('AAAAAAAAAAI=')
    await waitFor(() => expect(api.read().rowVersion).toBe('AAAAAAAAAAM='))
    view.unmount(); view = visit('/admin/posts/7/edit')
    const editor = await screen.findByRole('textbox', { name: 'Article body' })
    expect(editor.querySelector('h3')).toHaveTextContent('More details')
    expect(editor.querySelector('em')).toHaveTextContent('formatting')
    expect(screen.getByLabelText('Summary')).toHaveValue('An updated introduction.')
    view.unmount()
  })

  it('previews the current unsaved article without saving or publishing it', async () => {
    const api = mockApi(); visit('/admin/posts/7/edit')
    await paste('Preview heading', '<h2>Preview heading</h2><p>A <strong>current draft</strong>.</p>')
    fireEvent.change(screen.getByLabelText('Title'), { target: { value: 'Unsaved title' } })
    fireEvent.click(screen.getByRole('button', { name: 'Preview' }))
    const preview = await screen.findByRole('dialog', { name: 'Preview Article' })
    expect(within(preview).getByRole('heading', { name: 'Unsaved title' })).toBeInTheDocument()
    expect(within(preview).getByRole('heading', { name: 'Preview heading' })).toBeInTheDocument()
    expect(preview.querySelector('strong')).toHaveTextContent('current draft')
    expect(writes(api.fetcher)).toHaveLength(0)
    expect(api.read().content.bodyHtml).toBe(originalContent.bodyHtml)
  })

  it('rejects an empty Tiptap article for publishing while allowing a title-only draft', async () => {
    const api = mockApi(); visit('/admin/posts/new'); await fillTitleAndSummary()
    await screen.findByRole('textbox', { name: 'Article body' })
    fireEvent.click(screen.getByRole('button', { name: 'Publish' }))
    expect(await screen.findByRole('alert')).toHaveTextContent(/summary and article body/i)
    expect(writes(api.fetcher)).toHaveLength(0)
    fireEvent.click(screen.getByRole('button', { name: 'Save Draft' }))
    await screen.findByText('Draft saved.')
    expect(JSON.parse(String(writes(api.fetcher)[0][1]?.body)).publish).toBe(false)
  })

  it('publishes a formatted article only through the explicit publish action', async () => {
    const api = mockApi(); visit('/admin/posts/new'); await fillTitleAndSummary()
    await paste('Our progress', '<h2>Our progress</h2><p>A <strong>completed milestone</strong>.</p>')
    fireEvent.click(screen.getByRole('button', { name: 'Publish' }))
    await screen.findByText('Post published.')
    const payload = JSON.parse(String(writes(api.fetcher)[0][1]?.body))
    expect(payload.publish).toBe(true)
    expect(payload.bodyHtml).toContain('<h2>Our progress</h2>')
    expect(payload.bodyHtml).toContain('<strong>completed milestone</strong>')
    expect(screen.getByRole('button', { name: 'Update Post' })).toBeInTheDocument()
  })

  it('retains rich text and the unsaved guard after a concurrency rejection', async () => {
    const api = mockApi((url, options) => url.endsWith('/api/admin/posts/7') && options?.method === 'PUT' ? json({ title: 'Phiên bản đã thay đổi. Vui lòng tải lại.' }, 409) : undefined)
    visit('/admin/posts/7/edit'); await paste('Keep my changes', '<h2>Keep my changes</h2><p>Do not discard this paragraph.</p>')
    fireEvent.click(screen.getByRole('button', { name: 'Save Draft' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Phiên bản đã thay đổi')
    expect(screen.getByRole('textbox', { name: 'Article body' }).querySelector('h2')).toHaveTextContent('Keep my changes')
    const unload = new Event('beforeunload', { cancelable: true }); window.dispatchEvent(unload)
    expect(unload.defaultPrevented).toBe(true)
    expect(api.read().content.bodyHtml).toBe(originalContent.bodyHtml)
  })

  it('blocks saves during an inline upload and saves its caption and alternative text afterwards', async () => {
    let finish: (url: string) => void = () => {}
    vi.mocked(uploadArticleImage).mockImplementation((_file, progress) => { progress(45); return new Promise(resolve => { finish = resolve }) })
    const api = mockApi(); visit('/admin/posts/7/edit'); await paste('Before the photo.')
    chooseImage()
    await waitFor(() => expect(screen.getByRole('button', { name: 'Save Draft' })).toBeDisabled())
    expect(screen.getByRole('button', { name: 'Publish' })).toBeDisabled()
    expect(writes(api.fetcher)).toHaveLength(0)
    await act(async () => finish(image))
    fireEvent.change(await screen.findByLabelText('Alternative Text'), { target: { value: 'Volunteers prepare supplies' } })
    fireEvent.change(screen.getByLabelText('Caption'), { target: { value: 'Ready for delivery.' } })
    fireEvent.click(screen.getByRole('button', { name: 'Save Draft' }))
    await screen.findByText('Draft saved.')
    const payload = JSON.parse(String(writes(api.fetcher)[0][1]?.body))
    expect(payload.bodyHtml).toContain(image)
    expect(payload.bodyHtml).toContain('alt="Volunteers prepare supplies"')
    expect(payload.bodyHtml).toContain('<figcaption>Ready for delivery.</figcaption>')
    expect(payload.bodyHtml).not.toContain('data-article-upload')
  })

  it('preserves a selected photo and its metadata when replacement fails', async () => {
    vi.mocked(uploadArticleImage).mockResolvedValueOnce(image).mockRejectedValueOnce(new Error('Không tải được ảnh thay thế.'))
    const api = mockApi(); visit('/admin/posts/7/edit'); await paste('Keep this paragraph.')
    chooseImage('original.png')
    fireEvent.change(await screen.findByLabelText('Alternative Text'), { target: { value: 'Original photo' } })
    fireEvent.change(screen.getByLabelText('Caption'), { target: { value: 'Original caption' } })
    chooseImage('replacement.png')
    expect(await screen.findByRole('alert')).toHaveTextContent('Không tải được ảnh thay thế')
    expect(screen.getByRole('textbox', { name: 'Article body' })).toHaveTextContent('Keep this paragraph.')
    expect(screen.getByRole('textbox', { name: 'Article body' })).toHaveTextContent('Original caption')
    fireEvent.click(screen.getByRole('button', { name: 'Save Draft' }))
    await screen.findByText('Draft saved.')
    expect(api.read().content.bodyHtml).toContain(image)
    expect(api.read().content.bodyHtml).toContain('Original photo')
    expect(api.read().content.bodyHtml).toContain('Original caption')
  })

  it('locks post fields and selected-image/link controls until a pending save completes', async () => {
    let finish: (response: Response) => void = () => {}
    const api = mockApi((url, options) => url.endsWith('/api/admin/posts/7') && options?.method === 'PUT' ? new Promise<Response>(resolve => { finish = resolve }) : undefined)
    vi.mocked(uploadArticleImage).mockResolvedValue(image)
    visit('/admin/posts/7/edit'); await paste('A draft with a photo.')
    chooseImage(); await screen.findByLabelText('Alternative Text')
    fireEvent.click(screen.getByRole('button', { name: 'Link' }))
    await screen.findByLabelText('HTTP(S) link URL')
    fireEvent.click(screen.getByRole('button', { name: 'Save Draft' }))
    await waitFor(() => expect(screen.getByLabelText('Title')).toBeDisabled())
    expect(screen.getByLabelText('Summary')).toBeDisabled()
    expect(screen.getByLabelText('Post Type')).toBeDisabled()
    expect(screen.getByLabelText('Alternative Text')).toBeDisabled()
    expect(screen.getByLabelText('Caption')).toBeDisabled()
    expect(screen.getByLabelText('HTTP(S) link URL')).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Apply Link' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Remove Image' })).toBeDisabled()
    await waitFor(() => expect(screen.getByRole('textbox', { name: 'Article body' })).toHaveAttribute('contenteditable', 'false'))
    const payload = JSON.parse(String(writes(api.fetcher)[0][1]?.body))
    await act(async () => finish(json({ ...original, content: payload, rowVersion: 'AAAAAAAAAAI=' })))
    await screen.findByText('Draft saved.')
    expect(screen.getByLabelText('Title')).toBeEnabled()
  })
})
