import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  User,
  UserManager,
  WebStorageStateStore,
} from 'oidc-client-ts';

const iamAuthority = import.meta.env.VITE_IAM_AUTHORITY ?? 'https://localhost:9900';
const apiUrl = import.meta.env.VITE_API_URL ?? 'https://localhost:9002';
const clientId = import.meta.env.VITE_CLIENT_ID ?? 'ReactSampleClient';
const redirectUri = `${window.location.origin}/auth/callback`;
const autoLoginAttemptKey = 'react-sso-auto-login-attempt';
const suppressAutoLoginKey = 'react-sso-suppress-auto-login';

const userManager = new UserManager({
  authority: iamAuthority,
  client_id: clientId,
  redirect_uri: redirectUri,
  post_logout_redirect_uri: window.location.origin,
  response_type: 'code',
  scope: 'openid profile email ReactSampleAPI',
  automaticSilentRenew: false,
  monitorSession: false,
  userStore: new WebStorageStateStore({ store: window.localStorage }),
});

function isCallback() {
  return window.location.pathname === '/auth/callback' &&
    (window.location.search.includes('code=') || window.location.search.includes('error='));
}

function displayName(user: User | null) {
  return user?.profile.name ?? user?.profile.preferred_username ?? user?.profile.email ?? user?.profile.sub ?? '已登录用户';
}

export default function App() {
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);
  const [apiMessage, setApiMessage] = useState('');
  const [error, setError] = useState('');

  const startLogin = useCallback(async (automatic = false) => {
    setError('');
    if (!automatic) {
      sessionStorage.removeItem(suppressAutoLoginKey);
      sessionStorage.removeItem(autoLoginAttemptKey);
    } else {
      sessionStorage.setItem(autoLoginAttemptKey, '1');
    }

    try {
      await userManager.signinRedirect();
    } catch (exception) {
      sessionStorage.removeItem(autoLoginAttemptKey);
      setError(exception instanceof Error ? exception.message : '无法跳转到 IAM 登录页，请稍后重试');
    }
  }, []);

  useEffect(() => {
    let active = true;
    const initialize = async () => {
      try {
        if (isCallback()) {
          const callbackUser = await userManager.signinRedirectCallback();
          sessionStorage.removeItem(autoLoginAttemptKey);
          window.history.replaceState({}, document.title, '/');
          if (active) setUser(callbackUser);
          return;
        }

        if (sessionStorage.getItem(suppressAutoLoginKey) === '1') {
          await userManager.removeUser();
          if (active) setUser(null);
          return;
        }

        const existingUser = await userManager.getUser();
        if (existingUser && !existingUser.expired) {
          if (active) setUser(existingUser);
          return;
        }

        if (active) setUser(null);
        if (!sessionStorage.getItem(autoLoginAttemptKey)) {
          await startLogin(true);
        } else if (active) {
          setError('未完成 IAM 登录，请点击“登录 IAM”重试。');
        }
      } catch (exception) {
        sessionStorage.removeItem(autoLoginAttemptKey);
        if (active) setError(exception instanceof Error ? exception.message : 'OIDC 登录回调失败');
      } finally {
        if (active) setLoading(false);
      }
    };
    void initialize();
    return () => { active = false; };
  }, [startLogin]);

  const callProtectedApi = useCallback(async () => {
    setApiMessage('请求中…');
    setError('');
    try {
      const currentUser = await userManager.getUser();
      if (!currentUser || currentUser.expired) {
        setApiMessage('登录状态已过期');
        await startLogin();
        return;
      }
      const response = await fetch(`${apiUrl}/api/protected`, {
        headers: { Authorization: `Bearer ${currentUser.access_token}` },
      });
      if (!response.ok) throw new Error(`受保护 API 返回 HTTP ${response.status}`);
      const payload = await response.json() as { message?: string; requestedBy?: string };
      setApiMessage(`${payload.message ?? '调用成功'}（${payload.requestedBy ?? displayName(currentUser)}）`);
    } catch (exception) {
      setApiMessage('');
      setError(exception instanceof Error ? exception.message : '受保护 API 调用失败');
    }
  }, [startLogin]);

  const logout = useCallback(async () => {
    sessionStorage.setItem(suppressAutoLoginKey, '1');
    sessionStorage.removeItem(autoLoginAttemptKey);
    setError('正在退出 IAM…');
    try {
      await userManager.signoutRedirect();
    } catch (exception) {
      await userManager.removeUser();
      setUser(null);
      setError(exception instanceof Error ? exception.message : 'IAM 退出登录失败');
    }
  }, []);

  const status = useMemo(() => loading ? '正在检查 IAM 登录状态…' : user ? `已登录：${displayName(user)}` : '未登录', [loading, user]);

  if (isCallback() && loading) return <main className="shell"><section className="card"><p>正在完成 IAM 登录回调…</p></section></main>;

  return (
    <main className="shell">
      <section className="hero">
        <p className="eyebrow">React SSO DEMO</p>
        <h1>第二个独立前端</h1>
        <p>这个站点使用独立的 <code>ReactSampleClient</code>，通过 IAM 的 OIDC Authorization Code + PKCE 登录。</p>
      </section>
      <section className="card">
        <p className={user ? 'status success' : 'status'}>{status}</p>
        {error && <p className="error">{error}</p>}
        <div className="actions">
          {!user && <button onClick={() => void startLogin()} disabled={loading}>登录 IAM</button>}
          {user && <button onClick={() => void callProtectedApi()}>调用受保护 API</button>}
          {user && <button className="secondary" onClick={() => void logout()}>退出登录</button>}
          <a href="http://localhost:4201">打开 Angular 示例</a>
        </div>
        {apiMessage && <pre className="result">{apiMessage}</pre>}
        <dl>
          <div><dt>IAM Authority</dt><dd>{iamAuthority}</dd></div>
          <div><dt>API</dt><dd>{apiUrl}</dd></div>
          <div><dt>Redirect URI</dt><dd>{redirectUri}</dd></div>
        </dl>
      </section>
    </main>
  );
}
