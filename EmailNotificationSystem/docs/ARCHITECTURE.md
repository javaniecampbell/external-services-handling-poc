# Email Notification System - Architecture Guide

## 📋 Table of Contents
- [System Overview](#system-overview)
- [Architecture Patterns](#architecture-patterns)
- [Component Diagram](#component-diagram)
- [Data Flow](#data-flow)
- [Technology Stack](#technology-stack)
- [Security Architecture](#security-architecture)
- [Scalability Considerations](#scalability-considerations)
- [Integration Points](#integration-points)

## 🏗️ System Overview

The Email Notification System is a microservices-based architecture designed for high-throughput, reliable email processing with real-time monitoring capabilities. The system follows Domain-Driven Design (DDD) principles and implements several enterprise patterns.

### Core Principles
- **Reliability**: Outbox pattern ensures no lost messages
- **Scalability**: Horizontal scaling with Azure Functions
- **Observability**: Complete audit trail and real-time monitoring
- **Maintainability**: Clean architecture with clear separation of concerns

## 🎯 Architecture Patterns

### 1. Microservices Architecture
```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Frontend      │    │   Admin         │    │   API Gateway   │
│   Application   │    │   Dashboard     │    │   (Future)      │
└─────────────────┘    └─────────────────┘    └─────────────────┘
         │                       │                       │
         └───────────────────────┼───────────────────────┘
                                 │
┌─────────────────────────────────────────────────────────────────┐
│                        Core API Service                        │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐            │
│  │Controllers  │  │  Services   │  │   SignalR   │            │
│  │             │  │             │  │     Hub     │            │
│  └─────────────┘  └─────────────┘  └─────────────┘            │
└─────────────────────────────────────────────────────────────────┘
                                 │
         ┌───────────────────────┼───────────────────────┐
         │                       │                       │
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Database      │    │  Message Queue  │    │  Azure Functions│
│   (SQL Server)  │    │ (Service Bus)   │    │  (Email Proc.)  │
└─────────────────┘    └─────────────────┘    └─────────────────┘
                                                       │
                                              ┌─────────────────┐
                                              │   SendGrid      │
                                              │   Email Service │
                                              └─────────────────┘
```

### 2. Event-Driven Architecture
The system uses event-driven patterns for loose coupling:

```
Application Created → Email Event → Queue → Function → Email Sent → Status Update
       │                                                                  │
       └── Outbox Entry → Background Service → Service Bus ──────────────┘
```

### 3. CQRS (Command Query Responsibility Segregation)
- **Commands**: Application submission, email retry operations
- **Queries**: Dashboard statistics, audit log retrieval, health checks

### 4. Outbox Pattern
Ensures transactional consistency between database writes and message publishing:

```sql
BEGIN TRANSACTION
  INSERT INTO Applications (...)
  INSERT INTO Emails (...)
  INSERT INTO EmailOutbox (...)  -- Reliable message delivery
COMMIT TRANSACTION
```

## 🔗 Component Diagram

### Core Components

#### 1. Frontend Layer
```
┌─────────────────────────────────────────────────────────────┐
│                    Frontend Layer                          │
├─────────────────────────────────────────────────────────────┤
│  Customer Application (React)                              │
│  ├── Application Form                                      │
│  ├── Real-time Status Updates                             │
│  └── SignalR Client                                       │
├─────────────────────────────────────────────────────────────┤
│  Admin Dashboard (React)                                   │
│  ├── Email Statistics Dashboard                           │
│  ├── Audit Log Viewer                                     │
│  ├── System Health Monitor                                │
│  └── SignalR Client                                       │
└─────────────────────────────────────────────────────────────┘
```

#### 2. API Layer
```
┌─────────────────────────────────────────────────────────────┐
│                      API Layer                             │
├─────────────────────────────────────────────────────────────┤
│  Controllers                                               │
│  ├── ApplicationsController                               │
│  ├── AdminController                                      │
│  ├── HealthController                                     │
│  └── MonitoringController                                 │
├─────────────────────────────────────────────────────────────┤
│  Services                                                  │
│  ├── ApplicationService                                   │
│  ├── EventPublisherService                               │
│  ├── SignalRNotificationService                          │
│  └── OutboxProcessorService (Background)                  │
├─────────────────────────────────────────────────────────────┤
│  SignalR Hub                                              │
│  └── EmailNotificationHub                                 │
└─────────────────────────────────────────────────────────────┘
```

#### 3. Processing Layer
```
┌─────────────────────────────────────────────────────────────┐
│                   Processing Layer                         │
├─────────────────────────────────────────────────────────────┤
│  Azure Durable Functions                                   │
│  ├── EmailProcessor (Orchestrator)                        │
│  ├── EmailTrigger (Service Bus Trigger)                   │
│  ├── SendEmail (Activity)                                 │
│  ├── UpdateEmailStatus (Activity)                         │
│  └── SignalR Client Service                               │
├─────────────────────────────────────────────────────────────┤
│  Email Services                                           │
│  ├── SendGridEmailSender                                  │
│  ├── Template Engine                                      │
│  └── Delivery Tracking                                    │
└─────────────────────────────────────────────────────────────┘
```

#### 4. Data Layer
```
┌─────────────────────────────────────────────────────────────┐
│                     Data Layer                             │
├─────────────────────────────────────────────────────────────┤
│  Entity Framework Core                                     │
│  ├── EmailDbContext                                       │
│  ├── Repository Pattern (implicit)                        │
│  └── Unit of Work Pattern                                 │
├─────────────────────────────────────────────────────────────┤
│  Domain Models                                            │
│  ├── Application                                          │
│  ├── Email                                               │
│  ├── EmailAuditLog                                       │
│  └── EmailOutbox                                         │
├─────────────────────────────────────────────────────────────┤
│  Database                                                 │
│  └── SQL Server                                          │
└─────────────────────────────────────────────────────────────┘
```

## 🌊 Data Flow

### 1. Application Submission Flow
```mermaid
sequenceDiagram
    participant C as Customer
    participant F as Frontend
    participant A as API
    participant D as Database
    participant O as Outbox
    participant B as Background Service
    participant Q as Service Bus
    participant AF as Azure Functions
    participant S as SendGrid
    participant R as SignalR

    C->>F: Submit Application
    F->>A: POST /api/applications
    A->>D: Create Application & Email
    A->>O: Create Outbox Entry
    A->>R: Notify Application Created
    A-->>F: 202 Accepted
    F-->>C: Success Message

    loop Background Processing
        B->>O: Poll Outbox
        B->>Q: Publish Email Event
        B->>D: Mark Processed
        B->>R: Notify Email Created
    end

    Q->>AF: Trigger Email Processing
    AF->>D: Update Status (Processing)
    AF->>R: Notify Status Change
    AF->>S: Send Email
    S-->>AF: Delivery Result
    AF->>D: Update Final Status
    AF->>R: Notify Completion
    R-->>F: Real-time Update
    F-->>C: Status Notification
```

### 2. Real-time Notification Flow
```
Event Occurs → SignalR Service → Hub → Client Groups → UI Update
     │
     ├── Admin Group: System-wide notifications
     └── Application Group: Customer-specific updates
```

### 3. Email Processing States
```
Initiated → Created → Processing → [Completed | Failed]
    │         │          │              │
    │         │          │              └── Retry Logic
    │         │          └── SendGrid API Call
    │         └── Service Bus Message
    └── Database Transaction
```

## 💻 Technology Stack

### Backend Technologies
| Component | Technology | Version | Purpose |
|-----------|------------|---------|---------|
| **API Framework** | ASP.NET Core | 8.0 | REST API, SignalR Hub |
| **Functions Runtime** | Azure Functions | v4 | Serverless email processing |
| **Database** | SQL Server | 2022 | Data persistence |
| **ORM** | Entity Framework Core | 8.0 | Data access layer |
| **Message Queue** | Azure Service Bus | Latest | Async messaging |
| **Email Service** | SendGrid | v9.29.3 | Email delivery |
| **Real-time** | SignalR | 8.0 | WebSocket communication |
| **Logging** | Serilog | 8.0 | Structured logging |

### Frontend Technologies
| Component | Technology | Version | Purpose |
|-----------|------------|---------|---------|
| **Framework** | React | 18.2 | UI framework |
| **Language** | TypeScript | 5.0 | Type safety |
| **Styling** | Tailwind CSS | 3.3 | Utility-first CSS |
| **Charts** | Recharts | 2.8 | Data visualization |
| **HTTP Client** | Axios | 1.6 | API communication |
| **Real-time** | SignalR Client | 8.0 | WebSocket client |
| **Forms** | React Hook Form | 7.47 | Form validation |

### Infrastructure
| Component | Technology | Purpose |
|-----------|------------|---------|
| **Containerization** | Docker | Application packaging |
| **Orchestration** | Docker Compose | Local development |
| **Cloud Platform** | Azure | Production hosting |
| **Monitoring** | Application Insights | Observability |

## 🔒 Security Architecture

### 1. Authentication & Authorization
```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Frontend      │    │   API Gateway   │    │   Backend API   │
│                 │    │   (Future)      │    │                 │
│ - JWT Tokens    │───▶│ - Auth Validation│───▶│ - Role-based    │
│ - Session Mgmt  │    │ - Rate Limiting │    │   Authorization │
│ - HTTPS Only    │    │ - CORS Policy   │    │ - Input Valid.  │
└─────────────────┘    └─────────────────┘    └─────────────────┘
```

### 2. Data Protection
- **Encryption at Rest**: SQL Server TDE (Transparent Data Encryption)
- **Encryption in Transit**: HTTPS/TLS 1.2+ for all communications
- **Secrets Management**: Azure Key Vault for production
- **Input Validation**: All endpoints validate and sanitize input

### 3. Network Security
```
Internet ──HTTPS──► Load Balancer ──► API Service
                                         │
                                    Private Network
                                         │
                              ┌─────────┼─────────┐
                              │         │         │
                          Database  Service Bus  Functions
```

### 4. Security Headers
```csharp
app.UseSecurityHeaders(options =>
{
    options.AddFrameOptionsDeny()
           .AddXssProtectionBlock()
           .AddContentTypeOptionsNoSniff()
           .AddReferrerPolicyStrictOrigin()
           .AddCspDefaultSrc("'self'");
});
```

## ⚡ Scalability Considerations

### 1. Horizontal Scaling
```
Load Balancer
    │
    ├── API Instance 1 ──┐
    ├── API Instance 2 ──┼── Shared Database
    └── API Instance N ──┘
```

### 2. Database Scaling
- **Read Replicas**: For dashboard queries and reporting
- **Connection Pooling**: Efficient database connection management
- **Indexing Strategy**: Optimized for query patterns

### 3. Message Processing
```
Service Bus Topic
    │
    ├── Subscription 1 ──► Function App 1
    ├── Subscription 2 ──► Function App 2
    └── Subscription N ──► Function App N
```

### 4. SignalR Scaling
```
┌─────────────┐    ┌─────────────┐    ┌─────────────┐
│  API Node 1 │    │  API Node 2 │    │  API Node N │
└─────────────┘    └─────────────┘    └─────────────┘
       │                   │                   │
       └───────────────────┼───────────────────┘
                           │
                  ┌─────────────────┐
                  │  Redis Backplane│
                  │  (Production)   │
                  └─────────────────┘
```

### 5. Performance Targets
| Metric | Target | Measurement |
|--------|--------|-------------|
| **API Response Time** | < 200ms | 95th percentile |
| **Email Processing** | < 30s | End-to-end |
| **SignalR Latency** | < 100ms | Real-time updates |
| **Throughput** | 1000 emails/min | Peak load |
| **Availability** | 99.9% | Monthly uptime |

## 🔗 Integration Points

### 1. External Services
```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   SendGrid      │    │   Application   │    │   Future        │
│   Email API     │◄───┤   Insights      │◄───┤   Integrations  │
│                 │    │   Monitoring    │    │                 │
└─────────────────┘    └─────────────────┘    └─────────────────┘
```

### 2. Future Extensibility
- **Webhook Support**: Incoming email status notifications
- **Multiple Email Providers**: Failover and load distribution
- **CRM Integration**: Customer data synchronization
- **Analytics Platform**: Business intelligence integration

### 3. API Versioning Strategy
```
/api/v1/applications  ← Current version
/api/v2/applications  ← Future version with breaking changes
```

### 4. Event Schema Evolution
```json
{
  "version": "1.0",
  "eventType": "EmailStatusChanged",
  "data": {
    "emailId": "guid",
    "status": "enum",
    "timestamp": "iso8601"
  }
}
```

## 📊 Monitoring & Observability

### 1. Application Metrics
- Email processing rates and success rates
- API response times and error rates
- SignalR connection counts and message rates
- Database performance metrics

### 2. Business Metrics
- Application submission rates
- Email delivery success rates by template
- Customer engagement metrics
- System usage patterns

### 3. Alerting Strategy
```
Critical: System Down, Database Unreachable
Warning: High Error Rate, Slow Response Times
Info: High Volume, Resource Usage
```

This architecture provides a solid foundation for a scalable, reliable email notification system that can grow with business needs while maintaining high performance and availability standards.
