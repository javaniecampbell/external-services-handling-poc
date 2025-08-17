I'll create a sequence flow diagram for your email notification system based on the scenario and acceptance criteria you've provided. This will show the complete flow from frontend submission through to email delivery.Now let me provide a detailed breakdown of this sequence flow and how it aligns with your acceptance criteria:

## Key Components & Flow Explanation

### **1. Application Submission Phase**
- Frontend submits application to shared API
- API creates application record in database
- Email record is created with status `INITIATED`
- Audit log entry is created to track the email lifecycle

### **2. Outbox Pattern Implementation**
- Email events are stored in the outbox table (fulfilling the outbox pattern requirement)
- This ensures reliable message delivery even if the service bus is temporarily unavailable
- Background service polls the outbox table and publishes events to the service bus

### **3. Event Publishing & Queue Management**
- `IEventPublisher` abstraction handles publishing messages
- Messages are sent to Azure Service Bus queue
- Durable Functions are triggered by queue messages

### **4. Email Processing**
- Azure Durable Functions process the email requests
- `IEmailSender` abstraction is used to send emails via third-party service
- Email status is tracked through multiple states: `INITIATED` → `CREATED` → `PROCESSING` → `COMPLETED`/`FAILED`

### **5. Audit & Monitoring**
- Complete audit trail is maintained in the `email_audit_log` table
- Admin dashboard can monitor email status and audit trails
- Failed emails are properly logged with error details

## Database Schema Alignment

**Tables Created (per Definition of Done):**
- `emails` - stores email data (id, templateId, templateVersion, subject, tokensJson, recipients, status)
- `email_audit_log` - tracks email through different stages
- `email_outbox` - implements outbox pattern for reliable messaging

## Architecture Benefits

1. **Reliability**: Outbox pattern ensures no lost messages
2. **Observability**: Complete audit trail for troubleshooting
3. **Scalability**: Asynchronous processing via service bus
4. **Testability**: Clear abstractions for unit and functional testing
5. **Monitoring**: Admin dashboard integration for operational visibility

This design supports both the immediate email sending requirement and the banking core integration you mentioned, as the `IEmailSender` abstraction can be implemented for different providers.