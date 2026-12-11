const { chromium } = require('../src/ClientApp/WebApp/node_modules/@playwright/test');

async function run() {
  if (!process.env.E2E_USER_EMAIL || !process.env.E2E_USER_PASSWORD) {
    throw Error('Set E2E_USER_EMAIL and E2E_USER_PASSWORD');
  }
  const browser = await chromium.launch({ headless: true, channel: 'msedge' });
  try {
    const context = await browser.newContext({ ignoreHTTPSErrors: true });
    const page = await context.newPage();
    await page.goto('https://localhost:4301/');
    await page.locator('a[href="/login"]').click();
    await page.waitForURL('**/Account/Login**', { timeout: 30000 });
    await page.locator('#email').fill(process.env.E2E_USER_EMAIL);
    await page.locator('#password').fill(process.env.E2E_USER_PASSWORD);
    await page.locator('form[action="/Account/Login"] button[type="submit"]').click();
    await page.waitForLoadState('networkidle');
    if (await page.locator('form[action="/Account/Consent"]').count()) {
      await page.locator('button[name="action"][value="allow"]').click();
    }
    await page.waitForURL('https://localhost:4301/', { timeout: 30000 });
    const me = await page.request.get('https://localhost:4301/api/me');
    const session = await me.json();
    if (me.status() !== 200 || !session.authenticated || !session.user?.sub) throw Error('FastAPI session missing');
    const api = await page.request.get('https://localhost:4301/api/protected');
    if (api.status() !== 200) throw Error(`FastAPI protected API: ${api.status()}`);
    console.log('FastAPI login, callback and protected API passed');

    let repeatedLogin = false;
    page.on('request', request => {
      if (new URL(request.url()).pathname === '/Account/Login') repeatedLogin = true;
    });
    await page.goto('http://127.0.0.1:4202/');
    await page.waitForLoadState('networkidle');
    if (await page.locator('form[action="/Account/Consent"]').count()) {
      await page.locator('button[name="action"][value="allow"]').click();
    }
    await page.waitForURL('http://127.0.0.1:4202/**', { timeout: 30000 });
    await page.getByRole('button', { name: '调用受保护 API' }).click({ timeout: 30000 });
    await page.locator('pre.result').waitFor({ timeout: 30000 });
    await page.goto('http://localhost:4201/');
    await page.getByRole('button', { name: /登录/ }).first().click();
    await page.waitForLoadState('networkidle');
    if (await page.locator('form[action="/Account/Consent"]').count()) {
      await page.locator('button[name="action"][value="allow"]').click();
    }
    await page.waitForURL('http://localhost:4201/**', { timeout: 30000 });
    await page.locator('.user-summary').waitFor({ timeout: 30000 });
    if (repeatedLogin) throw Error('A second system requested IAM login');
    console.log('React and Angular reused the FastAPI IAM session');
    await context.close();
  } finally {
    await browser.close();
  }
}

run().catch(error => { console.error(error.message); process.exitCode = 1; });
