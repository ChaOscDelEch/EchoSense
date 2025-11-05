# 🚀 EchoSense - Quick Start Guide

## ✅ What Was Fixed

1. **JSON Property Mapping** - Added `[JsonPropertyName]` attributes to map Python's snake_case to C# PascalCase
2. **HttpClient Configuration** - Fixed duplicate HttpClient setup in AudioAnalysisService
3. **Startup Scripts** - Created PowerShell scripts for easy service startup
4. **Default Terminal** - Changed VS Code to use PowerShell by default (in `.vscode/settings.json`)
5. **Audio Format Conversion** - Auto-convert M4A/MP3/OGG/FLAC to WAV with legal chain of custody

---

## 🎯 How to Start the Application

### **Method 1: Using Startup Scripts (RECOMMENDED)**

Open **3 separate terminals** in VS Code and run:

**Terminal 1 - ML Service:**
```powershell
.\scripts\start-ml.ps1
```

**Terminal 2 - API:**
```powershell
.\scripts\start-api.ps1
```

**Terminal 3 - Blazor App:**
```powershell
.\scripts\start-blazor.ps1
```

### **Method 2: Manual Commands**

**Terminal 1 - ML Service:**
```powershell
cd src\EchoSense.ML
.\venv\Scripts\python.exe main_demo.py
```

**Terminal 2 - API:**
```powershell
cd src\EchoSense.Api
dotnet run
```

**Terminal 3 - Blazor App:**
```powershell
cd src\EchoSense.BlazorApp
dotnet run
```

---

## 🔍 Verify Services are Running

```powershell
# Check all ports
netstat -ano | findstr ":8000 :5000 :5001 :5002"

# Test ML service
curl http://localhost:8000/health

# Test API
curl http://localhost:5000/swagger

# Open Blazor app
start http://localhost:5002
```

---

## 📝 Testing Audio Upload

1. Navigate to: `http://localhost:5002/upload-audio`
2. You should see:
   - Rate limit badge: "5/5 uploads remaining"
   - Upload form with context fields
3. Upload a test audio file (WAV, MP3, OGG, M4A, or FLAC)
4. Watch the results appear:
   - **ML Classification** appears first
   - **AI Analysis** loads progressively after
5. Try the action buttons:
   - "Ask AI More Questions"
   - "Create Report"
   - "Download Audio"
   - "View My Audio Files"

---

## 🎵 Audio Format Support

EchoSense automatically converts uploaded audio files to WAV format for ML processing while preserving original files for legal evidence:

### **Supported Formats**
- ✅ **WAV** - Direct processing (no conversion needed)
- ✅ **M4A** - iPhone/iOS audio (auto-converted)
- ✅ **MP3** - Compressed audio (auto-converted)
- ✅ **OGG** - Open format (auto-converted)
- ✅ **FLAC** - Lossless audio (auto-converted)

### **How It Works**
1. User uploads audio file (any supported format)
2. API converts to WAV (16-bit PCM, 44.1kHz) for ML processing
3. ML service receives WAV and classifies audio
4. **Original file preserved** on disk (untouched for court evidence)
5. **SHA-256 hash** generated for authenticity verification

### **Legal Chain of Custody**
- 📁 Original file stored: `src/EchoSense.Api/uploads/audio/{userId}/`
- 🔐 File hash recorded: Tamper detection
- 📋 Metadata captured: Timestamp, location, format
- ⚖️ Court-ready evidence: Original files never modified

### **FFmpeg Requirement**
Audio conversion uses FFmpeg binaries (automatically deployed during build):
- Location: `src/EchoSense.Api/bin/Debug/net9.0/ffmpeg/`
- Auto-copy: Configured in `.csproj` file
- First-time setup: Run `.\scripts\download-ffmpeg.ps1` if needed

---

## 💡 Development Workflow Tips

### **Terminal Management**
Keep your workspace organized with dedicated terminals:

**Service Terminals (Keep Running All Day):**
```
Terminal 1: ML Service  (.\scripts\start-ml.ps1)
Terminal 2: API         (.\scripts\start-api.ps1)
Terminal 3: Blazor App  (.\scripts\start-blazor.ps1)
```

**Work Terminals (Open as Needed):**
```
Terminal 4: Git operations (git add, commit, push)
Terminal 5: Quick builds (dotnet build)
Terminal 6: Testing (curl, Test-Path, netstat)
Terminal 7+: Anything else
```

### **Hot Reload Magic** 🔥
.NET 9 supports hot reload - most C# file changes apply automatically:
1. Edit code and save
2. Watch API terminal: "Hot reload of changes succeeded"
3. Test immediately (no restart needed!)

**Only restart if:**
- Hot reload fails (rare)
- Changed `Program.cs` startup code
- Added new NuGet packages
- Changed `.csproj` file

### **Best Practices**
- ✅ Keep service terminals running continuously
- ✅ Open new terminals for one-off commands
- ✅ Use hot reload for code changes
- ✅ Test immediately (services already running)
- ✅ Git operations in separate terminal
- ❌ Don't stop services unnecessarily
- ❌ Don't try to build in same terminal as running service
- ❌ Don't restart after every code change
- ❌ Don't fear opening many terminals!

---

## 🐛 Troubleshooting

### **"ML classification service is unavailable"**
✅ **Solution:** Make sure ML service is running on port 8000
```powershell
netstat -ano | findstr ":8000"
```

### **Build errors about locked DLL files**
✅ **Solution:** Use a separate terminal for builds (don't stop running services)
```powershell
# Open a NEW terminal (Terminal 4) and run:
cd src\EchoSense.Api
dotnet build
```

**OR** if you need to rebuild while API is running, stop the API first:
```powershell
# In API terminal: Ctrl+C, then:
dotnet run
```

### **"ModuleNotFoundError: No module named 'python-multipart'"**
✅ **Solution:** Install missing dependency
```powershell
cd src\EchoSense.ML
.\venv\Scripts\pip.exe install python-multipart
```

### **Internal server errors when uploading audio**
✅ **Solution:** Rebuild the API with the JSON fixes
```powershell
cd src\EchoSense.Api
dotnet build
dotnet run
```

### **PowerShell execution policy error**
✅ **Solution:** Allow scripts to run
```powershell
Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser
```

### **"ffmpeg.exe not found" or audio conversion errors**
✅ **Solution:** Download and configure FFmpeg binaries
```powershell
# Run the download script
.\scripts\download-ffmpeg.ps1

# Verify FFmpeg is present
Test-Path "src\EchoSense.Api\ffmpeg\ffmpeg.exe"

# Rebuild API to copy FFmpeg to output folder
cd src\EchoSense.Api
dotnet build
```

### **"Invalid content type: audio/x-m4a"**
✅ **Solution:** Already fixed! M4A files from iPhones are now supported.
If you still see this error, check that you're running the latest code:
```powershell
git pull origin main
cd src\EchoSense.Api
dotnet build
dotnet run
```

---

## 🎓 What You Learned

### **1. JSON Serialization Mismatch**
- Python uses `snake_case` by default
- C# uses `PascalCase` by default
- Use `[JsonPropertyName("snake_case")]` to map between them

### **2. Service Startup Order**
Always start in this order:
1. ML Service (8000) - Required for audio classification
2. API (5000/5001) - Calls ML service
3. Blazor App (5002) - Calls API

### **3. PowerShell vs Git Bash**
- **PowerShell**: Better for Windows paths, native Windows support
- **Git Bash**: Path conversion issues on Windows, use Unix-style paths

### **4. Hot Reload vs Manual Restart**
- **Hot reload**: Most C# changes apply automatically
- **Manual restart**: Only needed for startup/config/package changes
- **Best practice**: Trust hot reload, use separate terminals for builds

### **5. File Locking Issues**
- Windows locks DLLs when processes run
- Use separate terminals for building while services run
- Don't stop services unnecessarily

### **6. Virtual Environment Management**
```powershell
# Create
python -m venv venv

# Activate (PowerShell)
.\venv\Scripts\Activate.ps1

# Activate (Git Bash)
source venv/Scripts/activate

# Install dependencies
pip install -r requirements-demo.txt
```

---

## 📁 Project Structure

```
EchoSense/
├── scripts/              # Startup and utility scripts
│   ├── start-ml.ps1         # ML service startup script
│   ├── start-api.ps1        # API startup script
│   ├── start-blazor.ps1     # Blazor app startup script
│   ├── download-ffmpeg.ps1  # FFmpeg installation script
│   └── init-db.sql          # Database initialization
├── src/
│   ├── EchoSense.ML/
│   │   ├── main_demo.py            # Demo ML service (no TensorFlow)
│   │   ├── requirements-demo.txt   # Python dependencies
│   │   ├── venv/                   # Virtual environment
│   │   └── START_ML_SERVICE.md     # Detailed ML setup guide
│   ├── EchoSense.Api/
│   │   ├── Controllers/AudioController.cs
│   │   ├── Services/
│   │   │   ├── AudioAnalysisService.cs
│   │   │   ├── AudioConversionService.cs  # Audio format conversion
│   │   │   └── AuditService.cs
│   │   ├── ffmpeg/                 # FFmpeg binaries (runtime)
│   │   ├── uploads/audio/          # Uploaded audio files
│   │   ├── appsettings.json
│   │   └── appsettings.example.json
│   ├── EchoSense.BlazorApp/
│   │   └── Components/Pages/UploadAudio.razor
│   └── EchoSense.Shared/
│       └── DTOs/Audio/AudioUploadResponse.cs  # Fixed with JSON attributes
├── tests/
│   ├── docs/            # Test documentation
│   └── data/            # Test fixtures
├── docs/                # Documentation and resources
├── QUICK_START.md       # This file!
└── README.md            # Main project documentation
```

---

## 🎉 Next Steps

Once all services are running:

1. **Test the upload workflow** - Upload sample audio files
2. **Check rate limiting** - Upload 5 files, verify 6th is blocked
3. **Test AI integration** - Click "Ask AI More Questions"
4. **Create reports** - Use "Create Report" button
5. **Monitor logs** - Watch terminal output for errors

---

## 💡 Pro Tips

- **Keep 3 service terminals running** - Don't restart unnecessarily
- **Use Ctrl+C to stop services** - Graceful shutdown
- **Open new terminals for builds/git** - Avoid file locking issues
- **Trust hot reload** - Most changes apply automatically
- **Check logs in terminals** - Best debugging tool
- **Test /health endpoint** - Verify ML service before uploading
- **Demo ML uses random classification** - Perfect for testing UI/workflow
- **Original audio files preserved** - Check `uploads/audio/` folder
- **FFmpeg runs automatically** - Conversion happens transparently

---

## 📞 Need Help?

1. Check `src/EchoSense.ML/START_ML_SERVICE.md` for detailed ML setup
2. Verify all services are running: `netstat -ano | findstr ":8000 :5000 :5002"`
3. Check terminal logs for specific error messages
4. Remember: ML service MUST be running before audio uploads work!
