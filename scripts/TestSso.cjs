const { chromium } = require('../src/ClientApp/WebApp/node_modules/@playwright/test');

const angularOrigin = 'https://localhost:4201';
const fastApiOrigin = 'https://localhost:4301';
const iamOrigin = 'https://localhost:9900';

async function login(page, origin, expectPassword) {
  await page.goto(origin);
  if (expectPassword) {
    await page.getByRole('button', { name: 'SSO 登录' }).click({timeout:15000});
    await page.waitForURL(/\/Account\/Login/, {timeout:10000});
    await page.locator('#email').fill(process.env.E2E_USER_EMAIL);
    await page.locator('#password').fill(process.env.E2E_USER_PASSWORD);
    await page.locator('form[action="/Account/Login"] button[type="submit"]').click();
  }
  await page.locator(origin === angularOrigin ? '.user-summary' : 'form[action="/logout"]').waitFor({timeout:12000});
}

async function loginAngular(page, expectPassword) {
  const seen = [];
  const track = request => seen.push(new URL(request.url()));
  page.on('request', track);
  const [response] = await Promise.all([
    page.waitForResponse(r => r.url() === iamOrigin + '/connect/token' && r.request().method() === 'POST', {timeout:20000}),
    login(page, angularOrigin, expectPassword),
  ]);
  page.off('request', track);
  const form = new URLSearchParams(response.request().postData());
  if (seen.some(u => u.pathname.startsWith('/bff/')) ||
      !seen.some(u => u.pathname === '/connect/authorize' && u.searchParams.get('code_challenge_method') === 'S256') ||
      !form.get('code_verifier') || form.has('client_secret') || response.request().headers().authorization) {
    throw Error('Unexpected Angular PKCE exchange');
  }
  const { access_token: token, id_token: idToken } = await response.json();
  for (const jwt of [token, idToken]) {
    if (!jwt) throw Error('Missing access token or ID token');
    const claims = JSON.parse(Buffer.from(jwt.split('.')[1], 'base64url').toString('utf8'));
    if (!Array.isArray(claims.roles) || !claims.roles.every(role => typeof role === 'string') ||
        'role' in claims || 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role' in claims) {
      throw Error('Expected only a roles string array for user roles');
    }
  }
  return { token };
}
async function api(request, token) {
  return request.get('https://localhost:9101/api/protected', {
    headers: { Authorization: `Bearer ${token}` },
    ignoreHTTPSErrors: true,
  });
}

async function checkIamToken(request, token, expected) {
  for (const path of ['/connect/session-status', '/connect/userinfo']) {
    const response = await request.get(iamOrigin + path, {
      headers: { Authorization: 'Bearer ' + token, Cookie: '' },
      maxRedirects: 0,
    });
    if (response.status() !== expected) {
      throw Error(path + ' expected ' + expected + ', got ' + response.status());
    }
  }
}

async function run() {
  if (!process.env.E2E_USER_EMAIL || !process.env.E2E_USER_PASSWORD) {
    throw Error('Set E2E_USER_EMAIL and E2E_USER_PASSWORD before running this test');
  }
  const browser = await chromium.launch({ headless: true, channel: 'msedge', timeout: 15000 });
  try {
    const context = await browser.newContext({ ignoreHTTPSErrors: true });
    const consentPages = [];
    context.on('request', request => {
      if (new URL(request.url()).pathname === '/Account/Consent') consentPages.push(request.method());
    });
    const waiting = await context.newPage();
    await waiting.goto(angularOrigin);
    await waiting.getByRole('button', { name: 'SSO 登录' }).waitFor({timeout:15000});
    const fastApi = await context.newPage();
    await login(fastApi, fastApiOrigin, true);
    const fastApiMe = await context.request.get(`${fastApiOrigin}/api/me`);
    if (!fastApiMe.ok() || !(await fastApiMe.json()).authenticated) throw Error('FastAPI session was not created');
    console.log('FastAPI authorization-code + PKCE login passed');

    await waiting.evaluate(() => window.dispatchEvent(new Event('focus')));
    await waiting.locator('.user-summary').waitFor({timeout:15000});
    await waiting.close();
    console.log('Previously opened Angular tab signed in on focus');
    const angular = await context.newPage();
    const angularAuth = await loginAngular(angular, false);
    const protectedResponse = await api(context.request, angularAuth.token);
    if (!protectedResponse.ok()) throw Error(`ASP.NET Core API rejected Angular access token: ${protectedResponse.status()}`);
    await checkIamToken(context.request, angularAuth.token, 200);
    console.log('Angular direct PKCE token exchange and JwtBearer API call passed');

    for (const endpoint of ['/api/weatherforecast', '/api/Authorization', '/api/Permissions/user-permissions']) {
      const host = endpoint === '/api/weatherforecast' ? angularOrigin : iamOrigin;
      const status = await angular.evaluate(async ({ url, token }) => {
        const result = await fetch(url, { headers: { Authorization: 'Bearer ' + token } });
        return result.status;
      }, {url: host + endpoint, token: angularAuth.token});
      if (status !== 200) throw Error(endpoint + ' returned ' + status);
    }
    console.log('Weather, authorization and permission APIs passed');
    const tree = await context.request.post(iamOrigin + '/api/Permissions/tree', {
      headers: { Authorization: 'Bearer ' + angularAuth.token }, data: {},
    });
    if (tree.status() !== 403) throw Error('Expected the ordinary test account to be denied the admin tree');
    await fastApi.locator('form[action="/logout"] button').click();
    await fastApi.waitForURL(`${fastApiOrigin}/?logged_out=1`, { timeout: 30000 });
    if ((await context.request.get(`${fastApiOrigin}/api/protected`)).status() !== 401) {
      throw Error('FastAPI session remained valid after logout');
    }
    await checkIamToken(context.request, angularAuth.token, 401);
    console.log('FastAPI logout cleared the server session');

    if ((await api(context.request, angularAuth.token)).status() !== 401) throw Error('Revoked JWT accepted');
    await angular.evaluate(() => window.dispatchEvent(new Event('focus')));
    await angular.getByText('返回登录页').waitFor({timeout:10000});
    console.log('FastAPI logout revoked Angular session');
    const second = await loginAngular(angular, true);
    if (!(await api(context.request, second.token)).ok()) throw Error('New token rejected');
    await checkIamToken(context.request, second.token, 200);
    await login(fastApi, fastApiOrigin, false);
    await fastApi.close();
    const [logout] = await Promise.all([
      angular.waitForRequest(r => r.url().startsWith(iamOrigin + '/connect/logout?'), { timeout: 12000 }),
      angular.locator('button').filter({ hasText: /退出|登出/ }).first().click(),
    ]);
    if (new URL(logout.url()).searchParams.get('client_id') !== 'AngularSampleClient') {
      throw Error('Missing Angular logout client_id');
    }
    await angular.getByText('返回登录页').waitFor({timeout:12000});
    if ((await context.request.get(fastApiOrigin + '/api/protected')).status() !== 401 ||
        (await api(context.request, second.token)).status() !== 401) throw Error('Angular logout failed');
    await checkIamToken(context.request, second.token, 401);
    if (consentPages.length) throw Error('Unexpected consent screen');
    console.log('Reverse automatic SSO and back-channel logout without consent prompts passed');
  } finally {
    await browser.close();
  }
}

run().catch(error => {
  console.error(error.message);
  process.exitCode = 1;
});
