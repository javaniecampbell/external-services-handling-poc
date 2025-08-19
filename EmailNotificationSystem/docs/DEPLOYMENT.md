# Email Notification System - Deployment Guide

## 📋 Table of Contents
- [Overview](#overview)
- [Prerequisites](#prerequisites)
- [Local Development](#local-development)
- [Docker Deployment](#docker-deployment)
- [Azure Cloud Deployment](#azure-cloud-deployment)
- [Kubernetes Deployment](#kubernetes-deployment)
- [CI/CD Pipeline](#cicd-pipeline)
- [Environment Configuration](#environment-configuration)
- [Monitoring & Logging](#monitoring--logging)
- [Security Configuration](#security-configuration)
- [Troubleshooting](#troubleshooting)

## 🎯 Overview

This guide covers deploying the Email Notification System across different environments, from local development to production cloud infrastructure.

### Deployment Options
- **Local Development**: Docker Compose for development
- **Cloud Native**: Azure Services (recommended)
- **Containerized**: Kubernetes for any cloud provider
- **Hybrid**: Mix of cloud services and containers

## ✅ Prerequisites

### Development Environment
```bash
# Required tools
- Docker Desktop 4.0+
- Node.js 18+
- .NET 8 SDK
- Git
- Azure CLI (for Azure deployment)
- kubectl (for Kubernetes deployment)
```

### Cloud Requirements
```bash
# Azure resources needed
- Azure Subscription
- Resource Group
- Azure SQL Database
- Azure Service Bus Namespace
- Azure Functions App
- Azure App Service
- Azure Application Insights
- Azure Key Vault (recommended)
```

## 🔧 Local Development

### 1. Quick Start with Docker Compose
```bash
# Clone repository
git clone https://github.com/your-org/email-notification-system.git
cd email-notification-system

# Start all services
docker-compose up --build -d

# Verify deployment
curl http://localhost:5000/health
```

### 2. Manual Development Setup
```bash
# Backend services
cd src/EmailSystem.API
dotnet restore
dotnet ef database update
dotnet run

# Azure Functions
cd ../EmailSystem.Functions
func start

# Frontend
cd ../../frontend
npm install
npm start

# Admin Dashboard
cd ../admin-dashboard
npm install
npm start
```

### 3. Development Configuration
```bash
# src/EmailSystem.API/appsettings.Development.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=EmailSystemDb;Trusted_Connection=true",
    "ServiceBus": "Endpoint=sb://localhost:5672/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=dummy-key"
  },
  "SendGridApiKey": "your-development-api-key",
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore.SignalR": "Debug"
    }
  }
}
```

## 🐳 Docker Deployment

### 1. Production Docker Compose
```yaml
# docker-compose.production.yml
version: '3.8'

services:
  # API Service
  api:
    build:
      context: .
      dockerfile: src/EmailSystem.API/Dockerfile
    environment:
      ASPNETCORE_ENVIRONMENT: "Production"
      ConnectionStrings__DefaultConnection: "${SQL_CONNECTION_STRING}"
      ConnectionStrings__ServiceBus: "${SERVICE_BUS_CONNECTION}"
      SendGridApiKey: "${SENDGRID_API_KEY}"
    ports:
      - "80:80"
    depends_on:
      - redis
    restart: unless-stopped

  # Functions Service  
  functions:
    build:
      context: .
      dockerfile: src/EmailSystem.Functions/Dockerfile
    environment:
      AzureWebJobsStorage: "${STORAGE_CONNECTION}"
      ServiceBusConnection: "${SERVICE_BUS_CONNECTION}"
      DefaultConnection: "${SQL_CONNECTION_STRING}"
      SendGridApiKey: "${SENDGRID_API_KEY}"
    depends_on:
      - api
    restart: unless-stopped

  # Frontend
  frontend:
    build:
      context: .
      dockerfile: frontend/Dockerfile
      args:
        REACT_APP_API_URL: "${API_URL}"
        REACT_APP_SIGNALR_HUB_URL: "${SIGNALR_HUB_URL}"
    ports:
      - "3000:80"
    depends_on:
      - api
    restart: unless-stopped

  # Admin Dashboard
  admin:
    build:
      context: .
      dockerfile: admin-dashboard/Dockerfile
      args:
        REACT_APP_API_URL: "${API_URL}"
        REACT_APP_SIGNALR_HUB_URL: "${SIGNALR_HUB_URL}"
    ports:
      - "3001:80"
    depends_on:
      - api
    restart: unless-stopped

  # Redis for SignalR backplane
  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    restart: unless-stopped

networks:
  default:
    name: emailsystem-production
```

### 2. Environment Variables
```bash
# .env.production
SQL_CONNECTION_STRING="Server=your-sql-server;Database=EmailSystemDb;User Id=sa;Password=YourPassword123"
SERVICE_BUS_CONNECTION="Endpoint=sb://your-namespace.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=your-key"
STORAGE_CONNECTION="DefaultEndpointsProtocol=https;AccountName=yourstorageaccount;AccountKey=your-key"
SENDGRID_API_KEY="your-sendgrid-api-key"
API_URL="https://api.yourdomain.com/api"
SIGNALR_HUB_URL="https://api.yourdomain.com/emailHub"
```

### 3. Docker Deployment Commands
```bash
# Build and deploy
docker-compose -f docker-compose.yml -f docker-compose.production.yml up --build -d

# Scale services
docker-compose -f docker-compose.production.yml up --scale api=3 --scale functions=2 -d

# Health check
docker-compose ps
docker-compose logs -f api

# Update deployment
docker-compose pull
docker-compose up -d
```

## ☁️ Azure Cloud Deployment

### 1. Infrastructure as Code (ARM Template)
```json
{
  "$schema": "https://schema.management.azure.com/schemas/2019-04-01/deploymentTemplate.json#",
  "contentVersion": "1.0.0.0",
  "parameters": {
    "environmentName": {
      "type": "string",
      "defaultValue": "prod",
      "allowedValues": ["dev", "staging", "prod"]
    },
    "location": {
      "type": "string",
      "defaultValue": "[resourceGroup().location]"
    }
  },
  "variables": {
    "namePrefix": "[concat('emailsys-', parameters('environmentName'))]",
    "sqlServerName": "[concat(variables('namePrefix'), '-sql')]",
    "serviceBusName": "[concat(variables('namePrefix'), '-sb')]",
    "functionAppName": "[concat(variables('namePrefix'), '-func')]",
    "appServiceName": "[concat(variables('namePrefix'), '-api')]",
    "storageAccountName": "[concat(replace(variables('namePrefix'), '-', ''), 'storage')]"
  },
  "resources": [
    {
      "type": "Microsoft.Sql/servers",
      "apiVersion": "2021-11-01",
      "name": "[variables('sqlServerName')]",
      "location": "[parameters('location')]",
      "properties": {
        "administratorLogin": "sqladmin",
        "administratorLoginPassword": "[parameters('sqlAdminPassword')]"
      },
      "resources": [
        {
          "type": "databases",
          "apiVersion": "2021-11-01",
          "name": "EmailSystemDb",
          "location": "[parameters('location')]",
          "dependsOn": [
            "[resourceId('Microsoft.Sql/servers', variables('sqlServerName'))]"
          ],
          "sku": {
            "name": "S1",
            "tier": "Standard"
          }
        }
      ]
    },
    {
      "type": "Microsoft.ServiceBus/namespaces",
      "apiVersion": "2021-11-01",
      "name": "[variables('serviceBusName')]",
      "location": "[parameters('location')]",
      "sku": {
        "name": "Standard"
      },
      "resources": [
        {
          "type": "queues",
          "apiVersion": "2021-11-01",
          "name": "email-queue",
          "dependsOn": [
            "[resourceId('Microsoft.ServiceBus/namespaces', variables('serviceBusName'))]"
          ],
          "properties": {
            "maxSizeInMegabytes": 1024,
            "defaultMessageTimeToLive": "P14D",
            "deadLetteringOnMessageExpiration": true
          }
        }
      ]
    }
  ]
}
```

### 2. Azure CLI Deployment Script
```bash
#!/bin/bash
# deploy-azure.sh

# Configuration
RESOURCE_GROUP="rg-email-system-prod"
LOCATION="East US"
ENVIRONMENT="prod"

# Create resource group
az group create --name $RESOURCE_GROUP --location "$LOCATION"

# Deploy infrastructure
az deployment group create \
  --resource-group $RESOURCE_GROUP \
  --template-file azure-infrastructure.json \
  --parameters environmentName=$ENVIRONMENT \
  --parameters sqlAdminPassword=$SQL_ADMIN_PASSWORD

# Get connection strings
SQL_CONNECTION=$(az sql db show-connection-string \
  --client ado.net \
  --server emailsys-prod-sql \
  --name EmailSystemDb \
  --output tsv)

SERVICEBUS_CONNECTION=$(az servicebus namespace authorization-rule keys list \
  --resource-group $RESOURCE_GROUP \
  --namespace-name emailsys-prod-sb \
  --name RootManageSharedAccessKey \
  --query primaryConnectionString \
  --output tsv)

# Deploy API application
cd src/EmailSystem.API
az webapp up \
  --name emailsys-prod-api \
  --resource-group $RESOURCE_GROUP \
  --location "$LOCATION" \
  --sku B1

# Configure API app settings
az webapp config appsettings set \
  --name emailsys-prod-api \
  --resource-group $RESOURCE_GROUP \
  --settings \
    ConnectionStrings__DefaultConnection="$SQL_CONNECTION" \
    ConnectionStrings__ServiceBus="$SERVICEBUS_CONNECTION" \
    SendGridApiKey="$SENDGRID_API_KEY"

# Deploy Azure Functions
cd ../EmailSystem.Functions
func azure functionapp publish emailsys-prod-func

# Deploy frontend to static web app
cd ../../frontend
npm run build
az storage blob upload-batch \
  --destination '$web' \
  --source ./build \
  --account-name emailsysprodstatic
```

### 3. Application Settings Configuration
```bash
# API App Service Configuration
az webapp config appsettings set \
  --name emailsys-prod-api \
  --resource-group $RESOURCE_GROUP \
  --settings \
    ASPNETCORE_ENVIRONMENT="Production" \
    ConnectionStrings__DefaultConnection="$SQL_CONNECTION" \
    ConnectionStrings__ServiceBus="$SERVICEBUS_CONNECTION" \
    SendGridApiKey="@Microsoft.KeyVault(VaultName=emailsys-keyvault;SecretName=SendGridApiKey)" \
    ApplicationInsights__InstrumentationKey="$APP_INSIGHTS_KEY" \
    SignalR__Azure__ConnectionString="$SIGNALR_CONNECTION"

# Function App Configuration
az functionapp config appsettings set \
  --name emailsys-prod-func \
  --resource-group $RESOURCE_GROUP \
  --settings \
    AzureWebJobsStorage="$STORAGE_CONNECTION" \
    ServiceBusConnection="$SERVICEBUS_CONNECTION" \
    DefaultConnection="$SQL_CONNECTION" \
    SendGridApiKey="@Microsoft.KeyVault(VaultName=emailsys-keyvault;SecretName=SendGridApiKey)" \
    FUNCTIONS_WORKER_RUNTIME="dotnet-isolated"
```

### 4. Database Migration
```bash
# Run EF migrations in Azure
dotnet ef database update --connection "$SQL_CONNECTION"

# Or use Azure DevOps pipeline
- task: DotNetCoreCLI@2
  displayName: 'Update Database'
  inputs:
    command: 'custom'
    custom: 'ef'
    arguments: 'database update --connection "$(SqlConnectionString)"'
    workingDirectory: 'src/EmailSystem.API'
```

## 🚢 Kubernetes Deployment

### 1. Kubernetes Manifests
```yaml
# k8s/namespace.yaml
apiVersion: v1
kind: Namespace
metadata:
  name: email-system

---
# k8s/configmap.yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: email-system-config
  namespace: email-system
data:
  ASPNETCORE_ENVIRONMENT: "Production"
  SignalR__HubUrl: "/emailHub"

---
# k8s/secret.yaml
apiVersion: v1
kind: Secret
metadata:
  name: email-system-secrets
  namespace: email-system
type: Opaque
data:
  sql-connection: <base64-encoded-connection-string>
  servicebus-connection: <base64-encoded-connection-string>
  sendgrid-apikey: <base64-encoded-api-key>

---
# k8s/api-deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: email-api
  namespace: email-system
spec:
  replicas: 3
  selector:
    matchLabels:
      app: email-api
  template:
    metadata:
      labels:
        app: email-api
    spec:
      containers:
      - name: email-api
        image: emailsystem/api:latest
        ports:
        - containerPort: 80
        env:
        - name: ConnectionStrings__DefaultConnection
          valueFrom:
            secretKeyRef:
              name: email-system-secrets
              key: sql-connection
        - name: ConnectionStrings__ServiceBus
          valueFrom:
            secretKeyRef:
              name: email-system-secrets
              key: servicebus-connection
        - name: SendGridApiKey
          valueFrom:
            secretKeyRef:
              name: email-system-secrets
              key: sendgrid-apikey
        envFrom:
        - configMapRef:
            name: email-system-config
        resources:
          requests:
            memory: "512Mi"
            cpu: "250m"
          limits:
            memory: "1Gi"
            cpu: "500m"
        livenessProbe:
          httpGet:
            path: /health
            port: 80
          initialDelaySeconds: 30
          periodSeconds: 10
        readinessProbe:
          httpGet:
            path: /health
            port: 80
          initialDelaySeconds: 5
          periodSeconds: 5

---
# k8s/api-service.yaml
apiVersion: v1
kind: Service
metadata:
  name: email-api-service
  namespace: email-system
spec:
  selector:
    app: email-api
  ports:
    - protocol: TCP
      port: 80
      targetPort: 80
  type: LoadBalancer

---
# k8s/frontend-deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: email-frontend
  namespace: email-system
spec:
  replicas: 2
  selector:
    matchLabels:
      app: email-frontend
  template:
    metadata:
      labels:
        app: email-frontend
    spec:
      containers:
      - name: email-frontend
        image: emailsystem/frontend:latest
        ports:
        - containerPort: 80
        resources:
          requests:
            memory: "128Mi"
            cpu: "100m"
          limits:
            memory: "256Mi"
            cpu: "200m"

---
# k8s/ingress.yaml
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: email-system-ingress
  namespace: email-system
  annotations:
    kubernetes.io/ingress.class: "nginx"
    cert-manager.io/cluster-issuer: "letsencrypt-prod"
    nginx.ingress.kubernetes.io/ssl-redirect: "true"
spec:
  tls:
  - hosts:
    - app.emailsystem.com
    - admin.emailsystem.com
    - api.emailsystem.com
    secretName: email-system-tls
  rules:
  - host: app.emailsystem.com
    http:
      paths:
      - path: /
        pathType: Prefix
        backend:
          service:
            name: email-frontend-service
            port:
              number: 80
  - host: admin.emailsystem.com
    http:
      paths:
      - path: /
        pathType: Prefix
        backend:
          service:
            name: email-admin-service
            port:
              number: 80
  - host: api.emailsystem.com
    http:
      paths:
      - path: /
        pathType: Prefix
        backend:
          service:
            name: email-api-service
            port:
              number: 80
```

### 2. Kubernetes Deployment Commands
```bash
# Deploy to cluster
kubectl apply -f k8s/

# Check deployment status
kubectl get pods -n email-system
kubectl get services -n email-system
kubectl get ingress -n email-system

# Scale deployment
kubectl scale deployment email-api --replicas=5 -n email-system

# Rolling update
kubectl set image deployment/email-api email-api=emailsystem/api:v1.1.0 -n email-system

# Monitor rollout
kubectl rollout status deployment/email-api -n email-system

# Rollback if needed
kubectl rollout undo deployment/email-api -n email-system
```

### 3. Helm Chart (Alternative)
```yaml
# helm/values.yaml
replicaCount: 3
image:
  repository: emailsystem/api
  tag: "latest"
  pullPolicy: IfNotPresent

service:
  type: ClusterIP
  port: 80

ingress:
  enabled: true
  annotations:
    kubernetes.io/ingress.class: nginx
    cert-manager.io/cluster-issuer: letsencrypt-prod
  hosts:
    - host: api.emailsystem.com
      paths:
        - path: /
          pathType: Prefix
  tls:
    - secretName: email-system-tls
      hosts:
        - api.emailsystem.com

resources:
  limits:
    cpu: 500m
    memory: 1Gi
  requests:
    cpu: 250m
    memory: 512Mi

autoscaling:
  enabled: true
  minReplicas: 3
  maxReplicas: 10
  targetCPUUtilizationPercentage: 80
```

```bash
# Deploy with Helm
helm install email-system ./helm -n email-system --create-namespace

# Upgrade
helm upgrade email-system ./helm -n email-system

# Rollback
helm rollback email-system 1 -n email-system
```

## 🔄 CI/CD Pipeline

### 1. GitHub Actions Workflow
```yaml
# .github/workflows/deploy.yml
name: Deploy Email System

on:
  push:
    branches: [main]
  pull_request:
    branches: [main]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v3
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: 8.0.x
    - name: Restore dependencies
      run: dotnet restore
    - name: Build
      run: dotnet build --no-restore
    - name: Test
      run: dotnet test --no-build --verbosity normal

  build-and-deploy:
    needs: test
    runs-on: ubuntu-latest
    if: github.ref == 'refs/heads/main'
    
    steps:
    - uses: actions/checkout@v3
    
    - name: Login to Azure Container Registry
      uses: azure/docker-login@v1
      with:
        login-server: emailsystem.azurecr.io
        username: ${{ secrets.ACR_USERNAME }}
        password: ${{ secrets.ACR_PASSWORD }}
    
    - name: Build and push API image
      run: |
        docker build -t emailsystem.azurecr.io/api:${{ github.sha }} -f src/EmailSystem.API/Dockerfile .
        docker push emailsystem.azurecr.io/api:${{ github.sha }}
    
    - name: Build and push Functions image
      run: |
        docker build -t emailsystem.azurecr.io/functions:${{ github.sha }} -f src/EmailSystem.Functions/Dockerfile .
        docker push emailsystem.azurecr.io/functions:${{ github.sha }}
    
    - name: Deploy to Azure
      uses: azure/webapps-deploy@v2
      with:
        app-name: emailsys-prod-api
        slot-name: production
        images: emailsystem.azurecr.io/api:${{ github.sha }}
```

### 2. Azure DevOps Pipeline
```yaml
# azure-pipelines.yml
trigger:
- main

pool:
  vmImage: ubuntu-latest

variables:
  buildConfiguration: 'Release'

stages:
- stage: Build
  jobs:
  - job: Build
    steps:
    - task: DotNetCoreCLI@2
      displayName: Restore
      inputs:
        command: restore
        projects: '**/*.csproj'

    - task: DotNetCoreCLI@2
      displayName: Build
      inputs:
        command: build
        projects: '**/*.csproj'
        arguments: '--configuration $(buildConfiguration)'

    - task: DotNetCoreCLI@2
      displayName: Test
      inputs:
        command: test
        projects: '**/*Tests/*.csproj'
        arguments: '--configuration $(buildConfiguration) --collect "XPlat Code Coverage"'

    - task: Docker@2
      displayName: Build and push API image
      inputs:
        containerRegistry: 'EmailSystemACR'
        repository: 'emailsystem/api'
        command: 'buildAndPush'
        Dockerfile: 'src/EmailSystem.API/Dockerfile'
        tags: |
          $(Build.BuildId)
          latest

- stage: Deploy
  dependsOn: Build
  condition: and(succeeded(), eq(variables['Build.SourceBranch'], 'refs/heads/main'))
  jobs:
  - deployment: DeployToDev
    environment: 'email-system-dev'
    strategy:
      runOnce:
        deploy:
          steps:
          - task: AzureWebApp@1
            displayName: 'Deploy API to Azure Web App'
            inputs:
              azureSubscription: 'Azure-ServiceConnection'
              appType: 'webAppContainer'
              appName: 'emailsys-dev-api'
              imageName: 'emailsystem.azurecr.io/api:$(Build.BuildId)'
```

## ⚙️ Environment Configuration

### 1. Environment-Specific Settings
```bash
# Development
ASPNETCORE_ENVIRONMENT=Development
DATABASE_POOL_SIZE=10
SIGNALR_SCALE_OUT=false
RATE_LIMITING_ENABLED=false

# Staging  
ASPNETCORE_ENVIRONMENT=Staging
DATABASE_POOL_SIZE=20
SIGNALR_SCALE_OUT=true
RATE_LIMITING_ENABLED=true

# Production
ASPNETCORE_ENVIRONMENT=Production
DATABASE_POOL_SIZE=50
SIGNALR_SCALE_OUT=true
RATE_LIMITING_ENABLED=true
```

### 2. Configuration Management
```csharp
