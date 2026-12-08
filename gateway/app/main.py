import os
from contextlib import asynccontextmanager

import httpx
from fastapi import Depends, FastAPI, HTTPException, Request, Response

from .auth import Credentials, get_current_user_id


service_urls = {
    "users": os.getenv("USERS_SERVICE_URL", "http://localhost:5101"),
    "auth": os.getenv("USERS_SERVICE_URL", "http://localhost:5101"),
    "orders": os.getenv("ORDERS_SERVICE_URL", "http://localhost:5301"),
    "deliveries": os.getenv("DELIVERY_SERVICE_URL", "http://localhost:5302"),
    "reviews": os.getenv("REVIEWS_SERVICE_URL", "http://localhost:5102"),
    "dishes": os.getenv("DISHES_SERVICE_URL", "http://localhost:5201"),
    "categories": os.getenv("CATEGORIES_SERVICE_URL", "http://localhost:5202"),
    "cart": os.getenv("CART_SERVICE_URL", "http://localhost:5401"),
}


@asynccontextmanager
async def lifespan(app: FastAPI):
    with httpx.Client(timeout=10) as client:
        app.state.http = client
        yield


app = FastAPI(title="Food Ordering Gateway", lifespan=lifespan)


async def read_body(request: Request) -> bytes:
    return await request.body()


def proxy_request(
    resource: str,
    request: Request,
    credentials: Credentials,
    body: bytes = Depends(read_body),
) -> Response:
    service_url = service_urls.get(resource)
    if service_url is None:
        raise HTTPException(404, f"Unknown API resource: {resource}")

    public = (
        (request.method == "POST" and request.url.path in ("/api/auth/login", "/api/users"))
        or (request.method == "GET" and resource in ("dishes", "categories"))
    )
    if not public:
        get_current_user_id(credentials)

    # Ti storitvi Ĺˇe ne preverjata lastniĹˇtva pri zapisih.
    if resource in ("orders", "deliveries") and request.method != "GET":
        raise HTTPException(405, "This operation is not available", headers={"Allow": "GET"})

    raw_path = request.scope["raw_path"].decode("ascii")
    headers = {}
    if "authorization" in request.headers:
        headers["authorization"] = request.headers["authorization"]
    if "content-type" in request.headers:
        headers["content-type"] = request.headers["content-type"]

    try:
        upstream = request.app.state.http.request(
            request.method,
            f"{service_url.rstrip('/')}{raw_path}",
            params=request.query_params.multi_items(),
            content=body,
            headers=headers,
        )
    except httpx.RequestError:
        raise HTTPException(503, f"The {resource} service is unavailable")

    response_headers = {}
    if "content-type" in upstream.headers:
        response_headers["content-type"] = upstream.headers["content-type"]
    if "location" in upstream.headers:
        response_headers["location"] = upstream.headers["location"]

    return Response(upstream.content, status_code=upstream.status_code, headers=response_headers)


def proxy_nested_request(
    resource: str, path: str, request: Request, credentials: Credentials, body: bytes = Depends(read_body)
) -> Response:
    return proxy_request(resource, request, credentials, body)


for method in ("GET", "POST", "PUT", "DELETE"):
    for route, handler in (
        ("/api/{resource}", proxy_request),
        ("/api/{resource}/{path:path}", proxy_nested_request),
    ):
        app.add_api_route(
            route,
            handler,
            methods=[method],
            summary=f"Forward a {method} request",
            responses={"default": {"description": "Response from the selected service"}},
        )
