<script setup>
import { computed, ref } from 'vue'

const tabs = [
  { id: 'analyzer', label: 'Analyzer', icon: '文' },
  { id: 'history', label: 'History', icon: '履' },
  { id: 'settings', label: 'Settings', icon: '設' }
]
const activeTab = ref('analyzer')
const sentenceInput = ref('')
const loading = ref(false)
const error = ref('')
const analysis = ref(null)
const selected = ref({ title: '', values: {} })
const history = ref(readJson('kaiseki.sentences', []))
const apiKey = ref(localStorage.getItem('kaiseki.geminiKey') || '')
const useGemini = ref(localStorage.getItem('kaiseki.useGemini') !== 'false')
const notice = ref('')
const endpoint = import.meta.env.VITE_ANALYZER_API_URL || ''

const demo = {
  '日本語の解析します。': {
    translation: 'I will analyze Japanese.',
    grammar: 'A polite sentence expressing an intention to analyze Japanese.',
    phrases: {
      '日本語の': {
        translation: 'Japanese',
        grammar: 'Noun phrase marked by の.',
        words: {
          日本語: { definition: 'Japanese language', furigana: 'にほんご', original_form: '日本語', type: 'noun', grammar: 'Noun' },
          の: { definition: 'of', furigana: 'の', original_form: 'の', type: 'particle', grammar: 'Possessive particle' }
        }
      },
      '解析します': {
        translation: 'will analyze',
        grammar: 'Polite form of 解析する.',
        words: {
          解析: { definition: 'analysis', furigana: 'かいせき', original_form: '解析する', type: 'verb', grammar: 'Suru verb stem' },
          します: { definition: 'to do', furigana: 'します', original_form: 'する', type: 'verb', grammar: 'Polite auxiliary' }
        }
      }
    }
  }
}

const currentSentence = computed(() => analysis.value ? Object.keys(analysis.value)[0] : '')
const currentValues = computed(() => currentSentence.value ? analysis.value[currentSentence.value] : null)
const sentenceGroups = computed(() => {
  if (!currentValues.value) return []
  let remaining = currentSentence.value
  return Object.entries(currentValues.value.phrases || {}).map(([phrase, values]) => {
    const words = Object.entries(values.words || {}).map(([word, wordValues]) => {
      const index = remaining.indexOf(word)
      const missed = index > 0 ? [...remaining.slice(0, index)] : []
      if (index >= 0) remaining = remaining.slice(index + word.length)
      return { word, values: wordValues, missed }
    })
    return { phrase, values, words }
  })
})

function readJson(key, fallback) {
  try { return JSON.parse(localStorage.getItem(key) || JSON.stringify(fallback)) } catch { return fallback }
}
function saveHistory() { localStorage.setItem('kaiseki.sentences', JSON.stringify(history.value)) }
function toast(message) {
  notice.value = message
  window.setTimeout(() => { if (notice.value === message) notice.value = '' }, 2800)
}
function selectItem(title, values) { selected.value = { title, values: values || {} } }
function parseResponse(value) {
  if (typeof value === 'object') return value
  const cleaned = value.replace(/```json|```/g, '').trim()
  try { return JSON.parse(cleaned) } catch {
    try { return JSON.parse(`${cleaned}}`) } catch { throw new Error('The analyzer returned invalid JSON.') }
  }
}
async function analyze() {
  const text = sentenceInput.value.trim() || '日本語の解析します。'
  sentenceInput.value = text
  loading.value = true
  error.value = ''
  analysis.value = null
  selected.value = { title: '', values: {} }
  try {
    let result
    if (endpoint) {
      const headers = { 'Content-Type': 'application/json' }
      if (apiKey.value && useGemini.value) headers.Authorization = `Bearer ${apiKey.value}`
      const response = await fetch(endpoint, { method: 'POST', headers, body: JSON.stringify({ name: text }) })
      if (!response.ok) throw new Error(`Analyzer request failed (${response.status}).`)
      result = parseResponse(await response.text())
    } else {
      await new Promise(resolve => setTimeout(resolve, 450))
      result = demo[text] ? { [text]: demo[text] } : { [text]: { translation: 'Demo mode: configure VITE_ANALYZER_API_URL to analyze this sentence.', grammar: 'No remote analyzer is configured.', phrases: {} } }
    }
    analysis.value = result
    const firstPhrase = Object.entries(result[Object.keys(result)[0]]?.phrases || {})[0]
    const firstWord = firstPhrase ? Object.entries(firstPhrase[1].words || {})[0] : null
    selectItem(firstWord?.[0] || Object.keys(result)[0], firstWord?.[1] || result[Object.keys(result)[0]])
    if (!history.value.some(item => item.text === Object.keys(result)[0])) {
      history.value.unshift({ text: Object.keys(result)[0], date: new Date().toISOString(), data: result })
      saveHistory()
    }
  } catch (e) {
    error.value = e.message
  } finally { loading.value = false }
}
function openHistory(item) {
  analysis.value = item.data
  sentenceInput.value = item.text
  const firstPhrase = Object.entries(item.data[item.text]?.phrases || {})[0]
  const firstWord = firstPhrase ? Object.entries(firstPhrase[1].words || {})[0] : null
  selectItem(firstWord?.[0] || item.text, firstWord?.[1] || item.data[item.text])
  activeTab.value = 'analyzer'
}
function removeHistory(item) {
  history.value = history.value.filter(entry => entry !== item)
  saveHistory()
}
function saveKey() {
  localStorage.setItem('kaiseki.geminiKey', apiKey.value)
  toast('Gemini key saved')
}
function deleteKey() {
  apiKey.value = ''
  localStorage.removeItem('kaiseki.geminiKey')
  toast('Gemini key deleted')
}
function toggleGemini() {
  if (useGemini.value && !apiKey.value) {
    useGemini.value = false
    toast('Enter a Gemini key before enabling this option')
  }
  localStorage.setItem('kaiseki.useGemini', String(useGemini.value))
}
function backup() {
  const blob = new Blob([JSON.stringify(history.value, null, 2)], { type: 'application/json' })
  const link = document.createElement('a')
  link.href = URL.createObjectURL(blob)
  link.download = `KaiSeki_Backup_${new Date().toISOString().replace(/[:.]/g, '-')}.json`
  link.click()
  URL.revokeObjectURL(link.href)
}
function restore(event) {
  const file = event.target.files?.[0]
  if (!file) return
  const reader = new FileReader()
  reader.onload = () => {
    try {
      const restored = JSON.parse(reader.result)
      if (!Array.isArray(restored)) throw new Error()
      history.value = restored.filter(item => item && item.text && item.data)
      saveHistory()
      toast('History restored')
    } catch { toast('Could not restore that file') }
  }
  reader.readAsText(file)
  event.target.value = ''
}
</script>

<template>
  <div class="app-shell">
    <header class="topbar">
      <div class="brand"><span class="brand-mark">解</span><div><strong>KaiSeki</strong><small>Japanese sentence analysis</small></div></div>
      <span class="status-dot" :class="{ online: endpoint }">{{ endpoint ? 'Connected' : 'Demo mode' }}</span>
    </header>

    <main class="content">
      <section v-if="activeTab === 'analyzer'" class="analyzer-page">
        <div class="page-heading"><p class="eyebrow">ANALYZER</p><h1>Understand every part.</h1><p>Enter a Japanese sentence to explore its translation, grammar, phrases, and words.</p></div>
        <form class="search-bar" @submit.prevent="analyze">
          <input v-model="sentenceInput" aria-label="Japanese sentence" placeholder="Input Japanese sentence" autocomplete="off" />
          <button type="submit" :disabled="loading">{{ loading ? 'Analyzing…' : 'Analyze' }}</button>
        </form>
        <p v-if="error" class="error">{{ error }}</p>
        <p v-else-if="!analysis && !loading" class="hint">Try 「日本語の解析します。」 or connect an analyzer endpoint in <code>.env</code>.</p>
        <div v-if="loading" class="loading"><span></span><span></span><span></span><p>Analyzing sentence…</p></div>
        <div v-if="currentValues" class="analysis-grid">
          <div class="sentence-panel">
            <button class="sentence-heading" :class="{ selected: selected.title === currentSentence }" @click="selectItem(currentSentence, currentValues)">{{ currentSentence }}</button>
            <div v-for="group in sentenceGroups" :key="group.phrase" class="phrase-group" :class="{ selected: selected.title === group.phrase }" @click="selectItem(group.phrase, group.values)">
              <div v-for="part in group.words" :key="part.word">
                <div v-if="part.missed.length" class="missed-chars"><span v-for="character in part.missed" :key="character">{{ character }}</span></div>
                <button class="word-strip" :class="{ selected: selected.title === part.word }" @click.stop="selectItem(part.word, part.values)">
                  <span v-for="character in part.word" :key="character">{{ character }}</span>
                </button>
              </div>
            </div>
          </div>
          <aside class="info-panel">
            <div v-if="selected.title" class="details"><h2>{{ selected.title }}</h2><details v-for="(value, key) in selected.values" :key="key" open><summary>{{ key }}<span>▽</span></summary><p>{{ value }}</p></details></div>
            <div v-else class="empty-details"><span>點</span><p>Select a sentence, phrase, or word to see its details.</p></div>
          </aside>
        </div>
      </section>

      <section v-else-if="activeTab === 'history'" class="page">
        <div class="page-heading"><p class="eyebrow">HISTORY</p><h1>Your sentences.</h1><p>Review and revisit your analyzed Japanese sentences.</p></div>
        <div v-if="history.length" class="history-list"><article v-for="item in history" :key="item.date + item.text" class="history-item" @click="openHistory(item)"><div><strong>{{ item.text }}</strong><small>{{ new Date(item.date).toLocaleString() }}</small></div><button class="delete-button" aria-label="Delete sentence" @click.stop="removeHistory(item)">×</button></article></div>
        <div v-else class="empty-state"><span>履</span><h2>No sentences yet</h2><p>Analyzed sentences will appear here.</p><button @click="activeTab = 'analyzer'">Analyze a sentence</button></div>
      </section>

      <section v-else class="page settings-page">
        <div class="page-heading"><p class="eyebrow">SETTINGS</p><h1>Make KaiSeki yours.</h1><p>Configure your analyzer and manage your local data.</p></div>
        <div class="settings-card"><label class="setting-row"><span><strong>Use my own API key</strong><small>Use Gemini directly for analysis.</small></span><input v-model="useGemini" type="checkbox" class="switch" @change="toggleGemini" /></label><label class="field-label" for="key">Gemini API key</label><input id="key" v-model="apiKey" type="password" placeholder="Paste your Gemini key" /><div class="button-row"><button @click="saveKey">Save key</button><button class="secondary" @click="deleteKey">Delete</button></div></div>
        <div class="settings-card"><h2>Data</h2><p class="muted">Your history is stored only in this browser. Back it up before clearing browser data.</p><div class="button-row"><button @click="backup">Backup history</button><label class="button secondary">Restore history<input type="file" accept="application/json,.json,.txt" hidden @change="restore" /></label></div></div>
      </section>
    </main>

    <nav class="tabbar" aria-label="Main navigation"><button v-for="tab in tabs" :key="tab.id" :class="{ active: activeTab === tab.id }" @click="activeTab = tab.id"><span>{{ tab.icon }}</span>{{ tab.label }}</button></nav>
    <div v-if="notice" class="toast">{{ notice }}</div>
  </div>
</template>
