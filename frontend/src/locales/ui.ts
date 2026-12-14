import english from './en.json'

export type UiLanguage = 'en' | 'vi'
// Content entered by administrators is deliberately never passed through this catalogue.
export function translateUi(text: string, language: UiLanguage): string {
  if (language === 'vi') return text
  const trimmed = text.trim()
  const translated = (english as Record<string, string>)[trimmed]
  return translated ? text.replace(trimmed, translated) : text
}
export function useUiText() {
  const language = useUiLanguage()
  return (text: string) => translateUi(text, language)
}
export function useUiLanguage(): UiLanguage {
  return 'en'
}
