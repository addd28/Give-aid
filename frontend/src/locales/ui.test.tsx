import { fireEvent, render, screen } from '@testing-library/react'
import { Link, MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it } from 'vitest'
import { useUiText } from './ui'
import { DataState, Pagination } from '../components/DataStates'

function CopyProbe() {
  const t = useUiText()
  return <><h1>{t('Quyên góp mới')}</h1><p>{'Nội dung Admin nhập: Tết 2026 — 40 học sinh.'}</p>
    <DataState loading retry={() => {}} /><Pagination page={1} totalCount={20} pageSize={12} onChange={() => {}} />
    <Link to="/admin/content">Open Admin</Link><Link to="/programmes">Open Public Site</Link></>
}
describe('English public and admin interface', () => {
  it('uses English after navigation and preserves administrator content verbatim', () => {
    render(<MemoryRouter initialEntries={['/programmes']}><Routes><Route path="*" element={<CopyProbe />} /></Routes></MemoryRouter>)
    expect(screen.getByRole('heading', { name: 'New Donation' })).toBeInTheDocument()
    expect(screen.getByText('Loading information…')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Next' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('link', { name: 'Open Admin' }))
    expect(screen.getByRole('heading', { name: 'New Donation' })).toBeInTheDocument()
    expect(screen.getByText('Loading information…')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Next' })).toBeInTheDocument()
    expect(screen.getByText('Nội dung Admin nhập: Tết 2026 — 40 học sinh.')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('link', { name: 'Open Public Site' }))
    expect(screen.getByRole('heading', { name: 'New Donation' })).toBeInTheDocument()
  })
})
