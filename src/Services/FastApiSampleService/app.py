"""FastAPI + Jinja2 sample for the IAM OIDC authorization-code flow."""

from __future__ import annotations

import logging
import os
import secrets
import time
from typing import Any
from urllib.parse import urlencode

from authlib.integrations.starlette_client import OAuth
from joserfc import jwt
from joserfc.errors import InvalidKeyIdError
from joserfc.jwk import KeySet
from fastapi import FastAPI, HTTPException, Request
from fastapi.responses import HTMLResponse, JSONResponse, RedirectResponse
from fastapi.templating import Jinja2Templates
from starlette.middleware.sessions import SessionMiddleware


def _bool_env(name: str, default: bool = False) -> bool:
    value = os.getenv(name)
    return default if value is None else value.lower() in {"1", "true", "yes", "on"}


IAM_ISSUER = os.getenv("IAM_ISSUER", "https://localhost:9900").rstrip("/")
CLIENT_ID = os.getenv("IAM_CLIENT_ID", "FastApiSampleClient")
CLIENT_SECRET = os.getenv("IAM_CLIENT_SECRET", "")
SCOPE = os.getenv("IAM_SCOPE", "openid profile email")
APP_ORIGIN = os.getenv("APP_ORIGIN", "https://localhost:4301").rstrip("/")
REDIRECT_URI = f"{APP_ORIGIN}/auth/callback"
POST_LOGOUT_REDIRECT_URI = os.getenv("IAM_POST_LOGOUT_REDIRECT_URI", f"{APP_ORIGIN}/?logged_out=1")
SESSION_SECRET = os.getenv("SESSION_SECRET", "")
COOKIE_SECURE = _bool_env("COOKIE_SECURE", True)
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

app = FastAPI(title="IAM FastAPI Sample")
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

# Demo-only in-memory token store. Use Redis or another server-side store in production.
_sessions: dict[str, dict[str, Any]] = {}
_logout_tokens: dict[str, float] = {}
SESSION_COOKIE = "iam_python_session"
BACKCHANNEL_EVENT = "http://schemas.openid.net/event/backchannel-logout"


def _session_id(request: Request) -> str | None:
    value = request.cookies.get(SESSION_COOKIE)
    if not value or value not in _sessions:
        return None
    if _sessions[value]["expires_at"] <= time.time():
        _sessions.pop(value, None)
        return None
    return value


def _set_session_cookie(response: RedirectResponse, session_id: str) -> None:
    response.set_cookie(
        SESSION_COOKIE,
        session_id,
        httponly=True,
        secure=COOKIE_SECURE,
        samesite="lax",
        max_age=3600,
        path="/",
    )


def _active_session(request: Request) -> dict[str, Any] | None:
    key = _session_id(request)
    if not key:
        return None
    return _sessions[key]


async def _verify_logout_token(encoded: str) -> dict[str, Any]:
    # Reuse the OIDC provider's trusted Discovery metadata and cached JWKS.
    keys = KeySet.import_key_set(await oauth.iam.fetch_jwk_set())
    try:
        token = jwt.decode(encoded, key=keys, algorithms=["RS256"])
    except InvalidKeyIdError:
        keys = KeySet.import_key_set(await oauth.iam.fetch_jwk_set(force=True))
        token = jwt.decode(encoded, key=keys, algorithms=["RS256"])
    claims = token.claims
    audience = claims.get("aud")
    if not isinstance(audience, list):
        audience = [audience]
    if claims.get("iss") != IAM_ISSUER or CLIENT_ID not in audience:
        raise ValueError("logout token audience or issuer mismatch")
    if "nonce" in claims or not all(isinstance(claims.get(k), str) and claims[k] for k in ("sid", "jti")):
        raise ValueError("invalid session or token identifier")
    now = time.time()
    iat, exp = claims.get("iat"), claims.get("exp")
    if (not isinstance(iat, int) or not isinstance(exp, int)
            or abs(now - iat) > 300 or exp <= now or not 0 < exp - iat <= 600):
        raise ValueError("invalid logout token lifetime")
    events = claims.get("events")
    if not isinstance(events, dict) or not isinstance(events.get(BACKCHANNEL_EVENT), dict):
        raise ValueError("missing back-channel logout event")
    return claims


@app.post("/backchannel-logout", name="backchannel_logout")
async def backchannel_logout(request: Request) -> JSONResponse:
    form = await request.form()
    encoded = form.get("logout_token")
    if not isinstance(encoded, str) or len(encoded) > 16384 or encoded.count(".") != 2:
        raise HTTPException(status_code=400, detail="logout_token is required")
    try:
        claims = await _verify_logout_token(encoded)
    except Exception as exc:
        logger.warning("Rejected OIDC back-channel logout: %s", type(exc).__name__)
        raise HTTPException(status_code=400, detail="invalid logout token") from exc
    now = time.time()
    for jti, expiry in list(_logout_tokens.items()):
        if expiry <= now:
            _logout_tokens.pop(jti, None)
    if claims["jti"] not in _logout_tokens:
        _logout_tokens[claims["jti"]] = claims["exp"]
        for key, session in list(_sessions.items()):
            if session["sid"] == claims["sid"]:
                _sessions.pop(key, None)
    return JSONResponse({}, status_code=200)


@app.get("/", response_class=HTMLResponse, response_model=None)
async def index(request: Request) -> HTMLResponse | RedirectResponse:
    session = _active_session(request)
    if not session and not request.query_params:
        return await oauth.iam.authorize_redirect(request, REDIRECT_URI, prompt="none")
    return templates.TemplateResponse(
        request=request,
        name="index.html",
        context={"user": session.get("userinfo") if session else None,
                 "csrf_token": session.get("csrf_token") if session else None,
                 "issuer": IAM_ISSUER,
                 "error": request.query_params.get("error"),
                 "logged_out": request.query_params.get("logged_out") == "1"},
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
        if not isinstance(userinfo, dict) or not isinstance(userinfo.get("sid"), str) or not userinfo["sid"]:
            return RedirectResponse(url="/?error=missing_validated_identity", status_code=303)
    except Exception as exc:
        if request.query_params.get("error") in ("login_required", "consent_required"):
            return RedirectResponse(url="/?login=1", status_code=303)
        logger.warning("OIDC callback failed: %s", type(exc).__name__)
        return RedirectResponse(url="/?error=oidc_callback_failed", status_code=303)

    roles = userinfo.get("roles")
    if not isinstance(roles, list) or not all(isinstance(role, str) for role in roles):
        roles = []

    session_id = secrets.token_urlsafe(32)
    _sessions[session_id] = {
        "userinfo": {**userinfo, "roles": roles},
        "token": token,
        "csrf_token": secrets.token_urlsafe(32),
        "expires_at": time.time() + 3600,
        "sid": userinfo["sid"],
    }
    response = RedirectResponse(url="/", status_code=303)
    _set_session_cookie(response, session_id)
    return response


@app.get("/api/me")
async def me(request: Request) -> dict[str, Any]:
    session = _active_session(request)
    return {"authenticated": session is not None, "user": session.get("userinfo") if session else None}


@app.get("/api/protected")
async def protected_api(request: Request) -> JSONResponse:
    """Return this server-rendered application's protected business data."""
    session = _active_session(request)
    if not session:
        raise HTTPException(status_code=401, detail="IAM login required")

    user = session["userinfo"]
    return JSONResponse({
        "service": "FastAPI + Jinja2",
        "roles": user["roles"],
        "message": "受保护的 Python 服务数据",
        "user": user.get("preferred_username") or user.get("email") or user.get("sub"),
    })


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
    response.delete_cookie(SESSION_COOKIE, path="/")

    # IAM accepts the registered post_logout_redirect_uri. id_token_hint is not required
    # by the current implementation, so do not invent one here.
    if _bool_env("IAM_GLOBAL_LOGOUT", True):
        query = urlencode({"client_id": CLIENT_ID, "post_logout_redirect_uri": POST_LOGOUT_REDIRECT_URI})
        response = RedirectResponse(url=f"{IAM_ISSUER}/connect/logout?{query}", status_code=303)
        response.delete_cookie(SESSION_COOKIE, path="/")
    return response


def main() -> None:
    import uvicorn

    uvicorn.run("app:app", host=os.getenv("HOST", "127.0.0.1"), port=int(os.getenv("PORT", "4301")), reload=False)


if __name__ == "__main__":
    main()
