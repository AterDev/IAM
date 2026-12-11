const { chromium } = require('../src/ClientApp/WebApp/node_modules/@playwright/test');

async function run() {
  if (!process.env.E2E_USER_EMAIL || !process.env.E2E_USER_PASSWORD) throw Error('Set E2E_USER_EMAIL and E2E_USER_PASSWORD before running this test');
  const browser = await chromium.launch({ headless: true, channel: 'msedge', timeout: 15000 });
  try {
    const context = await browser.newContext({ ignoreHTTPSErrors: true });
    const page = await context.newPage();
    async function login(origin, link, api, reuseIamSession = false) {
      let loginPageRequested = false;
      const trackLogin = request => {
        if (new URL(request.url()).pathname === '/Account/Login') loginPageRequested = true;
      };
      page.on('request', trackLogin);
      await page.goto(origin);
      await page.locator(link).click();
      if (!reuseIamSession) {
        try { await page.waitForURL('**/Account/Login**', { timeout: 12000 }); }
        catch {
          const info = await page.locator('body').innerText();
          let errorCode = 'unavailable';
          try { errorCode = JSON.parse(info).error || errorCode; } catch {}
          const current = new URL(page.url());
          throw Error(`Expected IAM login; path ${current.pathname}, error: ${errorCode}, client: ${current.searchParams.get('client_id')}, redirect: ${current.searchParams.get('redirect_uri')}, response mode: ${current.searchParams.get('response_mode')}`);
        }
        await page.locator('#email').fill(process.env.E2E_USER_EMAIL);
        await page.locator('#password').fill(process.env.E2E_USER_PASSWORD);
        await page.locator('form[action="/Account/Login"] button[type="submit"]').click();
      }
      await page.waitForLoadState('networkidle');
      if (await page.locator('form[action="/Account/Consent"]').count()) {
        await page.locator('button[name="action"][value="allow"]').click();
      }
      await page.waitForURL(url => url.origin === origin && url.pathname === '/', { timeout: 30000 });
      if (new URL(page.url()).searchParams.has('error')) throw Error(`OIDC callback failed at ${origin}`);
      page.off('request', trackLogin);
      if (reuseIamSession && loginPageRequested) throw Error('SSO unexpectedly requested login again');
      if (!(await page.locator(`a[href="${api}"]`).count())) throw Error('Login success link missing');
      const response = await page.request.get(`${origin}${api}`);
      if (response.status() !== 200) throw Error(`Protected API HTTP ${response.status()}`);
      const sessionResponse = await page.request.get(`${origin}${origin.includes('9040') ? '/api/session' : '/api/me'}`);
      if (sessionResponse.status() !== 200) throw Error('Session API failed');
      const session = await sessionResponse.json();
      const subject = session.subject ?? session.user?.sub;
      if (!session.authenticated || !subject) throw Error('Authenticated session subject missing');
      const storageHasToken = await page.evaluate(() => [localStorage, sessionStorage].some(store => Object.values(store).some(value => /access_token|refresh_token|id_token/.test(value))));
      if (storageHasToken) throw Error('BFF leaked a token into browser storage');
      console.log(`${origin} login and protected API passed`);
      return subject;
    }
    const dotnetSubject = await login('https://localhost:9040', 'a[href="/account/login"]', '/api/downstream');
    const fastapiSubject = await login('https://localhost:4301', 'a[href="/login"]', '/api/protected', true);
    if (dotnetSubject !== fastapiSubject) throw Error('BFF sessions refer to different IAM subjects');
    let unexpectedLogin = false;
    const recordLogin = request => { if (new URL(request.url()).pathname === '/Account/Login') unexpectedLogin = true; };
    page.on('request', recordLogin);
    await page.goto('http://127.0.0.1:4202/');
    await page.waitForLoadState('networkidle');
    if (await page.locator('form[action="/Account/Consent"]').count()) await page.locator('button[name="action"][value="allow"]').click();
    await page.waitForURL('http://127.0.0.1:4202/**', { timeout: 30000 });
    await page.getByRole('button', {name:'调用受保护 API'}).waitFor({timeout:30000});
    await page.getByRole('button', {name:'调用受保护 API'}).click();
    await page.locator('pre.result').waitFor({timeout:30000});
    if (unexpectedLogin) throw Error('React unexpectedly required login');
    console.log('React reused the IAM session and called its API');
    await page.goto('http://localhost:4201/');
    await page.getByRole('button', { name: /登录/ }).first().click();
    await page.waitForLoadState('networkidle');
    if (await page.locator('form[action="/Account/Consent"]').count()) await page.locator('button[name="action"][value="allow"]').click();
    await page.waitForURL('http://localhost:4201/**', {timeout:30000});
    await page.locator('.user-summary').waitFor({timeout:30000});
    page.off('request', recordLogin);
    if (unexpectedLogin) throw Error('Angular unexpectedly required login');
    console.log('Angular reused the IAM session without another login');
    console.log('Cross-system SSO passed for ASP.NET, FastAPI, React and Angular');
    await page.goto('https://localhost:4301/');
    await page.locator('form[action="/logout"] button').click();
    await page.waitForURL('https://localhost:4301/');
    if (!(await page.locator('a[href="/login"]').count())) throw Error('FastAPI logout failed');
    await page.goto('https://localhost:9040/');
    await page.locator('form[action="/account/logout"] button').click();
    await page.waitForURL(url => url.origin === 'https://localhost:9040' && url.pathname === '/', {timeout:15000});
    if (!(await page.locator('a[href="/account/login"]').count())) throw Error('ASP.NET logout failed');
    console.log('Both logout flows passed');
    await context.close();
  } finally { await browser.close(); }
}
run().catch(error => { console.error(error.message); process.exitCode = 1; });
