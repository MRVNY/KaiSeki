# KaiSeki Vue

Vue 3/Vite translation of the KaiSeki .NET MAUI app. It includes the Analyzer,
History, and Settings tabs, interactive sentence/phrase/word details, browser
history persistence, and JSON backup/restore.

```sh
npm install
cp .env.example .env
npm run dev
```

Set `VITE_ANALYZER_API_URL` to the deployed analyzer endpoint to enable live
analysis. Without it, the app runs in demo mode and includes the original
sample sentence. Gemini keys and history stay in browser `localStorage`.
