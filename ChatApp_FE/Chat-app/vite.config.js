import react from '@vitejs/plugin-react'
import { defineConfig, transformWithOxc } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [
    react(),
    {
      name: 'jsx-in-js',
      enforce: 'pre',
      async transform(code, id) {
        if (!id.split('?')[0].endsWith('.js') || !id.replaceAll('\\', '/').includes('/src/')) return
        const result = await transformWithOxc(code, id, {
          lang: 'jsx',
          jsx: { runtime: 'automatic' },
        })
        return { code: result.code, map: result.map, moduleType: 'js' }
      },
    },
  ],
})
