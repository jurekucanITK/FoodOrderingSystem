# Frontend

Shows the menu, category filters, reviews, signed-in customer's cart, profile, order history and delivery status. Checkout needs the orders service to accept the JWT-based contract.

Copy `.env.example` to `.env` and run `docker compose up --build` from the repository root. Open `http://localhost:5001`.

- `GET /` and the static assets are public.
- `/api/*` forwards requests and Authorization to the gateway. Login, registration and menu reads are public.
