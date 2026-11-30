# Frontend

Shows the menu and lets the selected user manage their cart through the gateway.
Run `docker compose up --build frontend` and open `http://localhost:5001`.

- `GET /` serves the menu and cart.
- `/api/*` forwards requests to the gateway.
