# Cart Service

Stores each user's cart in PostgreSQL. Adding or replacing items checks that the user exists and that every dish is available.

Run `docker compose up --build cart-service` from the repository root and open `http://localhost:5401/docs`. Start the users and dishes services separately on ports 5101 and 5201, or set `USERS_SERVICE_URL` and `DISHES_SERVICE_URL` to addresses reachable from the containers.

- `GET /api/cart/{userId}` lists the user's items.
- `GET /api/cart/{userId}/items/{itemId}` returns one item.
- `POST /api/cart/{userId}/items` creates an item from `dishId` and `quantity`.
- `POST /api/cart/{userId}/items/bulk` adds an array of items atomically.
- `PUT /api/cart/{userId}` replaces the cart with the supplied array.
- `PUT /api/cart/{userId}/items/{itemId}` sets the item's `quantity`.
- `DELETE /api/cart/{userId}` clears the cart and returns `204`, including for an empty cart.
- `DELETE /api/cart/{userId}/items/{itemId}` removes one item.
