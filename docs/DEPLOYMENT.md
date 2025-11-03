# 🚀 Deployment Guide

Production deployment guide for EchoSense platform.

---

## ⚠️ Pre-Deployment Checklist

Before deploying to production:

- [ ] **Security Audit Complete**
  - [ ] No hardcoded secrets in code
  - [ ] `.gitignore` excludes all sensitive files
  - [ ] Environment variables configured
  - [ ] HTTPS/TLS certificates obtained
  - [ ] JWT secret is cryptographically secure (min 32 chars)

- [ ] **Database Ready**
  - [ ] PostgreSQL instance provisioned
  - [ ] Migrations tested on production-like data
  - [ ] Backup strategy defined
  - [ ] Connection string secured

- [ ] **ML Service Configured**
  - [ ] Production ML model trained (or demo mode accepted)
  - [ ] Python dependencies frozen (`requirements.txt`)
  - [ ] Health checks working

- [ ] **API Configuration**
  - [ ] OpenAI API key with billing limits set
  - [ ] CORS origins configured (only your domains)
  - [ ] Rate limiting tuned for expected load
  - [ ] Logging configured (Application Insights, etc.)

- [ ] **Testing**
  - [ ] Unit tests passing (80%+ coverage)
  - [ ] Integration tests passing
  - [ ] Load testing completed (expected user count)
  - [ ] Security scanning (OWASP ZAP, etc.)

---

## 🏗️ Architecture Overview

### **Development (Current)**
```
Local Machine:
├── Blazor Server (localhost:5002)
├── API (localhost:5000/5001)
├── ML Service (localhost:8000)
└── SQLite (echosense.db)
```

### **Production (Recommended)**
```
Cloud Infrastructure:
├── Web Server (Blazor + API)
│   ├── Load Balancer
│   ├── Auto-scaling (2-10 instances)
│   └── HTTPS/TLS
├── ML Service (Containerized)
│   ├── Docker/Kubernetes
│   └── Auto-scaling (1-5 instances)
├── PostgreSQL (Managed)
│   ├── High availability
│   ├── Automated backups
│   └── Replication
└── File Storage (S3/Azure Blob)
    └── Audio files (encrypted)
```

---

## ☁️ Deployment Options

### **Option 1: Azure (Recommended for EU/GDPR)**

#### **Why Azure?**
- ✅ EU data centers (GDPR compliant)
- ✅ Managed PostgreSQL (99.99% SLA)
- ✅ Application Insights (monitoring)
- ✅ Azure Blob Storage (cheap, scalable)
- ✅ Easy .NET integration

#### **Architecture**
```
Azure Services:
├── App Service (Blazor + API)          ~€50/month
├── Container Instances (ML Service)    ~€30/month
├── PostgreSQL Flexible Server          ~€40/month
├── Blob Storage                        ~€5/month
├── Application Insights                ~€10/month
└── Key Vault (secrets)                 ~€2/month
                                        ----------
Total: ~€137/month (est. 1000 users)
```

#### **Step-by-Step Azure Deployment**

##### **1. Provision Azure Resources**

```bash
# Login to Azure
az login

# Create resource group
az group create \
  --name echosense-prod \
  --location germanywestcentral

# Create PostgreSQL database
az postgres flexible-server create \
  --resource-group echosense-prod \
  --name echosense-db \
  --location germanywestcentral \
  --admin-user echoadmin \
  --admin-password 'YourSecurePassword123!' \
  --sku-name Standard_B1ms \
  --tier Burstable \
  --storage-size 32

# Create database
az postgres flexible-server db create \
  --resource-group echosense-prod \
  --server-name echosense-db \
  --database-name echosense

# Create storage account
az storage account create \
  --name echosensestorage \
  --resource-group echosense-prod \
  --location germanywestcentral \
  --sku Standard_LRS

# Create blob container
az storage container create \
  --name audio-files \
  --account-name echosensestorage \
  --public-access off

# Create Key Vault
az keyvault create \
  --name echosense-kv \
  --resource-group echosense-prod \
  --location germanywestcentral

# Store secrets
az keyvault secret set \
  --vault-name echosense-kv \
  --name OpenAI-ApiKey \
  --value "your-openai-key"

az keyvault secret set \
  --vault-name echosense-kv \
  --name JWT-Secret \
  --value "your-jwt-secret-min-32-chars"
```

##### **2. Deploy API + Blazor to App Service**

```bash
# Create App Service Plan
az appservice plan create \
  --name echosense-plan \
  --resource-group echosense-prod \
  --location germanywestcentral \
  --sku B1 \
  --is-linux

# Create Web App for API
az webapp create \
  --name echosense-api \
  --resource-group echosense-prod \
  --plan echosense-plan \
  --runtime "DOTNET|9.0"

# Create Web App for Blazor
az webapp create \
  --name echosense-web \
  --resource-group echosense-prod \
  --plan echosense-plan \
  --runtime "DOTNET|9.0"

# Configure environment variables
az webapp config appsettings set \
  --name echosense-api \
  --resource-group echosense-prod \
  --settings \
    ConnectionStrings__DefaultConnection="Host=echosense-db.postgres.database.azure.com;Database=echosense;Username=echoadmin;Password=YourSecurePassword123!" \
    OpenAI__ApiKey="@Microsoft.KeyVault(SecretUri=https://echosense-kv.vault.azure.net/secrets/OpenAI-ApiKey/)" \
    JwtSettings__Secret="@Microsoft.KeyVault(SecretUri=https://echosense-kv.vault.azure.net/secrets/JWT-Secret/)"

# Deploy API
cd src/EchoSense.Api
dotnet publish -c Release -o ./publish
az webapp deploy \
  --resource-group echosense-prod \
  --name echosense-api \
  --src-path ./publish.zip

# Deploy Blazor
cd ../EchoSense.BlazorApp
dotnet publish -c Release -o ./publish
az webapp deploy \
  --resource-group echosense-prod \
  --name echosense-web \
  --src-path ./publish.zip
```

##### **3. Deploy ML Service to Container Instances**

```bash
# Build Docker image
cd ../../ml-service
docker build -t echosense-ml:latest .

# Push to Azure Container Registry
az acr create \
  --resource-group echosense-prod \
  --name echosenseacr \
  --sku Basic

az acr login --name echosenseacr

docker tag echosense-ml:latest echosenseacr.azurecr.io/echosense-ml:latest
docker push echosenseacr.azurecr.io/echosense-ml:latest

# Deploy to Container Instances
az container create \
  --resource-group echosense-prod \
  --name echosense-ml \
  --image echosenseacr.azurecr.io/echosense-ml:latest \
  --cpu 1 \
  --memory 2 \
  --registry-login-server echosenseacr.azurecr.io \
  --registry-username echosenseacr \
  --registry-password $(az acr credential show --name echosenseacr --query "passwords[0].value" -o tsv) \
  --ports 8000 \
  --dns-name-label echosense-ml \
  --environment-variables MODE=demo
```

##### **4. Configure HTTPS & Custom Domain**

```bash
# Enable HTTPS
az webapp update \
  --name echosense-api \
  --resource-group echosense-prod \
  --https-only true

az webapp update \
  --name echosense-web \
  --resource-group echosense-prod \
  --https-only true

# Add custom domain (requires DNS configuration)
az webapp config hostname add \
  --webapp-name echosense-web \
  --resource-group echosense-prod \
  --hostname www.echosense.de

# Enable managed certificate
az webapp config ssl bind \
  --name echosense-web \
  --resource-group echosense-prod \
  --certificate-thumbprint auto \
  --ssl-type SNI
```

##### **5. Setup Monitoring**

```bash
# Create Application Insights
az monitor app-insights component create \
  --app echosense-insights \
  --location germanywestcentral \
  --resource-group echosense-prod

# Get instrumentation key
INSTRUMENTATION_KEY=$(az monitor app-insights component show \
  --app echosense-insights \
  --resource-group echosense-prod \
  --query instrumentationKey -o tsv)

# Configure in App Service
az webapp config appsettings set \
  --name echosense-api \
  --resource-group echosense-prod \
  --settings APPINSIGHTS_INSTRUMENTATIONKEY=$INSTRUMENTATION_KEY
```

---

### **Option 2: AWS**

#### **Architecture**
```
AWS Services:
├── Elastic Beanstalk (API + Blazor)    ~$50/month
├── ECS Fargate (ML Service)            ~$30/month
├── RDS PostgreSQL                      ~$40/month
├── S3 (audio files)                    ~$5/month
├── CloudWatch                          ~$10/month
└── Secrets Manager                     ~$2/month
                                        ----------
Total: ~$137/month
```

#### **Step-by-Step AWS Deployment**

##### **1. Setup Infrastructure**

```bash
# Install AWS CLI
aws configure

# Create S3 bucket for audio files
aws s3 mb s3://echosense-audio-files --region eu-central-1

# Create RDS PostgreSQL
aws rds create-db-instance \
  --db-instance-identifier echosense-db \
  --db-instance-class db.t3.micro \
  --engine postgres \
  --master-username echoadmin \
  --master-user-password YourSecurePassword123! \
  --allocated-storage 20 \
  --region eu-central-1

# Store secrets
aws secretsmanager create-secret \
  --name echosense/openai-key \
  --secret-string "your-openai-key" \
  --region eu-central-1

aws secretsmanager create-secret \
  --name echosense/jwt-secret \
  --secret-string "your-jwt-secret" \
  --region eu-central-1
```

##### **2. Deploy API to Elastic Beanstalk**

```bash
# Install EB CLI
pip install awsebcli

# Initialize Elastic Beanstalk
cd src/EchoSense.Api
eb init echosense-api --platform "dotnet-core-9.0" --region eu-central-1

# Create environment
eb create echosense-api-prod

# Deploy
dotnet publish -c Release
eb deploy

# Set environment variables
eb setenv \
  ConnectionStrings__DefaultConnection="Host=echosense-db..rds.amazonaws.com;Database=echosense;Username=echoadmin;Password=YourSecurePassword123!" \
  OpenAI__ApiKey="$(aws secretsmanager get-secret-value --secret-id echosense/openai-key --query SecretString --output text)" \
  JwtSettings__Secret="$(aws secretsmanager get-secret-value --secret-id echosense/jwt-secret --query SecretString --output text)"
```

##### **3. Deploy ML Service to ECS Fargate**

```bash
# Create ECR repository
aws ecr create-repository \
  --repository-name echosense-ml \
  --region eu-central-1

# Build and push Docker image
aws ecr get-login-password --region eu-central-1 | docker login --username AWS --password-stdin YOUR_ACCOUNT_ID.dkr.ecr.eu-central-1.amazonaws.com

cd ../../ml-service
docker build -t echosense-ml .
docker tag echosense-ml:latest YOUR_ACCOUNT_ID.dkr.ecr.eu-central-1.amazonaws.com/echosense-ml:latest
docker push YOUR_ACCOUNT_ID.dkr.ecr.eu-central-1.amazonaws.com/echosense-ml:latest

# Create ECS task definition (see aws-ecs-task.json)
aws ecs register-task-definition --cli-input-json file://aws-ecs-task.json

# Create ECS service
aws ecs create-service \
  --cluster echosense-cluster \
  --service-name echosense-ml \
  --task-definition echosense-ml \
  --desired-count 1 \
  --launch-type FARGATE
```

---

### **Option 3: Self-Hosted (VPS/Dedicated Server)**

#### **When to Choose Self-Hosting**
- ✅ Budget constraints (as low as €10/month)
- ✅ Full control over infrastructure
- ✅ No vendor lock-in
- ❌ More maintenance work
- ❌ You handle security, backups, monitoring

#### **Recommended Providers**
- **Hetzner** (Germany): €5-20/month, GDPR-compliant
- **DigitalOcean**: $12-50/month
- **Linode**: $12-50/month

#### **Setup on Ubuntu 22.04**

```bash
# 1. Initial server setup
ssh root@your-server-ip

apt update && apt upgrade -y

# Create user
adduser echosense
usermod -aG sudo echosense
su - echosense

# 2. Install .NET 9
wget https://dot.net/v1/dotnet-install.sh -O dotnet-install.sh
chmod +x dotnet-install.sh
./dotnet-install.sh --channel 9.0
echo 'export DOTNET_ROOT=$HOME/.dotnet' >> ~/.bashrc
echo 'export PATH=$PATH:$DOTNET_ROOT:$DOTNET_ROOT/tools' >> ~/.bashrc
source ~/.bashrc

# 3. Install Python 3.13
sudo add-apt-repository ppa:deadsnakes/ppa
sudo apt install python3.13 python3.13-venv python3.13-dev

# 4. Install PostgreSQL
sudo apt install postgresql postgresql-contrib
sudo -u postgres createuser echosense
sudo -u postgres createdb echosense
sudo -u postgres psql -c "ALTER USER echosense WITH PASSWORD 'YourPassword';"

# 5. Install Nginx
sudo apt install nginx

# 6. Clone and setup project
git clone https://github.com/yourusername/echosense.git
cd echosense

# Copy configuration
cp appsettings.example.json src/EchoSense.Api/appsettings.Production.json
# Edit with your secrets
nano src/EchoSense.Api/appsettings.Production.json

# Setup Python ML service
cd ml-service
python3.13 -m venv venv
source venv/bin/activate
pip install -r requirements.txt

# Build .NET projects
cd ../src/EchoSense.Api
dotnet publish -c Release -o /var/www/echosense-api

cd ../EchoSense.BlazorApp
dotnet publish -c Release -o /var/www/echosense-web

# 7. Create systemd services
sudo nano /etc/systemd/system/echosense-api.service
```

**echosense-api.service:**
```ini
[Unit]
Description=EchoSense API
After=network.target

[Service]
WorkingDirectory=/var/www/echosense-api
ExecStart=/home/echosense/.dotnet/dotnet /var/www/echosense-api/EchoSense.Api.dll
Restart=always
RestartSec=10
User=echosense
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://localhost:5000

[Install]
WantedBy=multi-user.target
```

```bash
# Create ML service
sudo nano /etc/systemd/system/echosense-ml.service
```

**echosense-ml.service:**
```ini
[Unit]
Description=EchoSense ML Service
After=network.target

[Service]
WorkingDirectory=/home/echosense/echosense/ml-service
ExecStart=/home/echosense/echosense/ml-service/venv/bin/python -m uvicorn main_demo:app --host 0.0.0.0 --port 8000
Restart=always
RestartSec=10
User=echosense

[Install]
WantedBy=multi-user.target
```

```bash
# Start services
sudo systemctl enable echosense-api echosense-ml
sudo systemctl start echosense-api echosense-ml

# 8. Configure Nginx reverse proxy
sudo nano /etc/nginx/sites-available/echosense
```

**nginx configuration:**
```nginx
server {
    listen 80;
    server_name echosense.de www.echosense.de;

    location / {
        proxy_pass http://localhost:5002;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection "upgrade";
        proxy_set_header Host $host;
        proxy_cache_bypass $http_upgrade;
    }

    location /api {
        proxy_pass http://localhost:5000;
        proxy_http_version 1.1;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
    }
}
```

```bash
# Enable site
sudo ln -s /etc/nginx/sites-available/echosense /etc/nginx/sites-enabled/
sudo nginx -t
sudo systemctl restart nginx

# 9. Setup HTTPS with Let's Encrypt
sudo apt install certbot python3-certbot-nginx
sudo certbot --nginx -d echosense.de -d www.echosense.de
```

---

## 🗄️ Database Migration (SQLite → PostgreSQL)

### **1. Export Data from SQLite**

```bash
# Install sqlite3
cd src/EchoSense.Api

# Export to SQL
sqlite3 echosense.db .dump > echosense_export.sql
```

### **2. Clean SQL for PostgreSQL**

```bash
# Remove SQLite-specific syntax
sed -i 's/AUTOINCREMENT/SERIAL/g' echosense_export.sql
sed -i 's/INTEGER PRIMARY KEY/SERIAL PRIMARY KEY/g' echosense_export.sql
```

### **3. Import to PostgreSQL**

```bash
# Connect to PostgreSQL
psql -h your-postgres-host -U echoadmin -d echosense

# Import
\i echosense_export.sql
```

### **4. Update Connection String**

**appsettings.Production.json:**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=your-postgres-host;Database=echosense;Username=echoadmin;Password=YourPassword;SSL Mode=Require"
  }
}
```

---

## 🔐 Security Hardening

### **1. Secrets Management**
- ❌ NEVER commit secrets to Git
- ✅ Use Azure Key Vault / AWS Secrets Manager
- ✅ Use environment variables
- ✅ Rotate secrets regularly (every 90 days)

### **2. HTTPS/TLS**
- ✅ Force HTTPS (redirect HTTP to HTTPS)
- ✅ Use TLS 1.2 or higher
- ✅ Use strong cipher suites
- ✅ Enable HSTS (HTTP Strict Transport Security)

### **3. Database Security**
- ✅ Use strong passwords (min 16 chars, random)
- ✅ Whitelist IP addresses (no public access)
- ✅ Enable SSL/TLS for connections
- ✅ Regular backups (daily automated)
- ✅ Enable audit logging

### **4. API Security**
- ✅ Rate limiting (prevent DDoS)
- ✅ CORS (whitelist only your domains)
- ✅ Input validation (prevent injection)
- ✅ JWT with short expiration (15 min access, 7 day refresh)

### **5. File Upload Security**
- ✅ Validate file types (MIME type check)
- ✅ Scan for malware (ClamAV)
- ✅ Limit file size (10 MB)
- ✅ Store outside webroot
- ✅ Encrypt at rest

---

## 📊 Monitoring & Alerts

### **Key Metrics to Track**

#### **Application Health**
- API response time (p50, p95, p99)
- Error rate (5xx responses)
- Request rate (requests/second)
- ML service availability
- Database query performance

#### **Business Metrics**
- Active users (DAU/MAU)
- Audio uploads per day
- AI conversations initiated
- Average conversation length
- OpenAI API cost

#### **Infrastructure**
- CPU usage (alert at >80%)
- Memory usage (alert at >85%)
- Disk space (alert at >90%)
- Network bandwidth

### **Setup Alerts**

**Azure Application Insights:**
```bash
# Create alert rule
az monitor metrics alert create \
  --name "High Error Rate" \
  --resource-group echosense-prod \
  --scopes "/subscriptions/.../echosense-api" \
  --condition "avg exceptions/server > 10" \
  --window-size 5m \
  --evaluation-frequency 1m \
  --action email your@email.com
```

**AWS CloudWatch:**
```bash
# Create alarm
aws cloudwatch put-metric-alarm \
  --alarm-name echosense-high-errors \
  --alarm-description "API error rate too high" \
  --metric-name ErrorCount \
  --namespace EchoSense \
  --statistic Sum \
  --period 300 \
  --threshold 50 \
  --comparison-operator GreaterThanThreshold \
  --evaluation-periods 1 \
  --alarm-actions arn:aws:sns:eu-central-1:123456789:echosense-alerts
```

---

## 💾 Backup Strategy

### **Database Backups**

**Azure:**
```bash
# Automatic backups (enabled by default)
# Retention: 7 days (configurable up to 35)

# Manual backup
az postgres flexible-server backup create \
  --resource-group echosense-prod \
  --name echosense-db \
  --backup-name manual-backup-$(date +%Y%m%d)
```

**AWS:**
```bash
# Enable automated backups
aws rds modify-db-instance \
  --db-instance-identifier echosense-db \
  --backup-retention-period 7 \
  --preferred-backup-window "03:00-04:00"

# Manual snapshot
aws rds create-db-snapshot \
  --db-instance-identifier echosense-db \
  --db-snapshot-identifier echosense-snapshot-$(date +%Y%m%d)
```

**Self-Hosted:**
```bash
# Setup daily backup cron job
crontab -e

# Add:
0 2 * * * pg_dump -U echoadmin echosense | gzip > /backups/echosense-$(date +\%Y\%m\%d).sql.gz
```

### **Audio File Backups**

```bash
# Azure Blob Storage (geo-redundant)
az storage account create \
  --name echosensestorage \
  --resource-group echosense-prod \
  --sku Standard_GRS  # Geo-redundant

# AWS S3 (cross-region replication)
aws s3api put-bucket-replication \
  --bucket echosense-audio-files \
  --replication-configuration file://replication.json
```

---

## 🚦 CI/CD Pipeline

### **GitHub Actions Workflow**

**.github/workflows/deploy.yml:**
```yaml
name: Deploy to Production

on:
  push:
    branches: [main]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      
      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '9.0.x'
      
      - name: Run tests
        run: |
          cd src/EchoSense.Api.Tests
          dotnet test --logger "console;verbosity=detailed"
  
  deploy-api:
    needs: test
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      
      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '9.0.x'
      
      - name: Publish API
        run: |
          cd src/EchoSense.Api
          dotnet publish -c Release -o ./publish
      
      - name: Deploy to Azure
        uses: azure/webapps-deploy@v2
        with:
          app-name: echosense-api
          publish-profile: ${{ secrets.AZURE_WEBAPP_PUBLISH_PROFILE }}
          package: ./src/EchoSense.Api/publish
  
  deploy-ml:
    needs: test
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      
      - name: Login to Azure Container Registry
        uses: docker/login-action@v2
        with:
          registry: echosenseacr.azurecr.io
          username: ${{ secrets.ACR_USERNAME }}
          password: ${{ secrets.ACR_PASSWORD }}
      
      - name: Build and push Docker image
        run: |
          cd ml-service
          docker build -t echosenseacr.azurecr.io/echosense-ml:${{ github.sha }} .
          docker push echosenseacr.azurecr.io/echosense-ml:${{ github.sha }}
```

---

## 📈 Scaling Strategy

### **Phase 1: 0-1,000 Users** *(Current)*
- Single server/instance
- SQLite/PostgreSQL (small)
- Vertical scaling (upgrade resources)

### **Phase 2: 1,000-10,000 Users**
- Load balancer
- 2-5 API instances (auto-scaling)
- Managed PostgreSQL (medium)
- CDN for static files
- Redis cache for sessions

### **Phase 3: 10,000-100,000 Users**
- Multi-region deployment
- Database read replicas
- Message queue (RabbitMQ/Azure Service Bus)
- Dedicated ML service cluster
- S3/Blob storage for audio

### **Phase 4: 100,000+ Users**
- Kubernetes (AKS/EKS)
- Database sharding
- Microservices architecture
- ML model on GPU instances
- Global CDN (Cloudflare)

---

## 🔧 Troubleshooting Production Issues

### **API Not Responding**
```bash
# Check service status
systemctl status echosense-api

# Check logs
journalctl -u echosense-api -n 100 --no-pager

# Check resource usage
htop
```

### **Database Connection Issues**
```bash
# Test connection
psql -h your-db-host -U echoadmin -d echosense

# Check firewall rules (Azure)
az postgres flexible-server firewall-rule list \
  --resource-group echosense-prod \
  --name echosense-db
```

### **ML Service Down**
```bash
# Check container status (Azure)
az container show \
  --resource-group echosense-prod \
  --name echosense-ml \
  --query "instanceView.state"

# View logs
az container logs \
  --resource-group echosense-prod \
  --name echosense-ml
```

---

## 📞 Production Support

- **Documentation:** This guide + `docs/SETUP.md`
- **Monitoring:** Application Insights / CloudWatch dashboards
- **Alerts:** Email/SMS for critical issues
- **On-Call:** Designate team members for incident response

---

*Deployment guide last updated: November 3, 2025*
