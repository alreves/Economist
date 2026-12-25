using Microsoft.AspNetCore.Mvc;

namespace Auth.Controllers;

public class HomeController : Controller
{
    // Simple hosted login page shown to users when they are challenged by the cookie scheme
    // (e.g. when the popup opens /connect/authorize without an existing session).
    [HttpGet("~/login")]
    public IActionResult Login()
    {
        return Content(LoginPageHtml(), "text/html; charset=utf-8");
    }

    private static string LoginPageHtml() => """
<!DOCTYPE html>
<html lang="ru">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Economist — Вход</title>
    <style>
      * { box-sizing: border-box; }
      body {
        font-family: system-ui, -apple-system, 'Segoe UI', Roboto, sans-serif;
        background: #f5f7fa;
        color: #1f2937;
        display: flex;
        align-items: center;
        justify-content: center;
        min-height: 100vh;
        margin: 0;
      }
      .card {
        background: #fff;
        border: 1px solid #e5e7eb;
        border-radius: 10px;
        padding: 28px;
        width: 320px;
        box-shadow: 0 10px 30px rgba(0, 0, 0, 0.08);
      }
      h1 { margin: 0 0 4px; font-size: 1.25rem; }
      p.sub { margin: 0 0 20px; color: #6b7280; font-size: 0.9rem; }
      label { display: block; font-size: 0.85rem; color: #6b7280; margin-bottom: 6px; }
      input {
        width: 100%;
        padding: 9px 11px;
        border: 1px solid #e5e7eb;
        border-radius: 6px;
        font: inherit;
        margin-bottom: 14px;
      }
      button {
        width: 100%;
        padding: 10px;
        border: 0;
        border-radius: 6px;
        background: #2563eb;
        color: #fff;
        font: inherit;
        cursor: pointer;
      }
      button:disabled { opacity: 0.6; cursor: not-allowed; }
      .error { color: #dc2626; font-size: 0.85rem; margin: 0 0 12px; }
      .hint { color: #6b7280; font-size: 0.8rem; margin-top: 14px; }
    </style>
  </head>
  <body>
    <div class="card">
      <h1>Economist</h1>
      <p class="sub">Войдите, чтобы продолжить</p>
      <form id="form">
        <p id="error" class="error" style="display: none"></p>
        <label for="username">Имя пользователя</label>
        <input id="username" name="username" autocomplete="username" required />
        <label for="password">Пароль</label>
        <input id="password" name="password" type="password" autocomplete="current-password" required />
        <button type="submit">Войти</button>
      </form>
      <p class="hint">Демо-пользователи: admin / user, пароль: Passw0rd!</p>
    </div>
    <script>
      ;(function () {
        var form = document.getElementById('form')
        var errorEl = document.getElementById('error')
        var button = form.querySelector('button')

        function getSafeReturnUrl() {
          var value = new URLSearchParams(window.location.search).get('ReturnUrl')
          if (!value || value.charAt(0) !== '/' || value.charAt(1) === '/' || value.indexOf('\\') !== -1) {
            return '/'
          }

          try {
            var target = new URL(value, window.location.origin)
            if (target.origin !== window.location.origin) return '/'
            return target.pathname + target.search + target.hash
          } catch (ex) {
            return '/'
          }
        }

        form.addEventListener('submit', async function (e) {
          e.preventDefault()
          errorEl.style.display = 'none'
          button.disabled = true

          try {
            var response = await fetch('/api/account/login', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json' },
              body: JSON.stringify({
                userName: document.getElementById('username').value.trim(),
                password: document.getElementById('password').value,
              }),
            })

            if (!response.ok) {
              var body = await response.json().catch(function () { return {} })
              throw new Error(body.error || 'Не удалось войти')
            }

            // Return to the protected UI path that originally requested login.
            window.location.replace(getSafeReturnUrl())
          } catch (ex) {
            errorEl.textContent = ex.message
            errorEl.style.display = 'block'
          } finally {
            button.disabled = false
          }
        })
      })()
    </script>
  </body>
</html>
""";
}
