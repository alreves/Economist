import http from 'node:http'
import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

const AUTH_TARGET = 'http://localhost:5034'

function checkSession(cookie) {
  return new Promise((resolve, reject) => {
    const request = http.get(
      AUTH_TARGET + '/api/account/me',
      { headers: cookie ? { cookie } : {} },
      (response) => {
        response.resume()
        resolve(response.statusCode || 500)
      },
    )

    request.on('error', reject)
  })
}

function authGate() {
  return {
    name: 'economist-auth-gate',
    apply: 'serve',
    configureServer(server) {
      server.middlewares.use(async (req, res, next) => {
        const requestUrl = req.url || '/'
        const pathname = new URL(requestUrl, AUTH_TARGET).pathname

        if (
          pathname === '/login' ||
          pathname === '/health' ||
          pathname.startsWith('/organization-api/') ||
          pathname.startsWith('/articles-api/') ||
          pathname.startsWith('/fixed-expenses-api/') ||
          pathname.startsWith('/register-api/') ||
          pathname.startsWith('/service-provision-api/') ||
          pathname.startsWith('/actual-service-quantities-api/') ||
          pathname.startsWith('/actual-service-quantities-register-api/') ||
          pathname.startsWith('/expense-distribution-register-api/') ||
          pathname.startsWith('/service-cost-calculations-api/') ||
          pathname.startsWith('/income-expenses-api/') ||
          pathname.startsWith('/user-settings-api/') ||
          pathname.startsWith('/api/') ||
          pathname.startsWith('/connect/')
        ) {
          next()
          return
        }

        try {
          const status = await checkSession(req.headers.cookie)

          if (status >= 200 && status < 300) {
            next()
          } else if (status === 401) {
            res.statusCode = 302
            res.setHeader('Location', `/login?ReturnUrl=${encodeURIComponent(requestUrl)}`)
            res.end()
          } else {
            res.statusCode = 503
            res.end('Сервис аутентификации недоступен')
          }
        } catch {
          res.statusCode = 503
          res.end('Сервис аутентификации недоступен')
        }
      })
    },
  }
}

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [authGate(), vue()],
  server: {
    port: 5173,
    proxy: {
      // Auth server (OpenIddict) endpoints
      '/login': {
        target: AUTH_TARGET,
        changeOrigin: true,
      },
      '/connect': {
        target: AUTH_TARGET,
        changeOrigin: true,
      },
      '/api/account': {
        target: AUTH_TARGET,
        changeOrigin: true,
      },
      '/organization-api': {
        target: 'http://localhost:5035',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/organization-api/, ''),
      },
      '/articles-api': {
        target: 'http://localhost:5038',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/articles-api/, ''),
      },
      '/fixed-expenses-api': {
        target: 'http://localhost:5037',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/fixed-expenses-api/, ''),
      },
      '/register-api': {
        target: 'http://localhost:5036',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/register-api/, ''),
      },
      '/user-settings-api': {
        target: 'http://localhost:5039',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/user-settings-api/, ''),
      },
      '/service-provision-api': {
        target: 'http://localhost:5040',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/service-provision-api/, ''),
      },
      '/actual-service-quantities-api': {
        target: 'http://localhost:5042',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/actual-service-quantities-api/, ''),
      },
      '/actual-service-quantities-register-api': {
        target: 'http://localhost:5044',
        changeOrigin: true,
        rewrite: (path) =>
          path.replace(/^\/actual-service-quantities-register-api/, ''),
      },
      '/expense-distribution-register-api': {
        target: 'http://localhost:5045',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/expense-distribution-register-api/, ''),
      },
      '/service-cost-calculations-api': {
        target: 'http://localhost:5043',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/service-cost-calculations-api/, ''),
      },
      '/income-expenses-api': {
        target: 'http://localhost:5041',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/income-expenses-api/, ''),
      },
    },
  },
})

