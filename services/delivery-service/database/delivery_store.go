package database

import (
	"context"
	"errors"

	"delivery-service/models"

	"github.com/jackc/pgx/v5"
	"github.com/jackc/pgx/v5/pgconn"
	"github.com/jackc/pgx/v5/pgxpool"
)

var (
	ErrNotFound      = errors.New("delivery not found")
	ErrAlreadyExists = errors.New("delivery already exists")
)

type DeliveryStore struct {
	pool *pgxpool.Pool
}

func NewDeliveryStore(pool *pgxpool.Pool) *DeliveryStore {
	return &DeliveryStore{pool: pool}
}

func (s *DeliveryStore) GetAll(ctx context.Context) ([]models.Delivery, error) {
	rows, err := s.pool.Query(ctx,
		`SELECT id, order_id, address, status, estimated_time FROM deliveries ORDER BY id`)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	// Prazen slice (ne nil), da se v JSON serializira kot [] namesto null.
	deliveries := make([]models.Delivery, 0)
	for rows.Next() {
		var d models.Delivery
		if err := rows.Scan(&d.ID, &d.OrderID, &d.Address, &d.Status, &d.EstimatedTime); err != nil {
			return nil, err
		}
		deliveries = append(deliveries, d)
	}
	if err := rows.Err(); err != nil {
		return nil, err
	}

	return deliveries, nil
}

func (s *DeliveryStore) GetByID(ctx context.Context, id int) (models.Delivery, error) {
	return s.scanOne(ctx,
		`SELECT id, order_id, address, status, estimated_time FROM deliveries WHERE id = $1`, id)
}

func (s *DeliveryStore) GetByOrderID(ctx context.Context, orderID int) (models.Delivery, error) {
	return s.scanOne(ctx,
		`SELECT id, order_id, address, status, estimated_time FROM deliveries WHERE order_id = $1`, orderID)
}

func (s *DeliveryStore) Create(ctx context.Context, orderID int, address string, estimatedTime int) (models.Delivery, error) {
	var d models.Delivery
	err := s.pool.QueryRow(ctx,
		`INSERT INTO deliveries (order_id, address, status, estimated_time)
		 VALUES ($1, $2, 'Preparing', $3)
		 RETURNING id, order_id, address, status, estimated_time`,
		orderID, address, estimatedTime).
		Scan(&d.ID, &d.OrderID, &d.Address, &d.Status, &d.EstimatedTime)
	if isUniqueViolation(err) {
		return models.Delivery{}, ErrAlreadyExists
	}
	if err != nil {
		return models.Delivery{}, err
	}

	return d, nil
}

func (s *DeliveryStore) UpdateStatus(ctx context.Context, id int, status string) (models.Delivery, error) {
	return s.scanOne(ctx,
		`UPDATE deliveries SET status = $1 WHERE id = $2
		 RETURNING id, order_id, address, status, estimated_time`,
		status, id)
}

func (s *DeliveryStore) UpdateEstimate(ctx context.Context, id int, estimatedTime *int, address *string) (models.Delivery, error) {
	return s.scanOne(ctx,
		`UPDATE deliveries
		 SET estimated_time = COALESCE($1, estimated_time),
		     address = COALESCE($2, address)
		 WHERE id = $3
		 RETURNING id, order_id, address, status, estimated_time`,
		estimatedTime, address, id)
}

func (s *DeliveryStore) Delete(ctx context.Context, id int) error {
	return s.execDelete(ctx, `DELETE FROM deliveries WHERE id = $1`, id)
}

func (s *DeliveryStore) DeleteByOrderID(ctx context.Context, orderID int) error {
	return s.execDelete(ctx, `DELETE FROM deliveries WHERE order_id = $1`, orderID)
}

func (s *DeliveryStore) scanOne(ctx context.Context, query string, args ...any) (models.Delivery, error) {
	var d models.Delivery
	err := s.pool.QueryRow(ctx, query, args...).
		Scan(&d.ID, &d.OrderID, &d.Address, &d.Status, &d.EstimatedTime)
	if errors.Is(err, pgx.ErrNoRows) {
		return models.Delivery{}, ErrNotFound
	}
	if err != nil {
		return models.Delivery{}, err
	}

	return d, nil
}

func (s *DeliveryStore) execDelete(ctx context.Context, query string, id int) error {
	tag, err := s.pool.Exec(ctx, query, id)
	if err != nil {
		return err
	}
	if tag.RowsAffected() == 0 {
		return ErrNotFound
	}

	return nil
}

func isUniqueViolation(err error) bool {
	var pgErr *pgconn.PgError
	return errors.As(err, &pgErr) && pgErr.Code == "23505"
}
