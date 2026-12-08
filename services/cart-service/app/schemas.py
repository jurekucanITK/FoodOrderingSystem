from typing import Annotated

from pydantic import BaseModel, ConfigDict, Field
from pydantic.alias_generators import to_camel


PositiveInt = Annotated[int, Field(gt=0, le=2147483647, strict=True)]


class CartSchema(BaseModel):
    model_config = ConfigDict(alias_generator=to_camel, populate_by_name=True)


class CartItemInput(CartSchema):
    model_config = ConfigDict(extra="forbid")

    dish_id: PositiveInt
    quantity: PositiveInt


class CartItemQuantity(CartSchema):
    quantity: PositiveInt


class CartItemOutput(CartItemInput):
    model_config = ConfigDict(from_attributes=True)

    id: int
    user_id: int


class ErrorDetail(BaseModel):
    detail: str
