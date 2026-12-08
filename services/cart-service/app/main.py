import os
from contextlib import asynccontextmanager
from typing import Annotated

import httpx
from fastapi import Depends, FastAPI, HTTPException, Path, Request, Response
from fastapi.exceptions import RequestValidationError
from fastapi.responses import JSONResponse
from sqlalchemy import delete, func, select
from sqlalchemy.orm import Session

from .auth import get_current_user_id
from .database import Base, engine, get_db
from .models import CartItem
from .schemas import CartItemInput, CartItemOutput, CartItemQuantity, ErrorDetail


dishes_url = os.getenv("DISHES_SERVICE_URL", "http://localhost:5201").rstrip("/")
users_url = os.getenv("USERS_SERVICE_URL", "http://localhost:5101").rstrip("/")


@asynccontextmanager
async def lifespan(app: FastAPI):
    Base.metadata.create_all(engine)
    try:
        with httpx.Client(timeout=5) as client:
            app.state.http = client
            yield
    finally:
        engine.dispose()


app = FastAPI(
    title="Cart Service",
    lifespan=lifespan,
    responses={
        400: {"model": ErrorDetail, "description": "Invalid request"},
        401: {"model": ErrorDetail, "description": "Missing, invalid or expired token"},
    },
)

UserId = Annotated[int, Path(alias="userId", gt=0, le=2147483647)]
ItemId = Annotated[int, Path(alias="itemId", gt=0, le=2147483647)]
Database = Annotated[Session, Depends(get_db)]
CurrentUser = Annotated[int, Depends(get_current_user_id)]


@app.exception_handler(RequestValidationError)
async def validation_error(request: Request, error: RequestValidationError):
    return JSONResponse(status_code=400, content={"detail": error.errors()[0]["msg"]})


def get_cart_item(db: Session, user_id: int, item_id: int) -> CartItem:
    item = db.scalar(select(CartItem).where(CartItem.id == item_id, CartItem.user_id == user_id))
    if item is None:
        raise HTTPException(404, f"Cart item {item_id} not found")
    return item


def lock_cart(db: Session, user_id: int):
    # Zaklep uporabnika prepreÄŤi preplet dveh zapisov v isto koĹˇarico.
    db.execute(select(func.pg_advisory_xact_lock(user_id)))


def require_owner(user_id: UserId, current_user_id: CurrentUser) -> int:
    if user_id != current_user_id:
        raise HTTPException(403, "You can only modify your own data")
    return current_user_id


CartOwner = Annotated[int, Depends(require_owner)]


def check_cart_items(request: Request, user_id: int, items: list[CartItemInput]):
    client = request.app.state.http
    headers = {"Authorization": request.headers["authorization"]}
    dish_ids = {item.dish_id for item in items}
    if len(dish_ids) != len(items):
        raise HTTPException(400, "A dish can appear only once in the cart")

    try:
        user = client.get(f"{users_url}/api/users/{user_id}", headers=headers)
        if user.status_code == 404:
            raise HTTPException(404, f"User {user_id} not found")
        user.raise_for_status()
    except httpx.HTTPError:
        raise HTTPException(503, "Users service is unavailable")

    for dish_id in sorted(dish_ids):
        try:
            dish = client.get(f"{dishes_url}/api/dishes/{dish_id}", headers=headers)
            if dish.status_code == 404:
                raise HTTPException(404, f"Dish {dish_id} not found")
            dish.raise_for_status()
            is_available = dish.json()["isAvailable"]
            if not isinstance(is_available, bool):
                raise ValueError("Invalid availability value")
            if not is_available:
                raise HTTPException(400, f"Dish {dish_id} is unavailable")
        except (httpx.HTTPError, ValueError, KeyError, TypeError):
            raise HTTPException(503, "Dishes service is unavailable")


def add_cart_items(db: Session, user_id: int, items: list[CartItemInput]) -> list[CartItemOutput]:
    lock_cart(db, user_id)
    existing_dish = db.scalar(
        select(CartItem.dish_id)
        .where(CartItem.user_id == user_id, CartItem.dish_id.in_([item.dish_id for item in items]))
        .limit(1)
    )
    if existing_dish is not None:
        raise HTTPException(409, f"Dish {existing_dish} is already in the cart")

    rows = [CartItem(user_id=user_id, dish_id=item.dish_id, quantity=item.quantity) for item in items]
    db.add_all(rows)
    db.flush()
    result = [CartItemOutput.model_validate(row) for row in rows]
    db.commit()
    return result

@app.get(
    "/api/cart/{userId}",
    response_model=list[CartItemOutput],
    dependencies=[Depends(get_current_user_id)],
)
def get_cart(user_id: UserId, db: Database):
    return db.scalars(select(CartItem).where(CartItem.user_id == user_id).order_by(CartItem.id)).all()


@app.get(
    "/api/cart/{userId}/items/{itemId}",
    response_model=CartItemOutput,
    dependencies=[Depends(get_current_user_id)],
    responses={404: {"model": ErrorDetail}},
)
def get_item(user_id: UserId, item_id: ItemId, db: Database):
    return get_cart_item(db, user_id, item_id)


@app.post("/api/cart/{userId}/items", response_model=CartItemOutput, status_code=201, responses={403: {"model": ErrorDetail}, 404: {"model": ErrorDetail}, 409: {"model": ErrorDetail}, 503: {"model": ErrorDetail}})
def add_item(user_id: CartOwner, item: CartItemInput, request: Request, db: Database):
    check_cart_items(request, user_id, [item])
    return add_cart_items(db, user_id, [item])[0]


@app.post("/api/cart/{userId}/items/bulk", response_model=list[CartItemOutput], status_code=201, responses={403: {"model": ErrorDetail}, 404: {"model": ErrorDetail}, 409: {"model": ErrorDetail}, 503: {"model": ErrorDetail}})
def add_items(user_id: CartOwner, items: list[CartItemInput], request: Request, db: Database):
    if not items:
        raise HTTPException(400, "Provide at least one cart item")
    check_cart_items(request, user_id, items)
    return add_cart_items(db, user_id, items)


@app.put("/api/cart/{userId}/items/{itemId}", response_model=CartItemOutput, responses={403: {"model": ErrorDetail}, 404: {"model": ErrorDetail}})
def update_quantity(user_id: CartOwner, item_id: ItemId, change: CartItemQuantity, db: Database):
    lock_cart(db, user_id)
    item = get_cart_item(db, user_id, item_id)
    item.quantity = change.quantity
    result = CartItemOutput.model_validate(item)
    db.commit()
    return result


@app.put("/api/cart/{userId}", response_model=list[CartItemOutput], responses={403: {"model": ErrorDetail}, 404: {"model": ErrorDetail}, 503: {"model": ErrorDetail}})
def replace_cart(user_id: CartOwner, items: list[CartItemInput], request: Request, db: Database):
    check_cart_items(request, user_id, items)
    lock_cart(db, user_id)
    existing = {
        row.dish_id: row
        for row in db.scalars(select(CartItem).where(CartItem.user_id == user_id))
    }
    rows = []
    for item in items:
        row = existing.pop(item.dish_id, None)
        if row is None:
            row = CartItem(user_id=user_id, dish_id=item.dish_id, quantity=item.quantity)
            db.add(row)
        else:
            row.quantity = item.quantity
        rows.append(row)

    for row in existing.values():
        db.delete(row)

    db.flush()
    result = [CartItemOutput.model_validate(row) for row in rows]
    db.commit()
    return result


@app.delete("/api/cart/{userId}/items/{itemId}", status_code=204, responses={403: {"model": ErrorDetail}, 404: {"model": ErrorDetail}})
def delete_item(user_id: CartOwner, item_id: ItemId, db: Database) -> Response:
    lock_cart(db, user_id)
    db.delete(get_cart_item(db, user_id, item_id))
    db.commit()
    return Response(status_code=204)


@app.delete("/api/cart/{userId}", status_code=204, responses={403: {"model": ErrorDetail}})
def clear_cart(user_id: CartOwner, db: Database) -> Response:
    lock_cart(db, user_id)
    db.execute(delete(CartItem).where(CartItem.user_id == user_id))
    db.commit()
    return Response(status_code=204)


# FastAPI privzeto doda 422. NaĹˇ handler za validacijo vrne 400.
for path in app.openapi()["paths"].values():
    for operation in path.values():
        operation["responses"].pop("422", None)
