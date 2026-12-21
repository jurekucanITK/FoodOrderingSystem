package logging

import (
	"context"
	"encoding/json"
	"log"
	"sync"
	"time"

	amqp "github.com/rabbitmq/amqp091-go"
)

type logMessage struct {
	Timestamp     string `json:"timestamp"`
	Level         string `json:"level"`
	URL           string `json:"url"`
	CorrelationID string `json:"correlationId"`
	Service       string `json:"service"`
	Message       string `json:"message"`
}

type LogPublisher struct {
	url  string
	mu   sync.Mutex
	conn *amqp.Connection
	ch   *amqp.Channel
}

func NewLogPublisher(rabbitURL string) *LogPublisher {
	return &LogPublisher{url: rabbitURL}
}

func (p *LogPublisher) Publish(level, url, correlationID, message string) {
	body, err := json.Marshal(logMessage{
		Timestamp:     time.Now().UTC().Format(time.RFC3339Nano),
		Level:         level,
		URL:           url,
		CorrelationID: correlationID,
		Service:       "delivery-service",
		Message:       message,
	})
	if err != nil {
		log.Printf("log marshal failed: %v", err)
		return
	}

	// AMQP kanal ni varen za hkratno pošiljanje iz več gorutin, zato ga ščiti mutex
	p.mu.Lock()
	defer p.mu.Unlock()

	if p.ch == nil || p.ch.IsClosed() {
		if err := p.connect(); err != nil {
			log.Printf("Log not sent to RabbitMQ: %v", err)
			return
		}
	}

	ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer cancel()

	err = p.ch.PublishWithContext(ctx, "logs", "log", false, false, amqp.Publishing{
		DeliveryMode: amqp.Persistent,
		ContentType:  "application/json",
		Body:         body,
	})
	if err != nil {
		log.Printf("Log not sent to RabbitMQ: %v", err)
		p.reset()
	}
}

func (p *LogPublisher) Close() {
	p.mu.Lock()
	defer p.mu.Unlock()
	p.reset()
}

func (p *LogPublisher) connect() error {
	p.reset()

	conn, err := amqp.Dial(p.url)
	if err != nil {
		return err
	}

	ch, err := conn.Channel()
	if err != nil {
		_ = conn.Close()
		return err
	}

	if err := ch.ExchangeDeclare("logs", "direct", true, false, false, false, nil); err != nil {
		_ = ch.Close()
		_ = conn.Close()
		return err
	}
	if _, err := ch.QueueDeclare("logs-queue", true, false, false, false, nil); err != nil {
		_ = ch.Close()
		_ = conn.Close()
		return err
	}
	if err := ch.QueueBind("logs-queue", "log", "logs", false, nil); err != nil {
		_ = ch.Close()
		_ = conn.Close()
		return err
	}

	p.conn = conn
	p.ch = ch
	return nil
}

func (p *LogPublisher) reset() {
	if p.ch != nil {
		_ = p.ch.Close()
		p.ch = nil
	}
	if p.conn != nil {
		_ = p.conn.Close()
		p.conn = nil
	}
}
