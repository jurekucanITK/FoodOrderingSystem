# Gateway

Forwards API requests and the original Authorization header to the selected service.

Copy `.env.example` to `.env` and run `docker compose up --build gateway`. Open `http://localhost:5000/docs`.

- Public: `POST /api/auth/login`, `POST /api/users` and GET requests for dishes and categories.
- Other API routes require a bearer token. Orders and deliveries are available for reads only until their services enforce ownership on writes.
