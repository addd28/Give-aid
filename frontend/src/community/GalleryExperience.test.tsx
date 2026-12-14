import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { AppRoutes } from '../App'
import { setSession } from '../auth/session'
import type { GalleryImage } from '../shared/community'
import { orderedGallery } from './galleryData'

const programme = { id: 4, title: 'Cùng đến trường', slug: 'den-truong', description: 'Bài viết đầy đủ về hành trình đến trường.', ngoName: 'NGO Giáo dục', status: 'Ongoing', endsAtUtc: '2099-01-01T00:00:00Z' }
const photo: GalleryImage = { id: 1, programmeId: 4, programmeUpdateId: null, programmeTitle: programme.title, updateTitle: null, imageUrl: '/api/media/photo1.png', caption: 'Khoảnh khắc đầu tiên', displayOrder: 0, createdAtUtc: '2026-11-01T00:00:00Z' }
const page = (items: unknown[], totalCount = items.length) => ({ items, totalCount })
const response = (value: unknown, status = 200) => new Response(JSON.stringify(value), { status, headers: { 'Content-Type': 'application/json' } })
type Handler = (url: string, options?: RequestInit) => Response | Promise<Response> | undefined
function mockApi(handler: Handler = () => undefined) {
  const fetcher = vi.fn((url: string, options?: RequestInit) => {
    const custom = handler(url, options)
    if (custom) return Promise.resolve(custom)
    if (url.endsWith('/api/settings')) return Promise.resolve(response({ siteName: 'Give-AID' }))
    if (url.endsWith('/api/admin/programmes/4') || url.endsWith('/api/programmes/den-truong')) return Promise.resolve(response(programme))
    if (/\/api\/(admin\/)?programmes\?/.test(url)) return Promise.resolve(response(page([programme])))
    if (/\/api\/(admin\/)?gallery\?/.test(url)) return Promise.resolve(response(page([photo])))
    if (url.includes('/api/media/')) return Promise.resolve(new Response(new Uint8Array([1, 2, 3]), { headers: { 'Content-Type': 'image/png' } }))
    return Promise.resolve(response({ title: 'Không tìm thấy' }, 404))
  })
  vi.stubGlobal('fetch', fetcher); return fetcher
}
function visit(path: string) { return render(<MemoryRouter initialEntries={[path]}><AppRoutes /></MemoryRouter>) }
function admin() { setSession({ accessToken: 'gallery-admin', expiresAtUtc: new Date(Date.now() + 1800000).toISOString(), user: { id: 7, fullName: 'Admin', email: 'admin@example.invalid', phone: null, occupation: null, organizationName: null, role: 'Admin', isActive: true, createdAtUtc: '2026-01-01T00:00:00Z', rowVersion: 'version' } }) }
function mutations(fetcher: ReturnType<typeof mockApi>, method: string) { return fetcher.mock.calls.filter(([, options]) => options?.method === method) }
beforeEach(() => { vi.stubGlobal('URL', Object.assign(class extends URL {}, { createObjectURL: vi.fn(() => 'blob:gallery'), revokeObjectURL: vi.fn() })) })
afterEach(() => { setSession(null); vi.unstubAllGlobals(); vi.restoreAllMocks() })

describe('public gallery stories', () => {
  it('opens a full article for the exact programme ID, navigates photos and restores focus on close', async () => {
    const second = { ...photo, id: 2, caption: 'Photo thứ hai', imageUrl: '/api/media/photo2.png', displayOrder: 1 }
    const fetcher = mockApi(url => {
      if (url.includes('/api/gallery?')) return response(page([second, photo]))
      if (url.includes('/api/programmes?')) return response(page([{ ...programme, id: 99, slug: 'wrong' }, programme]))
    })
    visit('/gallery')
    const trigger = await screen.findByRole('button', { name: `View photo and story: ${photo.caption}` })
    trigger.focus(); fireEvent.click(trigger)
    const dialog = screen.getByRole('dialog', { name: 'Photos and Stories' })
    expect(await within(dialog).findByText(programme.description)).toBeInTheDocument()
    expect(within(dialog).getByRole('link', { name: 'View Campaign' })).toHaveAttribute('href', '/programmes/den-truong')
    expect(fetcher.mock.calls.some(([url]) => url.endsWith('/programmes/wrong'))).toBe(false)
    fireEvent.keyDown(dialog, { key: 'ArrowRight' })
    expect(within(dialog).getByText('Photo 2 / 2')).toBeInTheDocument()
    expect(within(dialog).getByRole('img', { name: second.caption })).toHaveAttribute('src', 'http://localhost:5080/api/media/photo2.png')
    fireEvent(dialog, new Event('cancel', { cancelable: true }))
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(trigger).toHaveFocus()
    expect(document.body.style.overflow).toBe('')
    expect(fetcher.mock.calls.some(([url]) => url.includes('/api/admin/'))).toBe(false)
  })
  it('resolves an update by its ID across pages and never renders another article with the same title', async () => {
    const row = { ...photo, programmeId: null, programmeUpdateId: 88, updateTitle: 'Kết quả chương trình' }
    const other = { ...programme, id: 99, slug: 'other' }
    const updates = Array.from({ length: 50 }, (_, index) => ({ id: index + 100, content: 'Bài khác', title: 'Cùng tên' }))
    const fetcher = mockApi(url => {
      if (url.includes('/api/gallery?')) return response(page([row]))
      if (url.includes('/api/programmes?')) return response(page([other, programme]))
      if (url.includes('/other/updates?')) return response(page([]))
      if (url.includes('/den-truong/updates?')) return response(page(new URL(url).searchParams.get('page') === '2' ? [{ id: 88, title: row.updateTitle, content: '<script>Văn bản bài viết</script>', publishedAtUtc: '2026-11-01T00:00:00Z' }] : updates, 51))
    })
    visit('/gallery'); fireEvent.click(await screen.findByRole('button', { name: `View photo and story: ${photo.caption}` }))
    const dialog = await screen.findByRole('dialog')
    expect(await within(dialog).findByText('<script>Văn bản bài viết</script>')).toBeInTheDocument()
    expect(within(dialog).queryByText('Bài khác')).not.toBeInTheDocument()
    expect(dialog.querySelector('script')).toBeNull()
    expect(fetcher.mock.calls.some(([url]) => url.includes('/den-truong/updates?page=2&pageSize=50'))).toBe(true)
    expect(fetcher.mock.calls.some(([url]) => url.includes('/api/admin/'))).toBe(false)
  })
  it('keeps the photo readable and shows an honest fallback when its article is unavailable', async () => {
    mockApi(url => url.includes('/api/programmes?') ? response(page([])) : undefined)
    visit('/gallery'); fireEvent.click(await screen.findByRole('button', { name: `View photo and story: ${photo.caption}` }))
    const dialog = await screen.findByRole('dialog')
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('no longer public')
    expect(within(dialog).getByRole('img', { name: photo.caption! })).toBeInTheDocument()
    expect(within(dialog).queryByRole('link', { name: 'View Campaign' })).not.toBeInTheDocument()
  })
  it('filters public photos without using the admin programme directory', async () => {
    const fetcher = mockApi(); visit('/gallery')
    const combo = screen.getByRole('combobox', { name: 'Explore by Campaign' })
    fireEvent.focus(combo); fireEvent.click(await screen.findByRole('option', { name: programme.title }))
    await waitFor(() => expect(fetcher.mock.calls.some(([url]) => url.includes('/api/gallery?') && url.includes('programmeId=4'))).toBe(true))
    expect(fetcher.mock.calls.some(([url]) => url.includes('/api/admin/'))).toBe(false)
  })
})

describe('quick gallery uploads and ordering', () => {
  it('orders tied positions by ID without mutating the server result', () => {
    const rows = [{ ...photo, id: 8 }, { ...photo, id: 3 }, { ...photo, id: 2, displayOrder: 1 }]
    expect(orderedGallery(rows).map(row => row.id)).toEqual([3, 8, 2])
    expect(rows.map(row => row.id)).toEqual([8, 3, 2])
  })
  it('appends a single photo after the existing last order using the unchanged multipart owner fields', async () => {
    admin()
    const fetcher = mockApi((url, options) => {
      if (url.includes('/api/admin/gallery?')) return response(page([{ ...photo, displayOrder: 9 }]))
      if (url.endsWith('/api/admin/gallery') && options?.method === 'POST') return response(photo, 201)
    })
    visit('/admin/gallery?programme=4'); fireEvent.click(await screen.findByRole('button', { name: "Upload Image" }))
    const dialog = await screen.findByRole('dialog')
    fireEvent.change(within(dialog).getByLabelText("Image File"), { target: { files: [new File(['a'], 'a.png', { type: 'image/png' })] } })
    fireEvent.submit(within(dialog).getByRole('button', { name: "Upload Image" }).closest('form')!)
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    const body = mutations(fetcher, 'POST')[0][1]!.body as FormData
    expect(body.get('displayOrder')).toBe('10')
    expect(body.get('programmeId')).toBe('4')
    expect(body.has('programmeUpdateId')).toBe(false)
  })
  it('uploads a batch in sequence across all existing pages and retries only failed files', async () => {
    admin(); let secondAttempts = 0
    const rows = Array.from({ length: 50 }, (_, index) => ({ ...photo, id: index + 10, displayOrder: index }))
    const fetcher = mockApi((url, options) => {
      if (url.includes('/api/admin/gallery?')) {
        const query = new URL(url).searchParams
        return response(query.get('pageSize') === '50' ? page(query.get('page') === '2' ? [{ ...photo, id: 99, displayOrder: 70 }] : rows, 51) : page([photo]))
      }
      if (url.endsWith('/api/admin/gallery') && options?.method === 'POST') {
        const body = options.body as FormData
        if ((body.get('file') as File).name === 'second.jpg' && ++secondAttempts === 1) return response({ title: 'Tệp thứ hai chưa lưu được.' }, 400)
        return response(photo, 201)
      }
    })
    visit('/admin/gallery?programme=4'); fireEvent.click(await screen.findByRole('button', { name: "Upload Multiple Images" }))
    const dialog = await screen.findByRole('dialog')
    fireEvent.change(within(dialog).getByLabelText("Choose Images"), { target: { files: [new File(['a'], 'first.png', { type: 'image/png' }), new File(['b'], 'second.jpg', { type: 'image/jpeg' })] } })
    fireEvent.change(within(dialog).getByLabelText(/Shared Public Caption/), { target: { value: 'Bộ ảnh mới' } })
    fireEvent.submit(within(dialog).getByRole('button', { name: 'Upload 2 images' }).closest('form')!)
    await within(dialog).findByText('Tệp thứ hai chưa lưu được.')
    expect(mutations(fetcher, 'POST')).toHaveLength(2)
    fireEvent.submit(within(dialog).getByRole('button', { name: "Retry Failed Uploads" }).closest('form')!)
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    const bodies = mutations(fetcher, 'POST').map(([, options]) => options!.body as FormData)
    expect(bodies.map(body => (body.get('file') as File).name)).toEqual(['first.png', 'second.jpg', 'second.jpg'])
    expect(bodies.map(body => body.get('displayOrder'))).toEqual(['71', '72', '72'])
    expect(bodies.every(body => body.get('programmeId') === '4' && !body.has('programmeUpdateId') && body.get('caption') === 'Bộ ảnh mới')).toBe(true)
    expect(new Headers(mutations(fetcher, 'POST')[0][1]!.headers).has('Content-Type')).toBe(false)
  })
  it('reorders only on save and preserves freshly changed captions', async () => {
    admin(); let listReads = 0
    let rows = [photo, { ...photo, id: 2, displayOrder: 1, caption: 'Ảnh thứ hai' }]
    const fetcher = mockApi((url, options) => {
      if (url.includes('/api/admin/gallery?')) {
        if (new URL(url).searchParams.get('pageSize') === '50' && ++listReads === 2) rows = rows.map(row => row.id === 2 ? { ...row, caption: 'Chú thích vừa được cập nhật' } : row)
        return response(page(rows))
      }
      if (url.includes('/api/admin/gallery/') && options?.method === 'PUT') {
        const id = Number(url.split('/').at(-1)); const body = JSON.parse(options.body as string)
        rows = rows.map(row => row.id === id ? { ...row, ...body } : row); return response(rows.find(row => row.id === id))
      }
    })
    visit('/admin/gallery?programme=4'); fireEvent.click(await screen.findByRole('button', { name: "Reorder Images" }))
    const dialog = await screen.findByRole('dialog')
    fireEvent.click(await within(dialog).findByRole('button', { name: 'Move image 2 up' }))
    expect(mutations(fetcher, 'PUT')).toHaveLength(0)
    fireEvent.click(within(dialog).getByRole('button', { name: "Save Order" }))
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    const calls = mutations(fetcher, 'PUT')
    expect(calls.map(([url]) => url.split('/').at(-1))).toEqual(['2', '1'])
    expect(JSON.parse(calls[0][1]!.body as string)).toEqual({ caption: 'Chú thích vừa được cập nhật', displayOrder: 0 })
    expect(rows.find(row => row.id === 1)!.displayOrder).toBe(1)
  })
  it('rejects an outdated reorder without writing over changes from another admin', async () => {
    admin(); let reads = 0
    const fetcher = mockApi(url => {
      if (url.includes('/api/admin/gallery?')) return response(page([{ ...photo, displayOrder: new URL(url).searchParams.get('pageSize') === '50' && ++reads > 1 ? 9 : 0 }]))
    })
    visit('/admin/gallery?programme=4'); fireEvent.click(await screen.findByRole('button', { name: "Reorder Images" }))
    const dialog = await screen.findByRole('dialog')
    await within(dialog).findByRole('button', { name: 'Move image 1 up' })
    fireEvent.click(within(dialog).getByRole('button', { name: "Save Order" }))
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('The gallery changed')
    expect(mutations(fetcher, 'PUT')).toHaveLength(0)
  })
  it('reports a partial reorder and retries only the remaining writes', async () => {
    admin(); let fail = true
    let rows = [photo, { ...photo, id: 2, displayOrder: 1, caption: 'Ảnh thứ hai' }]
    const fetcher = mockApi((url, options) => {
      if (url.includes('/api/admin/gallery?')) return response(page(rows))
      if (url.includes('/api/admin/gallery/') && options?.method === 'PUT') {
        const id = Number(url.split('/').at(-1))
        if (id === 1 && fail) { fail = false; return response({ title: 'Chưa lưu được ảnh tiếp theo.' }, 500) }
        const body = JSON.parse(options.body as string)
        rows = rows.map(row => row.id === id ? { ...row, ...body } : row)
        return response(rows.find(row => row.id === id))
      }
    })
    visit('/admin/gallery?programme=4'); fireEvent.click(await screen.findByRole('button', { name: "Reorder Images" }))
    const dialog = await screen.findByRole('dialog')
    fireEvent.click(await within(dialog).findByRole('button', { name: 'Move image 2 up' }))
    fireEvent.click(within(dialog).getByRole('button', { name: "Save Order" }))
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('Saved 1 images. Some changes are still unsaved.')
    fireEvent.click(within(dialog).getByRole('button', { name: "Save Order" }))
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(mutations(fetcher, 'PUT').map(([url]) => url.split('/').at(-1))).toEqual(['2', '1', '1'])
  })
})
