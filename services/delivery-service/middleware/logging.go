package middleware

import (
	"fmt"
	"strings"

	"delivery-service/logging"

	"github.com/gin-gonic/gin"
	"github.com/google/uuid"
)

const CorrelationIDKey = "correlationId"

func Logger(publisher *logging.LogPublisher) gin.HandlerFunc {
	return func(c *gin.Context) {
		correlationID := strings.TrimSpace(c.GetHeader("X-Correlation-Id"))
		if correlationID == "" {
			correlationID = uuid.NewString()
		}

		c.Set(CorrelationIDKey, correlationID)
		c.Header("X-Correlation-Id", correlationID)

		c.Next()

		status := c.Writer.Status()
		level := "Info"
		if status >= 500 {
			level = "Error"
		} else if status >= 400 {
			level = "Warn"
		}

		scheme := "http"
		if c.Request.TLS != nil {
			scheme = "https"
		}
		fullURL := fmt.Sprintf("%s://%s%s", scheme, c.Request.Host, c.Request.URL.RequestURI())
		message := fmt.Sprintf("%s %s responded %d", c.Request.Method, c.Request.URL.Path, status)

		go publisher.Publish(level, fullURL, correlationID, message)
	}
}
