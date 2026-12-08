import os
from contextlib import asynccontextmanager
from pathlib import Path

import httpx
from fastapi import Depends, FastAPI, HTTPException, Request, Response
from fastapi.responses import FileResponse
from fastapi.staticfiles import StaticFiles


static_dir = Path(__file__).parent / "static"
gateway_url = os.getenv("GATEWAY_SERVICE_URL", "http://localhost:5000").rstrip("/")


@asynccontextmanager
async def lifespan(app: FastAPI):
    if len(os.getenv("JWT_SECRET", "")) < 32:
        raise RuntimeError("JWT_SECRET is not set or is shorter than 32 characters.")
    with httpx.Client(timeout=12) as client:
        app.state.http = client
        yield


app = FastAPI(title="Food Ordering Frontend", lifespan=lifespan)
app.mount("/static", StaticFiles(directory=static_dir), name="static")


@app.get("/", response_class=FileResponse, responses={200: {"content": {"text/html": {}}}})
def index():
    return FileResponse(static_dir / "index.html")


async def read_body(request: Request) -> bytes:
    return await request.body()


def forward_to_gateway(path: str, request: Request, body: bytes = Depends(read_body)) -> Response:
    raw_path = request.scope["raw_path"].decode("ascii")
    headers = {}
    if "authorization" in request.headers:
        headers["authorization"] = request.headers["authorization"]
    if "content-type" in request.headers:
        headers["content-type"] = request.headers["content-type"]

    try:
        upstream = request.app.state.http.request(
            request.method,
            f"{gateway_url}{raw_path}",
            params=request.query_params.multi_items(),
            content=body,
            headers=headers,
        )
    except httpx.RequestError:
        raise HTTPException(503, "Gateway is unavailable")

    response_headers = {}
    if "content-type" in upstream.headers:
        response_headers["content-type"] = upstream.headers["content-type"]

    if "allow" in upstream.headers:
        response_headers["allow"] = upstream.headers["allow"]

    return Response(upstream.content, status_code=upstream.status_code, headers=response_headers)


for method in ("GET", "POST", "PUT", "DELETE"):
    app.add_api_route(
        "/api/{path:path}",
        forward_to_gateway,
        methods=[method],
        summary=f"Forward a {method} request to the gateway",
        responses={"default": {"description": "Response from the gateway"}},
    )
