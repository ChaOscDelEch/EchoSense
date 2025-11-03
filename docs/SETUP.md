# 📖 Detailed Setup Guide

This guide will walk you through setting up EchoSense from scratch on a fresh Windows, macOS, or Linux system.

---

## 📋 Prerequisites

### **Required Software**

1. **[.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)**
   - Download and install the latest .NET 9 SDK
   - Verify installation: `dotnet --version` (should show 9.x.x)

2. **[Python 3.13](https://www.python.org/downloads/)**
   - Download Python 3.13 or higher
   - **Windows:** Check "Add Python to PATH" during installation
   - Verify: `python --version` (should show 3.13.x)

3. **[Git](https://git-scm.com/)**
   - Required for cloning the repository
   - Verify: `git --version`

4. **Code Editor (Choose one)**
   - [Visual Studio 2022](https://visualstudio.microsoft.com/) (Windows, full IDE)
   - [VS Code](https://code.visualstudio.com/) (Cross-platform, lightweight)
   - [JetBrains Rider](https://www.jetbrains.com/rider/) (Cross-platform, paid)

### **Required API Keys**

1. **OpenAI API Key** (Required for AI legal analysis)
   - Sign up at [platform.openai.com](https://platform.openai.com/)
   - Navigate to API Keys section
   - Create new secret key
   - **Cost:** ~$0.001 per analysis (GPT-4o-mini)

---

## 🚀 Installation Steps

### **Step 1: Clone the Repository**

```powershell
# Clone the repository
git clone https://github.com/yourusername/echosense.git
cd echosense
```

### **Step 2: Configure Secrets**

```powershell
# Copy example configuration
cp appsettings.example.json src/EchoSense.Api/appsettings.Development.json

# Open in your editor
code src/EchoSense.Api/appsettings.Development.json
```

**Edit the following values:**

```json
{
  "OpenAI": {
    "ApiKey": "sk-YOUR-ACTUAL-OPENAI-KEY-HERE"
  },
  "JWT": {
    "Secret": "GENERATE-A-RANDOM-STRING-AT-LEAST-32-CHARS"
  }
}
```

**Generate a secure JWT secret:**

```powershell
# PowerShell
-join ((65..90) + (97..122) + (48..57) | Get-Random -Count 32 | % {[char]$_})

# Linux/macOS
openssl rand -base64 32
```

### **Step 3: Setup Python ML Service**

```powershell
# Navigate to ML service directory
cd src/EchoSense.ML

# Create virtual environment
python -m venv venv

# Activate virtual environment
# Windows PowerShell:
.\venv\Scripts\Activate.ps1

# Windows Git Bash:
source venv/Scripts/activate

# macOS/Linux:
source venv/bin/activate

# Install dependencies
pip install -r requirements-demo.txt

# Verify installation
pip list

# Go back to root
cd ../..
```

**Expected packages:**
- fastapi
- uvicorn
- python-multipart
- numpy
- librosa

### **Step 4: Initialize Database**

```powershell
# Navigate to API project
cd src/EchoSense.Api

# Install EF Core tools (if not already installed)
dotnet tool install --global dotnet-ef

# Apply migrations to create database
dotnet ef database update

# Verify database file created
ls echosense.db  # Should exist
```

### **Step 5: Create Test User**

The database migration automatically creates a test user:

- **Email:** `test@echosense.de`
- **Password:** `Test123!`

To create additional users, register through the web interface after starting the app.

---

## ▶️ Running the Application

### **Option 1: Using Startup Scripts (Recommended)**

**Windows PowerShell:**

```powershell
# Terminal 1 - ML Service
.\start-ml.ps1

# Terminal 2 - API
.\start-api.ps1

# Terminal 3 - Blazor App
.\start-blazor.ps1
```

**Git Bash / Linux / macOS:**

```bash
# Make scripts executable (first time only)
chmod +x start-*.ps1

# Terminal 1 - ML Service
cd src/EchoSense.ML
source venv/bin/activate
python main_demo.py

# Terminal 2 - API
cd src/EchoSense.Api
dotnet run

# Terminal 3 - Blazor App
cd src/EchoSense.BlazorApp
dotnet run
```

### **Option 2: Manual Commands**

**Terminal 1 - ML Service (Port 8000):**
```powershell
cd src/EchoSense.ML
.\venv\Scripts\python.exe main_demo.py
```

**Terminal 2 - API (Port 5000/5001):**
```powershell
cd src/EchoSense.Api
dotnet run
```

**Terminal 3 - Blazor App (Port 5002):**
```powershell
cd src/EchoSense.BlazorApp
dotnet run
```

---

## ✅ Verification

### **1. Check All Services are Running**

```powershell
# Windows
netstat -ano | findstr ":8000 :5000 :5001 :5002"

# macOS/Linux
lsof -i :8000,5000,5001,5002
```

**Expected output:**
- Port **8000** - ML Service (Python/FastAPI)
- Port **5000** or **5001** - API (ASP.NET Core)
- Port **5002** - Blazor App

### **2. Test ML Service**

```powershell
curl http://localhost:8000/health
```

**Expected response:**
```json
{
  "status": "healthy",
  "timestamp": "2025-11-03T...",
  "service": "EchoSense ML",
  "mode": "demo"
}
```

### **3. Test API**

Open in browser:
```
http://localhost:5000/swagger
```

You should see the Swagger UI with all API endpoints documented.

### **4. Test Blazor App**

Open in browser:
```
http://localhost:5002
```

You should see the EchoSense homepage.

---

## 🎯 First Use

### **1. Login**

- Navigate to `http://localhost:5002`
- Click "Login" in the top navigation
- Use test credentials:
  - Email: `test@echosense.de`
  - Password: `Test123!`

### **2. Upload Test Audio**

- Go to "Upload Audio" in navigation
- You should see: "5/5 uploads remaining today"
- Click the upload zone or drag & drop an audio file
- Supported formats: WAV, MP3, OGG, M4A, FLAC
- Max size: 50 MB

**Don't have an audio file? Create one:**

```powershell
# Windows - Record system audio using Voice Recorder app
# Or download a sample from: https://freesound.org/
```

### **3. Fill Context (Optional)**

- **Location:** e.g., "Berlin, Mitte"
- **Incident Time:** Select date/time
- **Building Type:** Residential / Mixed-Use / Commercial

### **4. Upload & Analyze**

- Click "🚀 Upload & Analyze"
- Watch the progress:
  1. File upload
  2. ML classification (appears first)
  3. AI legal analysis (loads after)

### **5. View Results**

You should see:
- **ML Results:** Noise type, confidence, estimated dB
- **AI Analysis:** German legal guidance, recommendations
- **Action Buttons:**
  - Ask AI More Questions
  - Create Report
  - Download Audio
  - View My Audio Files

---

## 🛠️ Development Tips

### **Hot Reload**

**Blazor App:**
- Edit `.razor` files
- Changes apply automatically (hot reload enabled)

**API:**
- Edit `.cs` files
- Save triggers rebuild and restart

**ML Service:**
- Edit `main_demo.py`
- Press `Ctrl+C` and restart the service

### **Database Management**

**Create new migration:**
```powershell
cd src/EchoSense.Api
dotnet ef migrations add MigrationName
```

**Update database:**
```powershell
dotnet ef database update
```

**Reset database:**
```powershell
rm echosense.db
dotnet ef database update
```

### **View Database**

**Using SQLite Browser:**
1. Download [DB Browser for SQLite](https://sqlitebrowser.org/)
2. Open `src/EchoSense.Api/echosense.db`
3. Browse tables: Users, AudioFiles, AiConversations, etc.

**Using VS Code Extension:**
1. Install "SQLite Viewer" extension
2. Right-click `echosense.db` → "Open Database"

---

## 🐛 Troubleshooting

### **"ML classification service is unavailable"**

**Cause:** ML service not running or wrong port

**Solution:**
```powershell
# Check if ML service is running
curl http://localhost:8000/health

# If not, restart it
cd src/EchoSense.ML
.\venv\Scripts\python.exe main_demo.py
```

### **"ModuleNotFoundError: No module named 'X'"**

**Cause:** Missing Python dependencies

**Solution:**
```powershell
cd src/EchoSense.ML
.\venv\Scripts\Activate.ps1
pip install -r requirements-demo.txt
```

### **"Entity Framework Core is not installed"**

**Solution:**
```powershell
dotnet tool install --global dotnet-ef
```

### **Build Errors: "File is locked"**

**Cause:** Services still running

**Solution:**
```powershell
# Stop all dotnet processes
Get-Process dotnet | Stop-Process -Force

# Then rebuild
dotnet build
```

### **Port Already in Use**

**Solution:**
```powershell
# Find process using port 8000
netstat -ano | findstr :8000

# Kill process by PID
taskkill /PID <PID> /F
```

### **JWT Token Errors**

**Cause:** JWT secret not configured or too short

**Solution:**
- Ensure `appsettings.Development.json` has a JWT secret of at least 32 characters
- Regenerate using the command in Step 2

---

## 🌐 Production Deployment

See [DEPLOYMENT.md](DEPLOYMENT.md) for production setup with:
- PostgreSQL database
- Azure/AWS hosting
- HTTPS configuration
- Environment variables
- CI/CD pipelines

---

## 📞 Need Help?

- **GitHub Issues:** [Report a bug](https://github.com/yourusername/echosense/issues)
- **GitHub Discussions:** [Ask questions](https://github.com/yourusername/echosense/discussions)
- **Documentation:** [Full docs](https://github.com/yourusername/echosense/wiki)

---

**Happy Coding! 🎉**
