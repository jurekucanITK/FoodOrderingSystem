package database

import (
	"context"
	"errors"

	"heartbeat-member3/models"

	"github.com/jackc/pgx/v5"
	"github.com/jackc/pgx/v5/pgxpool"
)

var ErrNotFound = errors.New("service not found")

type HeartbeatStore struct {
	pool *pgxpool.Pool
}

func NewHeartbeatStore(pool *pgxpool.Pool) *HeartbeatStore {
	return &HeartbeatStore{pool: pool}
}

func (s *HeartbeatStore) Create(ctx context.Context, serviceName, status string, responseTimeMs int) (models.HeartbeatRecord, error) {
	var h models.HeartbeatRecord
	err := s.pool.QueryRow(ctx,
		`INSERT INTO heartbeats (service_name, status, response_time_ms)
		 VALUES ($1, $2, $3)
		 RETURNING service_name, status, response_time_ms, received_at`,
		serviceName, status, responseTimeMs).
		Scan(&h.ServiceName, &h.Status, &h.ResponseTimeMs, &h.ReceivedAt)
	if err != nil {
		return models.HeartbeatRecord{}, err
	}
	return h, nil
}

func (s *HeartbeatStore) GetLatestAll(ctx context.Context) ([]models.HeartbeatRecord, error) {
	rows, err := s.pool.Query(ctx,
		`SELECT DISTINCT ON (service_name) service_name, status, response_time_ms, received_at
		 FROM heartbeats
		 ORDER BY service_name, received_at DESC`)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	// Prazen slice (ne nil), da se v JSON vrne [] namesto null.
	items := make([]models.HeartbeatRecord, 0)
	for rows.Next() {
		var h models.HeartbeatRecord
		if err := rows.Scan(&h.ServiceName, &h.Status, &h.ResponseTimeMs, &h.ReceivedAt); err != nil {
			return nil, err
		}
		items = append(items, h)
	}
	if err := rows.Err(); err != nil {
		return nil, err
	}
	return items, nil
}

func (s *HeartbeatStore) GetLatestByName(ctx context.Context, name string) (models.HeartbeatRecord, error) {
	var h models.HeartbeatRecord
	err := s.pool.QueryRow(ctx,
		`SELECT service_name, status, response_time_ms, received_at
		 FROM heartbeats
		 WHERE service_name = $1
		 ORDER BY received_at DESC
		 LIMIT 1`,
		name).
		Scan(&h.ServiceName, &h.Status, &h.ResponseTimeMs, &h.ReceivedAt)
	if errors.Is(err, pgx.ErrNoRows) {
		return models.HeartbeatRecord{}, ErrNotFound
	}
	if err != nil {
		return models.HeartbeatRecord{}, err
	}
	return h, nil
}

func (s *HeartbeatStore) GetHistoryByName(ctx context.Context, name string, limit int) ([]models.HeartbeatHistoryResponse, error) {
	rows, err := s.pool.Query(ctx,
		`SELECT status, response_time_ms, received_at
		 FROM heartbeats
		 WHERE service_name = $1
		 ORDER BY received_at DESC
		 LIMIT $2`,
		name, limit)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	history := make([]models.HeartbeatHistoryResponse, 0)
	for rows.Next() {
		var item models.HeartbeatHistoryResponse
		if err := rows.Scan(&item.Status, &item.ResponseTimeMs, &item.ReceivedAt); err != nil {
			return nil, err
		}
		history = append(history, item)
	}
	if err := rows.Err(); err != nil {
		return nil, err
	}
	if len(history) == 0 {
		return nil, ErrNotFound
	}
	return history, nil
}
