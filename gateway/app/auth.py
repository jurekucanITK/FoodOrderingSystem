import os
from typing import Annotated

import jwt
from fastapi import Depends, HTTPException
from fastapi.security import HTTPAuthorizationCredentials, HTTPBearer


jwt_secret = os.getenv("JWT_SECRET", "")
if len(jwt_secret) < 32:
    raise RuntimeError("JWT_SECRET is not set or is shorter than 32 characters.")

bearer = HTTPBearer(auto_error=False)
Credentials = Annotated[HTTPAuthorizationCredentials | None, Depends(bearer)]


def get_current_user_id(credentials: Credentials) -> int:
    if credentials is None or len(credentials.credentials.split()) != 1:
        raise HTTPException(401, "Missing token")

    try:
        payload = jwt.decode(
            credentials.credentials, jwt_secret, algorithms=["HS256"],
            options={"require": ["sub", "exp"]},
        )
        user_id = int(payload["sub"])
        if not 0 < user_id <= 2147483647:
            raise ValueError
        return user_id
    except jwt.ExpiredSignatureError:
        raise HTTPException(401, "Token expired")
    except (jwt.InvalidTokenError, ValueError, TypeError):
        raise HTTPException(401, "Invalid token")
