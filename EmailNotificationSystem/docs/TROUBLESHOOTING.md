# Email Notification System - Troubleshooting Guide

## 📋 Table of Contents
- [Overview](#overview)
- [Common Issues](#common-issues)
- [System Health Diagnostics](#system-health-diagnostics)
- [Database Issues](#database-issues)
- [SignalR Connection Problems](#signalr-connection-problems)
- [Email Delivery Issues](#email-delivery-issues)
- [Performance Issues](#performance-issues)
- [Azure Functions Problems](#azure-functions-problems)
- [Docker & Deployment Issues](#docker--deployment-issues)
- [Monitoring & Logging](#monitoring--logging)
- [Emergency Procedures](#emergency-procedures)

## 🎯 Overview

This troubleshooting guide provides systematic approaches to diagnosing and resolving common issues in the Email Notification System. Follow the diagnostic steps in order and use the provided commands and code examples.

### Quick Diagnostic Checklist
- [ ] Check system health endpoints
- [ ] Verify all services are running
- [ ] Review recent logs for errors
- [ ] Test database connectivity
- [ ] Validate external service connections
- [ ] Check SignalR hub status

## 🚨 Common Issues

### 1. "Application submitted but no email sent"

**Symptoms:**
- Application appears in database with "Submitted" status
- Email record stuck in "Initiated" status
- No audit log entries beyond initial creation

**Diagnostic Steps:**
```bash
# Check API health
curl http://localhost:5000/health

# Check outbox processor status
docker logs emailsystem-api | grep "OutboxProcessorService"

# Check service bus connectivity
curl http://localhost:5000/api/monitoring/signalr/status
```

**Common Causes & Solutions:**

#### Cause: Outbox Processor Not Running
```bash
# Check if background service is registered
docker exec emailsystem-api dotnet --list-runtimes

# Restart API service
docker restart emailsystem-api

# Monitor background service logs
docker logs -f emailsystem-api | grep "Outbox"
```

#### Cause: Service Bus Connection Issues
```bash
# Test service bus connection
az servicebus queue show --resource-group myRG --namespace-name myNamespace --name email-queue

# Update connection string
kubectl set env deployment/email-api SERVICE_BUS_CONNECTION="your-connection-string"
```

#### Cause: Database Lock Issues
```sql
-- Check for blocking processes
SELECT 
    blocking_session_id,
    wait_duration_ms,
    wait_type,
    resource_description
FROM sys.dm_exec_requests 
WHERE blocking_session_id != 0;

-- Check outbox table locks
SELECT * FROM sys.dm_tran_locks 
WHERE resource_associated_entity_id = OBJECT_ID('EmailOutboxes');
```

### 2. "SignalR connections failing"

**Symptoms:**
- Frontend shows "Disconnected" status
- Real-time updates not working
- Console errors about WebSocket failures

**Diagnostic Steps:**
```javascript
