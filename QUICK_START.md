# 🚀 EchoSense - Quick Start Guide

## ✅ What Was Fixed

1. **JSON Property Mapping** - Added `[JsonPropertyName]` attributes to map Python's snake_case to C# PascalCase
2. **HttpClient Configuration** - Fixed duplicate HttpClient setup in AudioAnalysisService
3. **Startup Scripts** - Created PowerShell scripts for easy service startup
4. **Default Terminal** - Changed VS Code to use PowerShell by default (in `.vscode/settings.json`)

---

## 🎯 How to Start the Application

### **Method 1: Using Startup Scripts (RECOMMENDED)**

Open **3 separate terminals** in VS Code and run:

**Terminal 1 - ML Service:**
```powershell
.\start-ml.ps1
```

**Terminal 2 - API:**
```powershell
.\start-api.ps1
```

**Terminal 3 - Blazor App:**
```powershell
.\start-blazor.ps1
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

## 🐛 Troubleshooting

### **"ML classification service is unavailable"**
✅ **Solution:** Make sure ML service is running on port 8000
```powershell
netstat -ano | findstr ":8000"
```

### **Build errors about locked DLL files**
✅ **Solution:** Stop all dotnet processes first
```powershell
Get-Process dotnet | Stop-Process -Force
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

### **4. File Locking Issues**
- Can't rebuild while services are running
- Always stop services before `dotnet build`

### **5. Virtual Environment Management**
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
├── start-ml.ps1          # ML service startup script
├── start-api.ps1         # API startup script
├── start-blazor.ps1      # Blazor app startup script
├── src/
│   ├── EchoSense.ML/
│   │   ├── main_demo.py            # Demo ML service (no TensorFlow)
│   │   ├── requirements-demo.txt   # Python dependencies
│   │   ├── venv/                   # Virtual environment
│   │   └── START_ML_SERVICE.md     # Detailed ML setup guide
│   ├── EchoSense.Api/
│   │   ├── Controllers/AudioController.cs
│   │   ├── Services/AudioAnalysisService.cs
│   │   └── appsettings.json
│   ├── EchoSense.BlazorApp/
│   │   └── Components/Pages/UploadAudio.razor
│   └── EchoSense.Shared/
│       └── DTOs/Audio/AudioUploadResponse.cs  # Fixed with JSON attributes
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

- Keep all 3 terminals open while developing
- Use `Ctrl+C` to stop services gracefully
- Check logs in each terminal for debugging
- Test the `/health` endpoint on ML service before uploading
- The demo ML service uses random classification - perfect for testing!

---

## 📞 Need Help?

1. Check `src/EchoSense.ML/START_ML_SERVICE.md` for detailed ML setup
2. Verify all services are running: `netstat -ano | findstr ":8000 :5000 :5002"`
3. Check terminal logs for specific error messages
4. Remember: ML service MUST be running before audio uploads work!
