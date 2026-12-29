package heartbeat

import (
	"bytes"
	"context"
	"encoding/json"
	"log"
	"net/http"
	"os"
	"strings"
	"sync"
	"time"

	"github.com/jackc/pgx/v5/pgxpool"
)

var urlKeys = []string{
	"HEARTBEAT_URL_MEMBER1",
	"HEARTBEAT_URL_MEMBER2",
	"HEARTBEAT_URL_MEMBER3",
	"HEARTBEAT_URL_MEMBER4",
}

type payload struct {
	ServiceName    string `json:"imeStoritve"`
	Status         string `json:"status"`
	ResponseTimeMs int    `json:"odzivniCasMs"`
}

func Start(ctx context.Context, pool *pgxpool.Pool) {
	client := &http.Client{Timeout: 10 * time.Second}

	go func() {
		ticker := time.NewTicker(30 * time.Second)
		defer ticker.Stop()

		sendToAll(ctx, client, pool)
		for {
			select {
			case <-ctx.Done():
				return
			case <-ticker.C:
				sendToAll(ctx, client, pool)
			}
		}
	}()
}

func sendToAll(ctx context.Context, client *http.Client, pool *pgxpool.Pool) {
	urls := collectURLs()
	if len(urls) == 0 {
		return
	}

	start := time.Now()
	isUp := canConnect(ctx, pool)
	status := "UP"
	if !isUp {
		status = "DOWN"
	}

	body, err := json.Marshal(payload{
		ServiceName:    "delivery-service",
		Status:         status,
		ResponseTimeMs: int(time.Since(start).Milliseconds()),
	})
	if err != nil {
		log.Printf("Heartbeat marshal failed: %v", err)
		return
	}

	var wg sync.WaitGroup
	for _, baseURL := range urls {
		wg.Add(1)
		go func(url string) {
			defer wg.Done()
			send(ctx, client, url, body)
		}(baseURL)
	}
	wg.Wait()
}

func collectURLs() []string {
	var urls []string
	for _, key := range urlKeys {
		if value := strings.TrimSpace(os.Getenv(key)); value != "" {
			urls = append(urls, strings.TrimRight(value, "/"))
		}
	}
	return urls
}

func canConnect(ctx context.Context, pool *pgxpool.Pool) bool {
	pingCtx, cancel := context.WithTimeout(ctx, 5*time.Second)
	defer cancel()
	return pool.Ping(pingCtx) == nil
}

func send(ctx context.Context, client *http.Client, baseURL string, body []byte) {
	req, err := http.NewRequestWithContext(ctx, http.MethodPost, baseURL+"/api/heartbeats", bytes.NewReader(body))
	if err != nil {
		log.Printf("Heartbeat not sent to %s: %v", baseURL, err)
		return
	}
	req.Header.Set("Content-Type", "application/json")

	resp, err := client.Do(req)
	if err != nil {
		log.Printf("Heartbeat not sent to %s: %v", baseURL, err)
		return
	}
	defer resp.Body.Close()

	if resp.StatusCode < 200 || resp.StatusCode >= 300 {
		log.Printf("Heartbeat to %s failed with status %d", baseURL, resp.StatusCode)
	}
}
