package clients

import (
	"context"
	"encoding/json"
	"fmt"
	"net/http"
	"strings"
	"time"
)

type OrderInfo struct {
	ID     int `json:"id"`
	UserID int `json:"userId"`
}

type OrdersClient struct {
	baseURL string
	http    *http.Client
}

func NewOrdersClient(baseURL string) *OrdersClient {
	return &OrdersClient{
		baseURL: strings.TrimRight(baseURL, "/"),
		http:    &http.Client{Timeout: 5 * time.Second},
	}
}

func (c *OrdersClient) GetOrder(ctx context.Context, orderID int, authorization, correlationID string) (*OrderInfo, bool, error) {
	req, err := http.NewRequestWithContext(ctx, http.MethodGet, fmt.Sprintf("%s/api/orders/%d", c.baseURL, orderID), nil)
	if err != nil {
		return nil, false, err
	}
	req.Header.Set("Authorization", authorization)
	req.Header.Set("X-Correlation-Id", correlationID)

	resp, err := c.http.Do(req)
	if err != nil {
		return nil, false, err
	}
	defer resp.Body.Close()

	if resp.StatusCode == http.StatusNotFound {
		return nil, false, nil
	}
	if resp.StatusCode < 200 || resp.StatusCode >= 300 {
		return nil, false, fmt.Errorf("orders-service returned status %d", resp.StatusCode)
	}

	var order OrderInfo
	if err := json.NewDecoder(resp.Body).Decode(&order); err != nil {
		return nil, false, err
	}

	return &order, true, nil
}
