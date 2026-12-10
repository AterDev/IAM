"""FastAPI + Jinja2 BFF sample for the IAM OIDC authorization-code flow."""

from __future__ import annotations

import logging
import os
import secrets
import time
from typing import Any
from urllib.parse import urlencode

import httpx
from authlib.integrations.starlette_client import OAuth
from fastapi import FastAPI, HTTPException, Request
from fastapi.responses import HTMLResponse, JSONResponse, RedirectResponse
from fastapi.templating import Jinja2Templates
from starlette.middleware.sessions import SessionMiddleware


def _bool_env(name: str, default: bool = False) -> bool:
    value = os.getenv(name)
    return default if value is None else value.lower() in {"1", "true", "yes", "on"}


IAM_ISSUER = os.getenv("IAM_ISSUER", "https://localhost:9900").rstrip("/")
CLIENT_ID = os.getenv("IAM_CLIENT_ID", "FastApiBffSampleClient")
CLIENT_SECRET = os.getenv("IAM_CLIENT_SECRET", "")
SCOPE = os.getenv("IAM_SCOPE", "openid profile email ReactSampleAPI")
API_URL = os.getenv("API_URL", "https://localhost:9002").rstrip("/")
API_VERIFY_TLS = _bool_env("API_VERIFY_TLS", True)
APP_ORIGIN = os.getenv("APP_ORIGIN", "http://localhost:4301").rstrip("/")
REDIRECT_URI = f"{APP_ORIGIN}/auth/callback"
POST_LOGOUT_REDIRECT_URI = os.getenv("IAM_POST_LOGOUT_REDIRECT_URI", f"{APP_ORIGIN}/")
SESSION_SECRET = os.getenv("SESSION_SECRET", "")
COOKIE_SECURE = _bool_env("COOKIE_SECURE", False)
logger = logging.getLogger(__name__)


def _require_secret(name: str, value: str) -> str:
    if not value or value.lower().startswith("replace-") or "development-only" in value.lower():
        raise RuntimeError(f"{name} must be provided through the deployment environment")
    return value


CLIENT_SECRET = _require_secret("IAM_CLIENT_SECRET", CLIENT_SECRET)
SESSION_SECRET = _require_secret("SESSION_SECRET", SESSION_SECRET)


class _InMemoryAuthCache:
    """Authlib state cache; use Redis/database for multi-instance deployments."""

    def __init__(self) -> None:
        self._values: dict[str, tuple[str, float]] = {}

    async def get(self, key: str) -> str | None:
        item = self._values.get(key)
        if not item:
            return None
        if item[1] <= time.time():
            self._values.pop(key, None)
            return None
        return item[0]

    async def set(self, key: str, value: str, expires_in: int) -> None:
        self._values[key] = (value, time.time() + expires_in)

    async def delete(self, key: str) -> None:
        self._values.pop(key, None)


state_cache = _InMemoryAuthCache()

app = FastAPI(title="IAM FastAPI BFF Sample")
app.add_middleware(
    SessionMiddleware,
    secret_key=SESSION_SECRET,
    session_cookie="iam_oauth_state",
    same_site="lax",
    https_only=COOKIE_SECURE,
    max_age=600,
)
templates = Jinja2Templates(directory=os.path.join(os.path.dirname(__file__), "templates"))

oauth = OAuth(cache=state_cache)
oauth.register(
    name="iam",
    server_metadata_url=f"{IAM_ISSUER}/.well-known/openid-configuration",
    client_id=CLIENT_ID,
    client_secret=CLIENT_SECRET,
    # Current IAM reads client_id/client_secret from form data at /connect/token.
    token_endpoint_auth_method="client_secret_post",
    client_kwargs={
        "scope": SCOPE,
        "code_challenge_method": "S256",
    },
)

# Demo-only in-memory BFF token store. Use Redis or another server-side store in production.
_sessions: dict[str, dict[str, Any]] = {}
BFF_COOKIE = "iam_bff_session"


def _session_id(request: Request) -> str | None:
    value = request.cookies.get(BFF_COOKIE)
    if not value or value not in _sessions:
        return None
    if _sessions[value]["expires_at"] <= time.time():
        _sessions.pop(value, None)
        return None
    return value


def _set_bff_cookie(response: RedirectResponse, session_id: str) -> None:
    response.set_cookie(
        BFF_COOKIE,
        session_id,
        httponly=True,
        secure=COOKIE_SECURE,
        samesite="lax",
        max_age=3600,
        path="/",
    )


@app.get("/", response_class=HTMLResponse)
async def index(request: Request) -> HTMLResponse:
    session = _sessions.get(_session_id(request) or "")
    return templates.TemplateResponse(
        request=request,
        name="index.html",
        context={"user": session.get("userinfo") if session else None,
                 "csrf_token": session.get("csrf_token") if session else None,
                 "issuer": IAM_ISSUER,
                 "error": request.query_params.get("error")},
    )


@app.get("/login", name="login")
async def login(request: Request) -> RedirectResponse:
    return await oauth.iam.authorize_redirect(request, REDIRECT_URI)


@app.get("/auth/callback", name="auth_callback")
async def auth_callback(request: Request) -> RedirectResponse:
    try:
        token = await oauth.iam.authorize_access_token(request)
        # Do not establish identity from an unvalidated UserInfo fallback.
        userinfo = token.get("userinfo")
        if not isinstance(userinfo, dict):
            return RedirectResponse(url="/?error=missing_validated_identity", status_code=303)
    except Exception as exc:
        logger.warning("OIDC callback failed: %s", type(exc).__name__)
        return RedirectResponse(url="/?error=oidc_callback_failed", status_code=303)

    session_id = secrets.token_urlsafe(32)
    _sessions[session_id] = {
        "userinfo": dict(userinfo),
        "token": token,
        "csrf_token": secrets.token_urlsafe(32),
        "expires_at": time.time() + 3600,
    }
    response = RedirectResponse(url="/", status_code=303)
    _set_bff_cookie(response, session_id)
    return response


@app.get("/api/me")
async def me(request: Request) -> dict[str, Any]:
    session = _sessions.get(_session_id(request) or "")
    return {"authenticated": session is not None, "user": session.get("userinfo") if session else None}


@app.get("/api/protected")
async def protected_api(request: Request) -> JSONResponse:
    """Proxy a protected resource without exposing the IAM access token to the browser."""
    session = _sessions.get(_session_id(request) or "")
    if not session:
        raise HTTPException(status_code=401, detail="IAM login required")

    access_token = session["token"].get("access_token")
    if not access_token:
        raise HTTPException(status_code=401, detail="BFF session has no access token")

    async with httpx.AsyncClient(verify=API_VERIFY_TLS, timeout=10) as client:
        upstream = await client.get(
            f"{API_URL}/api/protected",
            headers={"Authorization": f"Bearer {access_token}"},
        )
    if upstream.status_code >= 400:
        raise HTTPException(status_code=upstream.status_code, detail="Protected API request failed")
    try:
        return JSONResponse(upstream.json())
    except ValueError:
        return JSONResponse({"content": upstream.text})


@app.post("/logout", name="logout")
async def logout(request: Request) -> RedirectResponse:
    session_id = _session_id(request)
    session = _sessions.get(session_id or "")
    form = await request.form()
    if not session or not secrets.compare_digest(str(form.get("csrf_token", "")), session["csrf_token"]):
        raise HTTPException(status_code=403, detail="Invalid CSRF token")
    if session_id:
        _sessions.pop(session_id, None)

    response = RedirectResponse(url="/", status_code=303)
    response.delete_cookie(BFF_COOKIE, path="/")

    # IAM accepts the registered post_logout_redirect_uri. id_token_hint is not required
    # by the current implementation, so do not invent one here.
    if _bool_env("IAM_GLOBAL_LOGOUT", False):
        query = urlencode({"post_logout_redirect_uri": POST_LOGOUT_REDIRECT_URI})
        response = RedirectResponse(url=f"{IAM_ISSUER}/connect/logout?{query}", status_code=303)
        response.delete_cookie(BFF_COOKIE, path="/")
    return response


def main() -> None:
    import uvicorn

    uvicorn.run("app:app", host=os.getenv("HOST", "127.0.0.1"), port=int(os.getenv("PORT", "4301")), reload=False)


if __name__ == "__main__":
    main()
