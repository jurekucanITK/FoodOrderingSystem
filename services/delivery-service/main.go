package main

import (
	"context"
	"log"
	"os"
	"time"

	"delivery-service/clients"
	"delivery-service/database"
	"delivery-service/handlers"
	"delivery-service/heartbeat"
	"delivery-service/logging"
	"delivery-service/middleware"

	"github.com/gin-gonic/gin"
)

func main() {
	jwtSecret := os.Getenv("JWT_SECRET")
	if len(jwtSecret) < 32 {
		log.Fatal("JWT_SECRET is not set or is shorter than 32 characters.")
	}

	databaseURL := getEnv("DATABASE_URL", "postgres://postgres:postgres@localhost:5438/delivery?sslmode=disable")
	ordersServiceURL := getEnv("ORDERS_SERVICE_URL", "http://localhost:5301")
	usersServiceURL := getEnv("USERS_SERVICE_URL", "http://localhost:5101")
	rabbitURL := getEnv("RABBITMQ_URL", "amqp://rabbit:rabbit@localhost:5672")
	port := getEnv("PORT", "5302")

	ctx, cancel := context.WithTimeout(context.Background(), 10*time.Second)
	pool, err := database.Connect(ctx, databaseURL)
	cancel()
	if err != nil {
		log.Fatalf("failed to connect to database: %v", err)
	}
	defer pool.Close()

	logPublisher := logging.NewLogPublisher(rabbitURL)
	defer logPublisher.Close()

	hbCtx, stopHB := context.WithCancel(context.Background())
	defer stopHB()
	heartbeat.Start(hbCtx, pool)

	store := database.NewDeliveryStore(pool)
	ordersClient := clients.NewOrdersClient(ordersServiceURL)
	usersClient := clients.NewUsersClient(usersServiceURL)
	handler := handlers.NewDeliveryHandler(store, ordersClient, usersClient)

	r := gin.Default()
	r.Use(middleware.Logger(logPublisher))
	r.GET("/openapi.yaml", func(c *gin.Context) {
		c.File("openapi.yaml")
	})

	deliveries := r.Group("/api/deliveries")
	deliveries.Use(middleware.RequireAuth(jwtSecret))
	{
		deliveries.GET("", handler.GetAll)
		deliveries.GET("/:id", handler.GetByID)
		deliveries.GET("/order/:orderId", handler.GetByOrderID)
		deliveries.POST("", handler.Create)
		deliveries.POST("/from-order/:orderId", handler.CreateFromOrder)
		deliveries.PUT("/:id/status", handler.UpdateStatus)
		deliveries.PUT("/:id/estimate", handler.UpdateEstimate)
		deliveries.DELETE("/:id", handler.Delete)
		deliveries.DELETE("/order/:orderId", handler.DeleteByOrderID)
	}

	if err := r.Run(":" + port); err != nil {
		log.Fatalf("failed to start server: %v", err)
	}
}

func getEnv(key, fallback string) string {
	if value := os.Getenv(key); value != "" {
		return value
	}
	return fallback
}
