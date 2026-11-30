package database

import (
	"context"

	"github.com/jackc/pgx/v5/pgxpool"
)

func Connect(ctx context.Context, databaseURL string) (*pgxpool.Pool, error) {
	pool, err := pgxpool.New(ctx, databaseURL)
	if err != nil {
		return nil, err
	}

	if err := pool.Ping(ctx); err != nil {
		pool.Close()
		return nil, err
	}

	if err := initSchema(ctx, pool); err != nil {
		pool.Close()
		return nil, err
	}

	if err := seed(ctx, pool); err != nil {
		pool.Close()
		return nil, err
	}

	return pool, nil
}

func initSchema(ctx context.Context, pool *pgxpool.Pool) error {
	_, err := pool.Exec(ctx, `
		CREATE TABLE IF NOT EXISTS deliveries (
			id SERIAL PRIMARY KEY,
			order_id INT NOT NULL UNIQUE,
			address VARCHAR(250) NOT NULL,
			status VARCHAR(30) NOT NULL DEFAULT 'Preparing',
			estimated_time INT NOT NULL
		)
	`)
	return err
}

func seed(ctx context.Context, pool *pgxpool.Pool) error {
	var count int
	if err := pool.QueryRow(ctx, `SELECT COUNT(*) FROM deliveries`).Scan(&count); err != nil {
		return err
	}
	if count > 0 {
		return nil
	}

	_, err := pool.Exec(ctx, `
		INSERT INTO deliveries (order_id, address, status, estimated_time)
		VALUES
			(1, 'Slovenska cesta 10, 1000 Ljubljana', 'OnTheWay', 25),
			(2, 'Glavni trg 5, 2000 Maribor', 'Preparing', 35)
	`)
	return err
}
