# 🔊 EchoSense - Berlin Noise Disturbance Platform

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](https://www.gnu.org/licenses/gpl-3.0)
[![.NET 9](https://img.shields.io/badge/.NET-9.0-purple)](https://dotnet.microsoft.com/)
[![Python 3.13](https://img.shields.io/badge/Python-3.13-blue)](https://www.python.org/)
[![Blazor Server](https://img.shields.io/badge/Blazor-Server-green)](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor)

**Empowering Berlin tenants to document, understand, and navigate noise disturbances through German law.**

---

## 🎯 Mission

EchoSense helps Berlin tenants:
- 📤 **Upload** audio recordings of noise disturbances
- 🤖 **Classify** noise types using machine learning (music, construction, traffic, etc.)
- ⚖️ **Analyze** legal implications based on German noise law (TA Lärm, BImSchG)
- 📋 **Generate** court-ready documentation for tenant rights claims
- 🔗 **Connect** to resources (Berliner Mieterverein, Ordnungsamt)

**Built for governmental transparency** - helping tenants understand their rights under German rental law (BGB §§ 535, 536, 569).

---

## 🏗️ Architecture

### **Current Implementation (v1.0 MVP)**

```
┌─────────────┐      ┌──────────────┐      ┌─────────────┐
│   Browser   │─────▶│ Blazor Server│─────▶│  ASP.NET    │
│             │◀─────│  (Port 5002) │◀─────│  Core API   │
└─────────────┘      └──────────────┘      │ (Port 5000) │
                            │               └─────────────┘
                            │                      │
                     SignalR WebSocket        REST API
                            │                      │
                            ▼                      ▼
                     ┌──────────────┐      ┌─────────────┐
                     │   SQLite DB  │      │  Python ML  │
                     │  (echosense) │      │  Service    │
                     └──────────────┘      │ (Port 8000) │
                            │              └─────────────┘
                            │                      │
                            ▼                      ▼
                     ┌──────────────┐      ┌─────────────┐
                     │ OpenAI GPT-4 │      │ Audio Files │
                     │ (Legal AI)   │      │ (Local)     │
                     └──────────────┘      └─────────────┘
```

### **Tech Stack**

| Component | Technology | Purpose |
|-----------|-----------|---------|
| **Web Interface** | Blazor Server (.NET 9) | Interactive audio upload UI |
| **Backend API** | ASP.NET Core 9 | REST API, auth, business logic |
| **ML Service** | Python 3.13 + FastAPI | Audio classification (demo mode) |
| **Database** | SQLite (dev) → PostgreSQL (prod) | Users, audio files, AI conversations |
| **AI Analysis** | OpenAI GPT-4o-mini | German legal analysis (TA Lärm, BImSchG) |
| **Authentication** | JWT + BCrypt | Secure user sessions |
| **File Storage** | Local disk (dev) → Azure Blob (prod) | Audio file storage |

---

## ✨ Features

### **🎵 Audio Upload & Analysis**
- Upload audio recordings (WAV, MP3, OGG, M4A, FLAC)
- Real-time ML classification (music, construction, traffic, voices, etc.)
- Decibel level estimation
- Progressive UI with live status updates

### **⚖️ Legal Analysis (German Law)**
- AI-powered analysis based on:
  - **TA Lärm** (Technical Instructions on Noise Abatement)
  - **BImSchG** (Federal Emission Control Act)
  - **BGB §§ 535, 536, 569** (German rental law)
- Rent reduction (Mietminderung) percentage estimates
- Building type considerations (Wohngebiet, Mischgebiet, Gewerbegebiet)
- Quiet hours (Ruhezeiten) validation (22:00-06:00, 13:00-15:00 Sundays)

### **💬 Interactive AI Assistant**
- Chat with AI about your noise disturbance
- Get personalized legal guidance in German
- Ask follow-up questions about tenant rights
- Conversation history saved per audio file

### **📊 User Dashboard**
- View all uploaded audio files
- Track noise disturbance history
- Download original audio recordings
- Re-analyze with updated AI models
- Soft delete for record retention

### **🔐 Security & Privacy (GDPR)**
- User authentication with JWT tokens
- Password hashing with BCrypt
- Rate limiting (5 uploads/day free tier)
- File type and size validation
- No biometric data collection
- Data minimization principles

---

## 🚀 Quick Start

### **Prerequisites**

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Python 3.13](https://www.python.org/downloads/)
- [OpenAI API Key](https://platform.openai.com/api-keys) (for legal analysis)
- [Git](https://git-scm.com/)

### **Installation (10 Minutes)**

#### **1. Clone Repository**
```bash
git clone https://github.com/ChaOscDelEch/echosense.git
cd echosense
```

#### **2. Configure Secrets**

```bash
# Copy configuration template
cp appsettings.example.json src/EchoSense.Api/appsettings.Development.json

# Edit with your OpenAI API key
# Windows: notepad src/EchoSense.Api/appsettings.Development.json
# macOS/Linux: nano src/EchoSense.Api/appsettings.Development.json
```

**Add your OpenAI key:**
```json
{
  "OpenAI": {
    "ApiKey": "sk-your-actual-openai-key-here"
  }
}
```

#### **3. Setup Python ML Service**

```bash
cd ml-service
python -m venv venv

# Activate virtual environment:
# Windows PowerShell: .\venv\Scripts\Activate.ps1
# macOS/Linux: source venv/bin/activate

pip install fastapi uvicorn python-multipart
cd ..
```

#### **4. Setup Database**

```bash
cd src/EchoSense.Api
dotnet ef database update
cd ../..
```

#### **5. Run Application (3 Terminals)**

**Terminal 1 - ML Service:**
```bash
cd ml-service
.\venv\Scripts\Activate.ps1  # or source venv/bin/activate
python -m uvicorn main_demo:app --reload --port 8000
```

**Terminal 2 - API:**
```bash
cd src/EchoSense.Api
dotnet run
```

**Terminal 3 - Blazor Web:**
```bash
cd src/EchoSense.BlazorApp
dotnet run
```

#### **6. Open Browser**

Navigate to: **http://localhost:5002**

**Test Login:**
- Email: `test@echosense.de`
- Password: `Test123!`

📖 **Full setup guide:** [docs/SETUP.md](docs/SETUP.md)

---

## 📚 Documentation

| Document | Description |
|----------|-------------|
| **[SETUP.md](docs/SETUP.md)** | Complete installation guide with troubleshooting |
| **[ARCHITECTURE.md](docs/ARCHITECTURE.md)** | System design, data flow, scaling strategy |
| **[API.md](docs/API.md)** | REST API reference with examples |
| **[LEGAL_CONTEXT.md](docs/LEGAL_CONTEXT.md)** | German noise law explained (TA Lärm, BImSchG) |
| **[DEPLOYMENT.md](docs/DEPLOYMENT.md)** | Production deployment (Azure, AWS, self-hosted) |
| **[CONTRIBUTING.md](CONTRIBUTING.md)** | How to contribute (code style, PR process) |

---

## 🎬 Usage

### **1. Upload Audio**
1. Login to web interface (http://localhost:5002)
2. Navigate to "Upload Audio"
3. Drag & drop or select audio file (max 10 MB)
4. Optional: Add location, time, building type
5. Click "Upload and Analyze"

### **2. View Results**
- **ML Classification:** Noise type with confidence score
- **Decibel Estimate:** Approximate loudness level
- **AI Legal Analysis:** German law interpretation
- **Next Steps:** Recommended actions (contact landlord, Mieterverein, etc.)

### **3. Chat with AI**
- Ask follow-up questions in German
- Get clarification on tenant rights
- Understand rent reduction options
- Learn about legal procedures

### **4. Download & Share**
- Download original audio file
- Export analysis as PDF *(coming soon)*
- Share with lawyer or Mieterverein

---

## 🔧 Development

### **Project Structure**
```
echosense/
├── src/
│   ├── EchoSense.Api/              # ASP.NET Core 9 REST API
│   │   ├── Controllers/            # AudioController, AuthController
│   │   ├── Services/               # AudioAnalysisService, AiService
│   │   ├── Models/                 # Database entities (User, AudioFile)
│   │   └── Data/                   # EF Core DbContext
│   └── EchoSense.BlazorApp/        # Blazor Server web interface
│       ├── Pages/                  # UploadAudio.razor, MyAudioFiles.razor
│       ├── Services/               # ApiService (HTTP client)
│       └── wwwroot/                # CSS, JavaScript
├── ml-service/
│   ├── main_demo.py                # FastAPI demo ML service (no TensorFlow)
│   └── requirements.txt            # Python dependencies
├── docs/                           # Documentation
│   ├── SETUP.md
│   ├── ARCHITECTURE.md
│   ├── API.md
│   ├── LEGAL_CONTEXT.md
│   └── DEPLOYMENT.md
├── .gitignore                      # Protects secrets (*.db, .env, appsettings)
├── appsettings.example.json        # Safe configuration template
├── LICENSE                         # GPL v3
└── README.md                       # This file
```

### **Running Tests**
```bash
# Unit tests (C#)
cd src/EchoSense.Api.Tests
dotnet test

# Integration tests
cd src/EchoSense.IntegrationTests
dotnet test

# ML service tests (Python)
cd ml-service
pytest tests/
```

### **API Endpoints**

| Endpoint | Method | Auth | Description |
|----------|--------|------|-------------|
| `/api/auth/login` | POST | ❌ | User login |
| `/api/auth/register` | POST | ❌ | User registration |
| `/api/audio/upload` | POST | ✅ | Upload audio file |
| `/api/audio/{id}` | GET | ✅ | Get analysis results |
| `/api/audio` | GET | ✅ | List user's audio files |
| `/api/audio/{id}/download` | GET | ✅ | Download audio file |
| `/api/audio/{id}/re-analyze` | POST | ✅ | Re-run AI analysis |
| `/api/audio/{id}` | DELETE | ✅ | Soft delete audio file |
| `/api/audio/upload-limit` | GET | ✅ | Check remaining uploads |
| `/api/ai/chat` | POST | ✅ | Send message to AI |
| `/api/ai/conversations/{id}` | GET | ✅ | Get conversation history |

📖 **Full API docs:** [docs/API.md](docs/API.md) or Swagger UI at `http://localhost:5000/swagger`

---

## 🗺️ Roadmap

### **✅ Phase 1: MVP (Complete)**
- [x] Audio upload with ML classification
- [x] German legal analysis (TA Lärm, BImSchG, BGB)
- [x] Interactive AI chat assistant
- [x] User authentication & rate limiting
- [x] Blazor Server web interface
- [x] Comprehensive documentation

### **🔄 Phase 2: Production Ready (Next)**
- [ ] PostgreSQL migration
- [ ] Azure/AWS deployment
- [ ] PDF report generation
- [ ] Email notifications (upload complete, legal deadlines)
- [ ] Advanced audio preprocessing (noise filtering)
- [ ] Multi-file batch upload

### **📱 Phase 3: Mobile App**
- [ ] .NET MAUI mobile app (iOS & Android)
- [ ] Direct audio recording from phone
- [ ] Offline mode (sync when online)
- [ ] Push notifications
- [ ] GPS location auto-detection

### **🚀 Phase 4: Advanced Features**
- [ ] Production ML model (replace demo service)
- [ ] Multi-language support (English, Turkish)
- [ ] Data visualization (noise heatmaps)
- [ ] Landlord collaboration portal
- [ ] Integration with Berliner Mieterverein API *(if available)*
- [ ] Court document export templates

---

## 🤝 Contributing

We welcome contributions from developers, legal experts, translators, and tenant rights advocates!

### **Ways to Contribute**
- 🐛 Report bugs or suggest features via [GitHub Issues](https://github.com/ChaOscDelEch/echosense/issues)
- 💻 Submit pull requests (see [CONTRIBUTING.md](CONTRIBUTING.md))
- 📖 Improve documentation
- 🌍 Add translations (English, Turkish, Arabic for Berlin communities)
- ⚖️ Validate legal analysis accuracy (German lawyers/tenant advocates)

### **Development Guidelines**
- Follow .NET coding conventions (PascalCase for C#)
- Follow PEP 8 for Python code (snake_case)
- Write unit tests (target 80%+ coverage)
- Use Conventional Commits (`feat:`, `fix:`, `docs:`)
- Respect GDPR and data privacy principles

📖 **Full guidelines:** [CONTRIBUTING.md](CONTRIBUTING.md)

---

## 🔐 Security & Privacy

### **GDPR Compliance**
- ✅ Data minimization (only essential data collected)
- ✅ User consent required (explicit agreement)
- ✅ Right to access (download your data)
- ✅ Right to erasure (soft delete implemented)
- ✅ Encryption at rest (database) and in transit (HTTPS)
- ✅ No biometric data (no voice recognition/speaker identification)

### **Security Measures**
- JWT authentication with BCrypt password hashing
- Rate limiting (prevents abuse)
- File validation (type, size, content checks)
- SQL injection protection (Entity Framework Core parameterized queries)
- XSS protection (Blazor automatic escaping)
- CORS configuration (production: whitelist domains only)

### **Data Retention**
- Audio files: Retained until user deletes (soft delete)
- User data: Retained while account is active
- AI conversations: Linked to audio files
- Audit logs: 90 days (future implementation)

⚠️ **For production:** Implement automated data purging per GDPR Article 17 (Right to Erasure)

---

## 🌍 Legal Context

### **German Noise Law Basics**

| Law | Description | Limits |
|-----|-------------|--------|
| **TA Lärm** | Technical Instructions on Noise Abatement | 55/40 dB (residential day/night) |
| **BImSchG** | Federal Emission Control Act | Environmental protection |
| **BGB § 536** | Rent Reduction Rights | 10-50% reduction for noise |

### **Quiet Hours (Ruhezeiten)**
- **Nightly:** 22:00 - 06:00 (every day)
- **Midday:** 13:00 - 15:00 (Sundays & holidays)

### **Resources for Tenants**
- **[Berliner Mieterverein](https://www.berliner-mieterverein.de)** - Legal advice (~€10/month membership)
- **Ordnungsamt** - Call 115 for noise complaints
- **Polizei** - Emergency: 110, Non-emergency: 030-4664-[district]

📖 **Detailed legal guide:** [docs/LEGAL_CONTEXT.md](docs/LEGAL_CONTEXT.md)

---

## ⚠️ Disclaimer

**This application is for informational and documentation purposes only.**

- ✅ EchoSense provides educational information about German noise law
- ✅ Helps document noise disturbances for legal proceedings
- ✅ Connects users to professional resources

- ❌ **NOT legal advice** - consult a lawyer (Anwalt) or Berliner Mieterverein
- ❌ **NOT a substitute** for professional acoustic measurements
- ❌ **NOT guaranteed** to be accurate (AI can make mistakes)

**Decibel estimates are approximations.** For legal proceedings, use calibrated Class 2 sound level meters.

**AI-generated legal analysis is based on training data up to the model's knowledge cutoff.** Always verify with current laws and regulations.

---

## 📄 License

**GNU General Public License v3.0**

This project is licensed under the GPL v3 to ensure it remains free and open for governmental and public sector use.

- ✅ Free to use, modify, and distribute
- ✅ Source code must remain open
- ✅ Modifications must also be GPL v3
- ✅ Ideal for transparency in governmental applications

📖 **Full license:** [LICENSE](LICENSE)

---

## 🙏 Acknowledgments

- **Berlin Tenant Community** - Inspiration for tenant rights advocacy
- **Berliner Mieterverein** - Legal framework reference
- **OpenAI** - GPT-4o-mini for AI legal analysis
- **FastAPI Community** - Python ML service framework
- **Blazor Team** - .NET interactive web framework
- **Open Source Contributors** - Libraries and tools used throughout

---

## 📞 Support & Contact

- **Documentation:** [docs/](docs/) directory
- **Issues:** [GitHub Issues](https://github.com/ChaOscDelEch/echosense/issues)
- **Discussions:** [GitHub Discussions](https://github.com/ChaOscDelEch/echosense/discussions)
- **Developer:** [Julien Houssin](https://github.com/ChaOscDelEch)
- **LinkedIn:** [linkedin.com/in/julien-houssin](https://www.linkedin.com/in/julien-houssin/)
- **Email:** julienhoussin.81@gmail.com

---

## 🌟 Star This Project!

If EchoSense helps you or your community, please ⭐ **star this repository** to show support and help others discover it!

---

**Made with ❤️ for Berlin tenants and quieter communities**

*Building technology for social justice, one decibel at a time.*