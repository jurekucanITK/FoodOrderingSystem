package handlers

import (
	"errors"
	"fmt"
	"net/http"
	"strconv"
	"strings"

	"delivery-service/clients"
	"delivery-service/database"
	"delivery-service/models"

	"github.com/gin-gonic/gin"
)

type DeliveryHandler struct {
	store        *database.DeliveryStore
	ordersClient *clients.OrdersClient
	usersClient  *clients.UsersClient
}

func NewDeliveryHandler(store *database.DeliveryStore, ordersClient *clients.OrdersClient, usersClient *clients.UsersClient) *DeliveryHandler {
	return &DeliveryHandler{
		store:        store,
		ordersClient: ordersClient,
		usersClient:  usersClient,
	}
}

func (h *DeliveryHandler) GetAll(c *gin.Context) {
	deliveries, err := h.store.GetAll(c.Request.Context())
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to fetch deliveries"})
		return
	}

	c.JSON(http.StatusOK, deliveries)
}

func (h *DeliveryHandler) GetByID(c *gin.Context) {
	id, ok := parsePositiveID(c, "id")
	if !ok {
		return
	}

	d, err := h.store.GetByID(c.Request.Context(), id)
	if errors.Is(err, database.ErrNotFound) {
		c.JSON(http.StatusNotFound, gin.H{"detail": fmt.Sprintf("Delivery %d not found", id)})
		return
	}
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to fetch delivery"})
		return
	}

	c.JSON(http.StatusOK, d)
}

func (h *DeliveryHandler) GetByOrderID(c *gin.Context) {
	orderID, ok := parsePositiveID(c, "orderId")
	if !ok {
		return
	}

	d, err := h.store.GetByOrderID(c.Request.Context(), orderID)
	if errors.Is(err, database.ErrNotFound) {
		c.JSON(http.StatusNotFound, gin.H{"detail": fmt.Sprintf("Delivery for order %d not found", orderID)})
		return
	}
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to fetch delivery"})
		return
	}

	c.JSON(http.StatusOK, d)
}

func (h *DeliveryHandler) Create(c *gin.Context) {
	var req models.CreateDeliveryRequest
	if err := c.ShouldBindJSON(&req); err != nil {
		c.JSON(http.StatusBadRequest, gin.H{"detail": err.Error()})
		return
	}

	address := strings.TrimSpace(req.Address)
	if len(address) < 3 {
		c.JSON(http.StatusBadRequest, gin.H{"detail": "Address must be at least 3 characters"})
		return
	}

	_, exists, err := h.ordersClient.GetOrder(c.Request.Context(), req.OrderID)
	if err != nil {
		c.JSON(http.StatusServiceUnavailable, gin.H{"detail": "Orders service is unavailable"})
		return
	}
	if !exists {
		c.JSON(http.StatusBadRequest, gin.H{"detail": fmt.Sprintf("Order %d does not exist", req.OrderID)})
		return
	}

	d, err := h.store.Create(c.Request.Context(), req.OrderID, address, req.EstimatedTime)
	if errors.Is(err, database.ErrAlreadyExists) {
		c.JSON(http.StatusConflict, gin.H{"detail": fmt.Sprintf("Delivery for order %d already exists", req.OrderID)})
		return
	}
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to create delivery"})
		return
	}

	c.JSON(http.StatusCreated, d)
}

func (h *DeliveryHandler) CreateFromOrder(c *gin.Context) {
	orderID, ok := parsePositiveID(c, "orderId")
	if !ok {
		return
	}

	order, exists, err := h.ordersClient.GetOrder(c.Request.Context(), orderID)
	if err != nil {
		c.JSON(http.StatusServiceUnavailable, gin.H{"detail": "Orders service is unavailable"})
		return
	}
	if !exists {
		c.JSON(http.StatusNotFound, gin.H{"detail": fmt.Sprintf("Order %d not found", orderID)})
		return
	}

	user, userExists, err := h.usersClient.GetUser(c.Request.Context(), order.UserID)
	if err != nil {
		c.JSON(http.StatusServiceUnavailable, gin.H{"detail": "Users service is unavailable"})
		return
	}
	if !userExists {
		c.JSON(http.StatusBadRequest, gin.H{"detail": fmt.Sprintf("User %d does not exist", order.UserID)})
		return
	}

	d, err := h.store.Create(c.Request.Context(), orderID, user.FormattedAddress(), 30)
	if errors.Is(err, database.ErrAlreadyExists) {
		c.JSON(http.StatusConflict, gin.H{"detail": fmt.Sprintf("Delivery for order %d already exists", orderID)})
		return
	}
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to create delivery"})
		return
	}

	c.JSON(http.StatusCreated, d)
}

func (h *DeliveryHandler) UpdateStatus(c *gin.Context) {
	id, ok := parsePositiveID(c, "id")
	if !ok {
		return
	}

	var req models.UpdateStatusRequest
	if err := c.ShouldBindJSON(&req); err != nil {
		c.JSON(http.StatusBadRequest, gin.H{"detail": err.Error()})
		return
	}

	d, err := h.store.UpdateStatus(c.Request.Context(), id, req.Status)
	if errors.Is(err, database.ErrNotFound) {
		c.JSON(http.StatusNotFound, gin.H{"detail": fmt.Sprintf("Delivery %d not found", id)})
		return
	}
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to update delivery status"})
		return
	}

	c.JSON(http.StatusOK, d)
}

func (h *DeliveryHandler) UpdateEstimate(c *gin.Context) {
	id, ok := parsePositiveID(c, "id")
	if !ok {
		return
	}

	var req models.UpdateEstimateRequest
	if err := c.ShouldBindJSON(&req); err != nil {
		c.JSON(http.StatusBadRequest, gin.H{"detail": err.Error()})
		return
	}

	if req.EstimatedTime == nil && req.Address == nil {
		c.JSON(http.StatusBadRequest, gin.H{"detail": "At least one of estimatedTime or address must be provided"})
		return
	}

	var address *string
	if req.Address != nil {
		trimmed := strings.TrimSpace(*req.Address)
		if len(trimmed) < 3 {
			c.JSON(http.StatusBadRequest, gin.H{"detail": "Address must be at least 3 characters"})
			return
		}
		address = &trimmed
	}

	d, err := h.store.UpdateEstimate(c.Request.Context(), id, req.EstimatedTime, address)
	if errors.Is(err, database.ErrNotFound) {
		c.JSON(http.StatusNotFound, gin.H{"detail": fmt.Sprintf("Delivery %d not found", id)})
		return
	}
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to update delivery"})
		return
	}

	c.JSON(http.StatusOK, d)
}

func (h *DeliveryHandler) Delete(c *gin.Context) {
	id, ok := parsePositiveID(c, "id")
	if !ok {
		return
	}

	err := h.store.Delete(c.Request.Context(), id)
	if errors.Is(err, database.ErrNotFound) {
		c.JSON(http.StatusNotFound, gin.H{"detail": fmt.Sprintf("Delivery %d not found", id)})
		return
	}
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to delete delivery"})
		return
	}

	c.Status(http.StatusNoContent)
}

func (h *DeliveryHandler) DeleteByOrderID(c *gin.Context) {
	orderID, ok := parsePositiveID(c, "orderId")
	if !ok {
		return
	}

	err := h.store.DeleteByOrderID(c.Request.Context(), orderID)
	if errors.Is(err, database.ErrNotFound) {
		c.JSON(http.StatusNotFound, gin.H{"detail": fmt.Sprintf("Delivery for order %d not found", orderID)})
		return
	}
	if err != nil {
		c.JSON(http.StatusInternalServerError, gin.H{"detail": "Failed to delete delivery"})
		return
	}

	c.Status(http.StatusNoContent)
}

func parsePositiveID(c *gin.Context, param string) (int, bool) {
	value, err := strconv.Atoi(c.Param(param))
	if err != nil || value < 1 {
		c.JSON(http.StatusBadRequest, gin.H{"detail": fmt.Sprintf("Invalid %s", param)})
		return 0, false
	}
	return value, true
}
