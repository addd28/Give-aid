import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach } from 'vitest'

if (typeof window !== 'undefined') {
  window.scrollTo = () => {}
  if (typeof window.IntersectionObserver === 'undefined') {
    window.IntersectionObserver = class IntersectionObserver {
      readonly root = null
      readonly rootMargin = ''
      readonly thresholds = []
      disconnect() {}
      observe() {}
      takeRecords() { return [] }
      unobserve() {}
    } as unknown as typeof IntersectionObserver
  }
}

afterEach(cleanup)
