# 🏗️ EchoSense Architecture

This document provides a comprehensive overview of EchoSense's system architecture, design decisions, and technical implementation.

---

## 📐 System Overview

EchoSense follows a **microservices architecture** with three main components:

```
┌─────────────────────────────────────────────────────────────┐
│                         Browser                             │
│                    (User Interface)                         │
└────────────────────────┬────────────────────────────────────┘
                         │ HTTPS
                         ▼
┌─────────────────────────────────────────────────────────────┐
│                   Blazor Server App                         │
│              (Frontend + SignalR Hub)                       │
│                    Port 5002                                │
└────────────────────────┬────────────────────────────────────┘
                         │ HTTP/REST
                         ▼
┌─────────────────────────────────────────────────────────────┐
│                  ASP.NET Core Web API                       │
│              (Business Logic + Auth)                        │
│                  Port 5000/5001                             │
└─────┬──────────────────┬──────────────────────────────┬─────┘
      │                  │                              │
      │ HTTP             │ EF Core                      │ HTTP
      ▼                  ▼                              ▼
┌──────────┐      ┌─────────────┐              ┌──────────────┐
│ Python   │      │   SQLite    │              │   OpenAI     │
│ ML       │      │  Database   │              │   API        │
│ Service  │      │             │              │   (GPT-4o)   │
│          │      │             │              │              │
│ Port 8000│      │             │              │              │
└──────────┘      └─────────────┘              └──────────────┘
```

---

## 🎯 Design Principles

### **1. Separation of Concerns**
- **Frontend (Blazor):** User interaction, real-time updates
- **Backend (API):** Business logic, orchestration, validation
- **ML Service:** Audio classification (isolated, language-specific)
- **Database:** Data persistence only

### **2. Microservices**
- **Why:** ML service uses Python ecosystem (librosa, YAMNet)
- **Benefits:** Independent scaling, language choice, fault isolation
- **Communication:** REST API (synchronous)

### **3. GDPR by Design**
- Minimal data collection
- Explicit consent required
- Automatic data expiration (90 days)
- Soft deletion (audit trail)
- Encrypted sensitive fields

### **4. Scalability**
- Stateless API (can be load-balanced)
- ML service can be replicated
- Database can migrate to PostgreSQL
- File storage can move to blob storage (Azure/AWS)

---

## 🧩 Component Details

### **1. Blazor Server App**

**Technology:** .NET 9 Blazor Server  
**Port:** 5002  
**Purpose:** Interactive web UI with real-time updates

**Key Features:**
- **SignalR Connection:** Real-time server-to-client updates
- **Component-based:** Reusable UI components
- **Server-side rendering:** Minimal client resources
- **Hot reload:** Fast development iteration

**Project Structure:**
```
EchoSense.BlazorApp/
├── Components/
│   ├── Pages/              # Routable pages
│   │   ├── UploadAudio.razor
│   │   ├── AiChat.razor
│   │   └── CreateReport.razor
│   ├── Layout/             # Layout components
│   │   ├── MainLayout.razor
│   │   └── NavMenu.razor
│   └── Shared/             # Shared components
├── wwwroot/                # Static files
│   ├── css/
│   │   └── echosense-theme.css
│   └── js/
└── Program.cs              # App configuration
```

**Authentication Flow:**
```
1. User enters credentials
2. Blazor sends to API /api/auth/login
3. API returns JWT token
4. Token stored in browser (secure cookie)
5. Subsequent API calls include token in Authorization header
```

---

### **2. ASP.NET Core Web API**

**Technology:** .NET 9 ASP.NET Core  
**Port:** 5000 (HTTP), 5001 (HTTPS)  
**Purpose:** Business logic, authentication, data access

**Project Structure:**
```
EchoSense.Api/
├── Controllers/            # API endpoints
│   ├── AuthController.cs   # Login, register
│   ├── AudioController.cs  # Audio upload, analysis
│   ├── AiController.cs     # AI chat
│   └── ReportController.cs # Report generation
├── Services/               # Business logic
│   ├── AudioAnalysisService.cs
│   ├── AiService.cs
│   ├── AuthService.cs
│   └── AuditService.cs
├── Migrations/             # EF Core migrations
├── Program.cs              # DI container setup
└── appsettings.json        # Configuration
```

**Dependency Injection:**
```csharp
builder.Services.AddScoped<IAudioAnalysisService, AudioAnalysisService>();
builder.Services.AddScoped<IAiService, AiService>();
builder.Services.AddSingleton<IAuditService, AuditService>();
builder.Services.AddHttpClient("MLService", client => {
    client.BaseAddress = new Uri("http://localhost:8000");
});
```

**Middleware Pipeline:**
```
Request
  ↓
HTTPS Redirection
  ↓
Static Files
  ↓
Routing
  ↓
CORS
  ↓
Authentication (JWT)
  ↓
Authorization
  ↓
Controllers
  ↓
Exception Handling
  ↓
Response
```

---

### **3. Python ML Service**

**Technology:** FastAPI + Python 3.13  
**Port:** 8000  
**Purpose:** Audio classification and legal advice

**Project Structure:**
```
EchoSense.ML/
├── main_demo.py           # Demo service (current)
├── main.py                # Production service (future)
├── legal_assistant.py     # German law knowledge base
├── requirements-demo.txt  # Demo dependencies
├── requirements.txt       # Full dependencies
└── venv/                  # Virtual environment
```

**API Endpoints:**
```
GET  /                     # Service info
GET  /health              # Health check
POST /classify-audio      # Audio classification
POST /legal-advice        # Legal guidance
GET  /demo-info           # Demo information
```

**Classification Flow (Demo Mode):**
```python
1. Receive audio file (multipart/form-data)
2. Validate file type and size
3. Simulate classification:
   - Randomly select noise type
   - Calculate confidence (0.6-0.95)
   - Estimate decibel level
4. Return JSON result
```

**Future Production Mode:**
```python
1. Receive audio file
2. Load with librosa (sr=16000)
3. Extract mel spectrogram
4. Run through YAMNet model
5. Get top-5 predictions
6. Map to noise categories
7. Return results with confidence
```

---

### **4. Database Schema**

**Technology:** SQLite (dev) → PostgreSQL (production)  
**ORM:** Entity Framework Core 9

**Entity Relationship Diagram:**
```
┌─────────────┐         ┌──────────────┐
│    Users    │1       *│  AudioFiles  │
│─────────────│─────────│──────────────│
│ Id (PK)     │         │ Id (PK)      │
│ Email       │         │ UserId (FK)  │
│ Password    │         │ FileName     │
│ CreatedAt   │         │ FilePath     │
│ DailyUpload │         │ FileHash     │
│ Count       │         │ UploadedAt   │
└─────────────┘         │ AnalyzedAt   │
                        │ MlResult     │
      │                 │ AiConvId(FK) │
      │                 └──────────────┘
      │                        │
      │                        │1
      │                        │
      │1                      *│
      │                 ┌──────────────┐
      │                 │AiConversation│
      │                 │──────────────│
      │                 │ Id (PK)      │
      │                *│ UserId (FK)  │
      └─────────────────│ AudioFileId  │
                        │ StartedAt    │
                        │ ModelUsed    │
                        └──────────────┘
                               │
                               │1
                               │
                              *│
                        ┌──────────────┐
                        │  AiMessages  │
                        │──────────────│
                        │ Id (PK)      │
                        │ ConvId (FK)  │
                        │ Role         │
                        │ Content      │
                        │ Timestamp    │
                        │ TokensUsed   │
                        └──────────────┘
```

**Key Tables:**

**Users:**
- Authentication & rate limiting
- Soft delete support
- Upload quota tracking

**AudioFiles:**
- Metadata only (not the file itself)
- Hash-based deduplication
- Automatic expiration (90 days)
- Links to AI conversation

**AiConversations:**
- Groups related messages
- Tracks token usage
- Stores ML classification JSON

**AiMessages:**
- Individual chat messages
- System, user, assistant roles
- Token counting for billing

---

## 🔄 Data Flow

### **Audio Upload Workflow**

```
1. User selects file in Blazor UI
   ↓
2. Blazor sends multipart POST to API
   POST /api/audio/upload
   ↓
3. API validates:
   - File type (WAV, MP3, OGG, M4A, FLAC)
   - File size (max 50MB)
   - Rate limit (5/day free tier)
   - SHA256 hash (check duplicates)
   ↓
4. API saves file to disk
   ./uploads/audio/{userId}/{fileId}.{ext}
   ↓
5. API calls ML service
   POST http://localhost:8000/classify-audio
   ↓
6. ML service returns classification
   {
     "classification": "Music detected",
     "confidence": 0.87,
     "noise_type": "music",
     "decibel_estimate": 75.3
   }
   ↓
7. API calls OpenAI for legal analysis
   System: "You are a German noise law expert..."
   User: "Analyze this: {ML result + context}"
   ↓
8. OpenAI returns German legal guidance
   ↓
9. API saves:
   - AudioFile record (with ML JSON)
   - AiConversation record
   - AiMessage records (system + assistant)
   ↓
10. API returns response to Blazor
    ↓
11. Blazor displays results progressively:
    - ML classification (immediate)
    - AI analysis (after GPT response)
```

---

## 🔐 Security Architecture

### **Authentication**

**JWT (JSON Web Tokens):**
```
Header:
{
  "alg": "HS256",
  "typ": "JWT"
}

Payload:
{
  "sub": "user-id-guid",
  "email": "user@example.com",
  "exp": 1699123456,
  "iat": 1699037056
}

Signature:
HMACSHA256(
  base64UrlEncode(header) + "." +
  base64UrlEncode(payload),
  secret-key
)
```

**Token Lifecycle:**
1. User logs in → API generates JWT
2. Token expires after 24 hours
3. Frontend stores in secure cookie
4. Each API call includes: `Authorization: Bearer {token}`
5. API validates signature + expiration

### **Password Security**

```csharp
// Registration
var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
// Stored in database: $2a$11$... (bcrypt hash)

// Login
var isValid = BCrypt.Net.BCrypt.Verify(
    providedPassword, 
    storedHash
);
```

### **File Security**

**Upload Validation:**
- MIME type checking
- File extension whitelist
- Content inspection (future)
- Virus scanning (future)

**Storage:**
- Files stored outside web root
- Access only via authenticated API
- SHA256 hash for integrity
- Automatic cleanup after 90 days

---

## 📊 Performance Considerations

### **Current Limits**

- **API:** Can handle ~1000 req/sec (single instance)
- **ML Service:** 10-20 classifications/sec (CPU-bound)
- **Database:** SQLite suitable for <100k records
- **File Storage:** Local disk (limited by I/O)

### **Scaling Strategy**

**Phase 1 (Current - up to 1000 users):**
- Single server
- SQLite database
- Local file storage
- Demo ML service

**Phase 2 (1k-10k users):**
- Load-balanced API (2+ instances)
- PostgreSQL database
- Azure Blob / AWS S3 storage
- Real YAMNet ML model
- Redis cache for rate limiting

**Phase 3 (10k-100k users):**
- Kubernetes cluster
- Database read replicas
- CDN for static files
- ML service auto-scaling
- Background job queues (Hangfire)

**Phase 4 (100k+ users):**
- Multi-region deployment
- Distributed caching
- Message queues (RabbitMQ)
- Elasticsearch for search
- Dedicated ML inference servers

---

## 🧪 Testing Strategy

### **Unit Tests**

**What:**
- Individual methods
- Business logic
- Validation rules

**Example:**
```csharp
[Fact]
public void ComputeFileHash_SameContent_ReturnsSameHash()
{
    var bytes1 = Encoding.UTF8.GetBytes("test");
    var bytes2 = Encoding.UTF8.GetBytes("test");
    
    var hash1 = service.ComputeFileHash(bytes1);
    var hash2 = service.ComputeFileHash(bytes2);
    
    Assert.Equal(hash1, hash2);
}
```

### **Integration Tests**

**What:**
- API endpoints
- Database operations
- External service calls

**Example:**
```csharp
[Fact]
public async Task POST_Upload_ReturnsSuccess()
{
    var client = _factory.CreateClient();
    var content = new MultipartFormDataContent();
    // ... add file
    
    var response = await client.PostAsync("/api/audio/upload", content);
    
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
}
```

### **E2E Tests**

**What:**
- Complete user workflows
- UI interactions
- Multi-service integration

**Tools:**
- Playwright (browser automation)
- SpecFlow (BDD scenarios)

---

## 🚀 Deployment Architecture

### **Development:**
```
Local Machine
├── 3 Terminal Windows
├── SQLite database
├── Local file storage
└── No HTTPS (HTTP only)
```

### **Production (Future):**
```
Azure / AWS
├── App Service / EC2 (Blazor + API)
├── Container Instances (ML Service)
├── PostgreSQL Database
├── Blob Storage (Audio files)
├── Application Insights (Monitoring)
└── Azure Front Door (CDN + SSL)
```

---

## 📞 Questions?

See [SETUP.md](SETUP.md) for implementation details or [CONTRIBUTING.md](../CONTRIBUTING.md) for development guidelines.

---

*Last updated: November 3, 2025*
