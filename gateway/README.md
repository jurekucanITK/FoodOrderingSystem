# Gateway

Forwards API requests for users, reviews, dishes, categories and carts to their services.
Run `docker compose up --build gateway` and open `http://localhost:5000/docs`.

- `/api/{resource}` and `/api/{resource}/{path}` forward GET, POST, PUT and DELETE.
