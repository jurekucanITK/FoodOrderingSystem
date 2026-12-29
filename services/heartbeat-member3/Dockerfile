FROM golang:1.26-alpine AS build
WORKDIR /src

COPY go.mod go.sum ./
RUN go mod download

COPY . .
RUN CGO_ENABLED=0 GOOS=linux go build -o /app/heartbeat-service .

FROM alpine:3.21
RUN apk add --no-cache ca-certificates && adduser -D -H app
WORKDIR /app
COPY --from=build /app/heartbeat-service .
COPY --from=build /src/openapi.yaml .

ENV GIN_MODE=release

USER app
EXPOSE 8080
ENTRYPOINT ["./heartbeat-service"]
