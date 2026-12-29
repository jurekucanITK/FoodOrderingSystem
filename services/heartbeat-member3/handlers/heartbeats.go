package handlers

import (
	"errors"
	"fmt"
	"net/http"
	"strings"
	"time"

	"heartbeat-member3/database"
	"heartbeat-member3/models"

	"github.com/gin-gonic/gin"
)

const (
	maxHeartbeatAge = 90 * time.Second
	historyLimit    = 100
)

type HeartbeatHandler struct {
	store *database.HeartbeatStore
}

func NewHeartbeatHandler(store *database.HeartbeatStore) *HeartbeatHandler {
	return &HeartbeatHandler{store: store}
}

func (h *HeartbeatHandler) Create(c *gin.Context) {
	var req models.CreateHeartbeatRequest
	if err := c.ShouldBindJSON(&req); err != nil {
		c.JSON(http.StatusBadRequest, gin.H{"detail": err.Error()})
		return
	}

	name := strings.TrimSpace(req.ServiceName)
	if name == "" {
		c.JSON(http.StatusBadRequest, gin.H{"detail": "imeStoritve is required"})
		return
	}

	record, err := h.store.Create(c.Request.Context(), name, req.Status, *req.ResponseTimeMs)
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to store heartbeat"})
		return
	}

	c.JSON(http.StatusCreated, models.HeartbeatResponse{
		ServiceName:    record.ServiceName,
		Status:         record.Status,
		ResponseTimeMs: record.ResponseTimeMs,
		ReceivedAt:     record.ReceivedAt.UTC(),
	})
}

func (h *HeartbeatHandler) GetAllServices(c *gin.Context) {
	records, err := h.store.GetLatestAll(c.Request.Context())
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to fetch service statuses"})
		return
	}

	statuses := make([]models.ServiceStatusResponse, 0, len(records))
	for _, r := range records {
		statuses = append(statuses, toStatusResponse(r))
	}

	c.JSON(http.StatusOK, statuses)
}

func (h *HeartbeatHandler) GetServiceByName(c *gin.Context) {
	name := c.Param("name")
	record, err := h.store.GetLatestByName(c.Request.Context(), name)
	if errors.Is(err, database.ErrNotFound) {
		c.JSON(http.StatusNotFound, gin.H{"detail": fmt.Sprintf("Service %s not found", name)})
		return
	}
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to fetch service status"})
		return
	}

	c.JSON(http.StatusOK, toStatusResponse(record))
}

func (h *HeartbeatHandler) GetServiceHistory(c *gin.Context) {
	name := c.Param("name")
	history, err := h.store.GetHistoryByName(c.Request.Context(), name, historyLimit)
	if errors.Is(err, database.ErrNotFound) {
		c.JSON(http.StatusNotFound, gin.H{"detail": fmt.Sprintf("Service %s not found", name)})
		return
	}
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to fetch heartbeat history"})
		return
	}

	for i := range history {
		history[i].ReceivedAt = history[i].ReceivedAt.UTC()
	}

	c.JSON(http.StatusOK, history)
}

func toStatusResponse(r models.HeartbeatRecord) models.ServiceStatusResponse {
	status := "UP"
	if r.Status == "DOWN" || time.Since(r.ReceivedAt) > maxHeartbeatAge {
		status = "DOWN"
	}
	return models.ServiceStatusResponse{
		ServiceName:    r.ServiceName,
		Status:         status,
		ResponseTimeMs: r.ResponseTimeMs,
		LastHeartbeat:  r.ReceivedAt.UTC(),
	}
}
