# Cart Service

Stores each user's cart in PostgreSQL. Adding or replacing items checks that the user exists and that every dish is available. All routes require a bearer token. Only the owner may change their cart.

Copy `.env.example` to `.env` and run `docker compose up --build` from the repository root. Obtain a token with `POST /api/auth/login` and use **Authorize** at `http://localhost:5401/docs`.

- `GET /api/cart/{userId}` lists the user's items.
- `GET /api/cart/{userId}/items/{itemId}` returns one item.
- `POST /api/cart/{userId}/items` creates an item from `dishId` and `quantity`.
- `POST /api/cart/{userId}/items/bulk` adds an array of items atomically.
- `PUT /api/cart/{userId}` replaces the cart with the supplied array.
- `PUT /api/cart/{userId}/items/{itemId}` sets the item's `quantity`.
- `DELETE /api/cart/{userId}` clears the cart and returns `204`, including for an empty cart.
- `DELETE /api/cart/{userId}/items/{itemId}` removes one item.
