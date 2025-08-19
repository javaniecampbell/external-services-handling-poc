# Email Notification System - API Documentation

## 📋 Table of Contents
- [Overview](#overview)
- [Authentication](#authentication)
- [Base URLs](#base-urls)
- [Common Response Formats](#common-response-formats)
- [API Endpoints](#api-endpoints)
- [SignalR Hub](#signalr-hub)
- [Error Handling](#error-handling)
- [Rate Limiting](#rate-limiting)
- [Examples](#examples)
- [SDK and Client Libraries](#sdk-and-client-libraries)

## 🎯 Overview

The Email Notification System provides RESTful APIs for managing application submissions, monitoring email delivery, and system administration. All APIs follow REST conventions and return JSON responses.

### API Features
- **RESTful Design**: Standard HTTP methods and status codes
- **Real-time Updates**: SignalR WebSocket integration
- **Comprehensive Monitoring**: Health checks and metrics
- **Error Handling**: Consistent error response format
- **Rate Limiting**: Protection against abuse
- **Documentation**: OpenAPI/Swagger specification

### Supported Formats
- **Request**: JSON
- **Response**: JSON
- **WebSocket**: SignalR protocol

## 🔒 Authentication

### Development (No Authentication)
```http
GET /api/applications/emails/audit
Content-Type: application/json
```

### Production (Future - JWT Bearer)
```http
GET /api/applications/emails/audit
Authorization: Bearer <jwt_token>
Content-Type: application/json
```

### API Key (Future - Admin Endpoints)
```http
GET /api/admin/email-stats
X-API-Key: <api_key>
Content-Type: application/json
```

## 🌐 Base URLs

| Environment | Base URL | SignalR Hub |
|-------------|----------|-------------|
| **Development** | `http://localhost:5000/api` | `http://localhost:5000/emailHub` |
| **Staging** | `https://staging-api.emailsystem.com/api` | `https://staging-api.emailsystem.com/emailHub` |
| **Production** | `https://api.emailsystem.com/api` | `https://api.emailsystem.com/emailHub` |

## 📄 Common Response Formats

### Success Response
```json
{
  "data": { /* response data */ },
  "timestamp": "2024-01-15T10:30:00Z",
  "version": "1.0.0"
}
```

### Error Response
```json
{
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "The request contains invalid data",
    "details": [
      {
        "field": "applicantEmail",
        "message": "Invalid email format"
      }
    ]
  },
  "timestamp": "2024-01-15T10:30:00Z",
  "traceId": "abc123def456"
}
```

### Pagination Response
```json
{
  "data": [ /* array of items */ ],
  "pagination": {
    "page": 1,
    "pageSize": 50,
    "totalItems": 150,
    "totalPages": 3,
    "hasNext": true,
    "hasPrevious": false
  },
  "timestamp": "2024-01-15T10:30:00Z"
}
```

## 🚀 API Endpoints

### 1. Applications API

#### Submit Application
Creates a new application and triggers email notification.

```http
POST /api/applications
```

**Request Body:**
```json
{
  "applicantName": "John Doe",
  "applicantEmail": "john@example.com",
  "applicationType": "Loan",
  "additionalData": {
    "phoneNumber": "555-1234",
    "income": "75000",
    "employmentStatus": "Employed"
  }
}
```

**Response (202 Accepted):**
```json
{
  "applicationId": "123e4567-e89b-12d3-a456-426614174000",
  "status": "Submitted",
  "createdAt": "2024-01-15T10:30:00Z"
}
```

**Response Codes:**
- `202 Accepted` - Application submitted successfully
- `400 Bad Request` - Invalid request data
- `429 Too Many Requests` - Rate limit exceeded
- `500 Internal Server Error` - Server error

#### Get Application Status
```http
GET /api/applications/{applicationId}
```

**Response (200 OK):**
```json
{
  "applicationId": "123e4567-e89b-12d3-a456-426614174000",
  "applicantName": "John Doe",
  "applicantEmail": "john@example.com",
  "applicationType": "Loan",
  "status": "Submitted",
  "createdAt": "2024-01-15T10:30:00Z",
  "updatedAt": "2024-01-15T10:30:00Z",
  "emails": [
    {
      "emailId": "456e7890-e89b-12d3-a456-426614174001",
      "templateId": "loan-confirmation",
      "status": "Completed",
      "createdAt": "2024-01-15T10:30:00Z"
    }
  ]
}
```

#### Get Email Audit Log
```http
GET /api/applications/emails/audit?applicationId={guid}&page={int}&pageSize={int}
```

**Query Parameters:**
- `applicationId` (optional): Filter by application ID
- `page` (optional, default: 1): Page number
- `pageSize` (optional, default: 50): Items per page

**Response (200 OK):**
```json
{
  "data": [
    {
      "emailId": "456e7890-e89b-12d3-a456-426614174001",
      "status": "Completed",
      "details": "Email sent successfully via SendGrid",
      "createdAt": "2024-01-15T10:32:00Z"
    },
    {
      "emailId": "456e7890-e89b-12d3-a456-426614174001",
      "status": "Processing",
      "details": "Email being processed by Azure Functions",
      "createdAt": "2024-01-15T10:31:00Z"
    }
  ],
  "pagination": {
    "page": 1,
    "pageSize": 50,
    "totalItems": 25,
    "totalPages": 1,
    "hasNext": false,
    "hasPrevious": false
  }
}
```

### 2. Admin API

#### Get Applications List
```http
GET /api/admin/applications?page={int}&pageSize={int}&status={string}
```

**Query Parameters:**
- `page` (optional, default: 1): Page number
- `pageSize` (optional, default: 50): Items per page
- `status` (optional): Filter by status

**Response (200 OK):**
```json
{
  "data": [
    {
      "applicationId": "123e4567-e89b-12d3-a456-426614174000",
      "applicantName": "John Doe",
      "applicantEmail": "john@example.com",
      "applicationType": "Loan",
      "status": "Submitted",
      "createdAt": "2024-01-15T10:30:00Z"
    }
  ],
  "pagination": {
    "page": 1,
    "pageSize": 50,
    "totalItems": 250,
    "totalPages": 5,
    "hasNext": true,
    "hasPrevious": false
  }
}
```

#### Get Email Statistics
```http
GET /api/admin/email-stats
```

**Response (200 OK):**
```json
{
  "totalEmails": 1250,
  "completed": 1180,
  "failed": 45,
  "processing": 25,
  "successRate": 94.4,
  "averageProcessingTime": "28.5",
  "lastUpdated": "2024-01-15T10:30:00Z",
  "breakdown": {
    "byTemplate": {
      "loan-confirmation": 650,
      "account-confirmation": 400,
      "card-confirmation": 200
    },
    "byStatus": {
      "Initiated": 15,
      "Created": 10,
      "Processing": 25,
      "Completed": 1180,
      "Failed": 45
    }
  }
}
```

#### Retry Failed Email
```http
POST /api/admin/emails/{emailId}/retry
```

**Response (200 OK):**
```json
{
  "message": "Email retry initiated",
  "emailId": "456e7890-e89b-12d3-a456-426614174001",
  "newStatus": "Initiated",
  "retryAttempt": 2,
  "scheduledAt": "2024-01-15T10:35:00Z"
}
```

### 3. Monitoring API

#### Health Check
```http
GET /health
```

**Response (200 OK):**
```json
{
  "status": "Healthy",
  "timestamp": "2024-01-15T10:30:00Z",
  "version": "1.0.0",
  "checks": {
    "database": {
      "status": "Healthy",
      "responseTime": "12ms"
    },
    "serviceBus": {
      "status": "Healthy",
      "responseTime": "8ms"
    },
    "signalR": {
      "status": "Healthy",
      "activeConnections": 45
    },
    "sendGrid": {
      "status": "Healthy",
      "responseTime": "156ms"
    }
  }
}
```

#### SignalR Status
```http
GET /api/monitoring/signalr/status
```

**Response (200 OK):**
```json
{
  "status": "healthy",
  "hubUrl": "/emailHub",
  "timestamp": "2024-01-15T10:30:00Z",
  "connections": {
    "total": 45,
    "admin": 12,
    "customer": 33
  },
  "supportedTransports": ["WebSockets", "ServerSentEvents", "LongPolling"]
}
```

#### Send Test Notification
```http
POST /api/monitoring/signalr/test-notification
```

**Request Body:**
```json
{
  "message": "Test notification from monitoring API",
  "level": "info"
}
```

**Response (200 OK):**
```json
{
  "message": "Test notification sent successfully",
  "timestamp": "2024-01-15T10:30:00Z",
  "notificationId": "test-789xyz"
}
```

## 🔄 SignalR Hub

### Hub URL
```
/emailHub
```

### Connection
```javascript
const connection = new HubConnectionBuilder()
    .withUrl('/emailHub')
    .withAutomaticReconnect()
    .build();

await connection.start();
```

### Groups

#### Join Application Group (Customer)
```javascript
await connection.invoke('JoinApplicationGroup', applicationId);
```

#### Join Admin Group
```javascript
await connection.invoke('JoinAdminGroup');
```

#### Leave Groups
```javascript
await connection.invoke('LeaveApplicationGroup', applicationId);
await connection.invoke('LeaveAdminGroup');
```

### Events

#### Email Status Changed (Admin)
```javascript
connection.on('EmailStatusChanged', (notification) => {
    console.log('Email status update:', notification);
    // {
    //   emailId: "456e7890-e89b-12d3-a456-426614174001",
    //   status: "Completed",
    //   details: "Email sent successfully",
    //   timestamp: "2024-01-15T10:32:00Z",
    //   applicationId: "123e4567-e89b-12d3-a456-426614174000"
    // }
});
```

#### Application Email Status Changed (Customer)
```javascript
connection.on('ApplicationEmailStatusChanged', (notification) => {
    console.log('My email status:', notification);
    // {
    //   emailId: "456e7890-e89b-12d3-a456-426614174001",
    //   status: "Completed",
    //   details: "Email sent successfully",
    //   timestamp: "2024-01-15T10:32:00Z",
    //   applicationId: "123e4567-e89b-12d3-a456-426614174000"
    // }
});
```

#### Email Statistics Updated (Admin)
```javascript
connection.on('EmailStatsUpdated', (stats) => {
    console.log('Updated stats:', stats);
    // {
    //   totalEmails: 1251,
    //   completed: 1181,
    //   failed: 45,
    //   processing: 25,
    //   successRate: 94.4,
    //   timestamp: "2024-01-15T10:32:00Z"
    // }
});
```

#### Application Created (Admin)
```javascript
connection.on('ApplicationCreated', (notification) => {
    console.log('New application:', notification);
    // {
    //   applicationId: "789e0123-e89b-12d3-a456-426614174002",
    //   applicantName: "Jane Smith",
    //   applicationType: "Account",
    //   timestamp: "2024-01-15T10:32:00Z"
    // }
});
```

#### System Alert (Admin)
```javascript
connection.on('SystemAlert', (alert) => {
    console.log('System alert:', alert);
    // {
    //   message: "High email failure rate detected",
    //   level: "warning",
    //   timestamp: "2024-01-15T10:32:00Z"
    // }
});
```

## ❌ Error Handling

### HTTP Status Codes
| Code | Description | When Used |
|------|-------------|-----------|
| `200 OK` | Success | Successful GET requests |
| `201 Created` | Resource created | Successful POST with resource creation |
| `202 Accepted` | Request accepted | Async operations started |
| `400 Bad Request` | Invalid request | Validation errors, malformed JSON |
| `401 Unauthorized` | Authentication required | Missing or invalid credentials |
| `403 Forbidden` | Access denied | Insufficient permissions |
| `404 Not Found` | Resource not found | Invalid endpoint or resource ID |
| `409 Conflict` | Resource conflict | Duplicate resource creation |
| `429 Too Many Requests` | Rate limit exceeded | Too many requests from client |
| `500 Internal Server Error` | Server error | Unexpected server errors |
| `503 Service Unavailable` | Service down | Maintenance or overload |

### Error Response Format
```json
{
  "error": {
    "code": "SPECIFIC_ERROR_CODE",
    "message": "Human-readable error message",
    "details": [
      {
        "field": "fieldName",
        "message": "Field-specific error message"
      }
    ]
  },
  "timestamp": "2024-01-15T10:30:00Z",
  "traceId": "abc123def456"
}
```

### Common Error Codes
| Code | HTTP Status | Description |
|------|-------------|-------------|
| `VALIDATION_ERROR` | 400 | Request validation failed |
| `RESOURCE_NOT_FOUND` | 404 | Requested resource doesn't exist |
| `DUPLICATE_RESOURCE` | 409 | Resource already exists |
| `RATE_LIMIT_EXCEEDED` | 429 | Too many requests |
| `SERVICE_UNAVAILABLE` | 503 | External service unavailable |
| `INTERNAL_ERROR` | 500 | Unexpected server error |

### Validation Errors
```json
{
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "The request contains invalid data",
    "details": [
      {
        "field": "applicantEmail",
        "message": "Email address is required"
      },
      {
        "field": "applicantName",
        "message": "Name must be at least 2 characters"
      }
    ]
  },
  "timestamp": "2024-01-15T10:30:00Z",
  "traceId": "validation-abc123"
}
```

## 🚦 Rate Limiting

### Rate Limits
| Endpoint Pattern | Limit | Window |
|------------------|-------|--------|
| `POST /api/applications` | 10 requests | 1 minute |
| `GET /api/applications/*` | 100 requests | 1 minute |
| `GET /api/admin/*` | 1000 requests | 1 minute |
| `POST /api/admin/*/retry` | 5 requests | 1 minute |

### Rate Limit Headers
```http
HTTP/1.1 200 OK
X-RateLimit-Limit: 100
X-RateLimit-Remaining: 95
X-RateLimit-Reset: 1642247400
X-RateLimit-Window: 60
```

### Rate Limit Exceeded Response
```http
HTTP/1.1 429 Too Many Requests
X-RateLimit-Limit: 10
X-RateLimit-Remaining: 0
X-RateLimit-Reset: 1642247460
Retry-After: 60

{
  "error": {
    "code": "RATE_LIMIT_EXCEEDED",
    "message": "Rate limit exceeded. Try again in 60 seconds.",
    "details": [
      {
        "limit": 10,
        "window": "1 minute",
        "retryAfter": 60
      }
    ]
  },
  "timestamp": "2024-01-15T10:30:00Z"
}
```

## 📚 Examples

### Complete Application Flow

#### 1. Submit Application
```bash
curl -X POST "http://localhost:5000/api/applications" \
  -H "Content-Type: application/json" \
  -d '{
    "applicantName": "John Doe",
    "applicantEmail": "john@example.com",
    "applicationType": "Loan",
    "additionalData": {
      "phoneNumber": "555-1234",
      "income": "75000"
    }
  }'
```

Response:
```json
{
  "applicationId": "123e4567-e89b-12d3-a456-426614174000",
  "status": "Submitted",
  "createdAt": "2024-01-15T10:30:00Z"
}
```

#### 2. Monitor Email Status
```bash
curl "http://localhost:5000/api/applications/emails/audit?applicationId=123e4567-e89b-12d3-a456-426614174000"
```

#### 3. Real-time Updates (JavaScript)
```javascript
