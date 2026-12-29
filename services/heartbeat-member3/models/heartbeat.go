package models

import "time"

type HeartbeatRecord struct {
	ServiceName    string
	Status         string
	ResponseTimeMs int
	ReceivedAt     time.Time
}

type CreateHeartbeatRequest struct {
	ServiceName    string `json:"imeStoritve" binding:"required,min=1,max=100"`
	Status         string `json:"status" binding:"required,oneof=UP DOWN"`
	ResponseTimeMs *int   `json:"odzivniCasMs" binding:"required,gte=0"`
}

type HeartbeatResponse struct {
	ServiceName    string    `json:"imeStoritve"`
	Status         string    `json:"status"`
	ResponseTimeMs int       `json:"odzivniCasMs"`
	ReceivedAt     time.Time `json:"prejetOb"`
}

type ServiceStatusResponse struct {
	ServiceName    string    `json:"imeStoritve"`
	Status         string    `json:"status"`
	ResponseTimeMs int       `json:"odzivniCasMs"`
	LastHeartbeat  time.Time `json:"zadnjiHeartbeat"`
}

type HeartbeatHistoryResponse struct {
	Status         string    `json:"status"`
	ResponseTimeMs int       `json:"odzivniCasMs"`
	ReceivedAt     time.Time `json:"prejetOb"`
}
