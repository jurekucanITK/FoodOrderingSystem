package models

type Delivery struct {
	ID            int    `json:"id"`
	OrderID       int    `json:"orderId"`
	Address       string `json:"address"`
	Status        string `json:"status"`
	EstimatedTime int    `json:"estimatedTime"`
}

type CreateDeliveryRequest struct {
	OrderID       int    `json:"orderId" binding:"required,gte=1"`
	Address       string `json:"address" binding:"required,min=3,max=250"`
	EstimatedTime int    `json:"estimatedTime" binding:"required,gte=1,lte=240"`
}

type UpdateStatusRequest struct {
	Status string `json:"status" binding:"required,oneof=Preparing OnTheWay Delivered"`
}

type UpdateEstimateRequest struct {
	EstimatedTime *int    `json:"estimatedTime" binding:"omitempty,gte=1,lte=240"`
	Address       *string `json:"address" binding:"omitempty,min=3,max=250"`
}
