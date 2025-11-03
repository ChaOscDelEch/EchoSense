# 🚀 How to Start the EchoSense ML Service

## ⚠️ IMPORTANT: Read This First!

The ML service **MUST** be running before uploading audio files, or you'll get internal server errors.

---

## 🪟 Windows Setup (Your Current System)

### **Method 1: Using PowerShell (RECOMMENDED)**

```powershell
# Navigate to the ML directory
cd C:\Users\sneak\Documents\IMP_FILES\EchoSense\src\EchoSense.ML

# Activate virtual environment
.\venv\Scripts\Activate.ps1

# Start the demo service
python main_demo.py
```

### **Method 2: Using Git Bash**

```bash
# Navigate to the ML directory (use Unix-style paths!)
cd /c/Users/sneak/Documents/IMP_FILES/EchoSense/src/EchoSense.ML

# Activate virtual environment
source venv/Scripts/activate

# Start the demo service
python main_demo.py
```

### **Method 3: Direct Command (No venv activation needed)**

```powershell
cd C:\Users\sneak\Documents\IMP_FILES\EchoSense\src\EchoSense.ML
.\venv\Scripts\python.exe main_demo.py
```

---

## ✅ Verify It's Running

You should see:
```
🚀 Starting EchoSense ML Service (Demo Mode)
📋 Available endpoints:
   • http://localhost:8000 - Service info
   • http://localhost:8000/docs - API documentation
   • http://localhost:8000/classify-audio - Audio classification
```

**Test it:**
```bash
curl http://localhost:8000/health
```

Should return:
```json
{"status": "healthy", "timestamp": "...", "service": "EchoSense ML", "mode": "demo"}
```

---

## 🔧 If Virtual Environment is Corrupted

If you see errors like `Unable to copy venvlauncher.exe`, recreate it:

```powershell
# Delete the old venv
cd C:\Users\sneak\Documents\IMP_FILES\EchoSense\src\EchoSense.ML
Remove-Item -Recurse -Force venv

# Create a new one
python -m venv venv

# Activate it
.\venv\Scripts\Activate.ps1

# Install dependencies
pip install fastapi uvicorn numpy librosa

# Start the service
python main_demo.py
```

---

## 📝 Complete Startup Order

**For testing the full audio upload workflow:**

1. **Start ML Service** (port 8000)
   ```powershell
   cd src\EchoSense.ML
   .\venv\Scripts\python.exe main_demo.py
   ```

2. **Start API** (separate terminal, port 5000/5001)
   ```powershell
   cd src\EchoSense.Api
   dotnet run
   ```

3. **Start Blazor App** (separate terminal, port 5002)
   ```powershell
   cd src\EchoSense.BlazorApp
   dotnet run
   ```

4. **Navigate to:** `http://localhost:5002/upload-audio`

---

## 🐛 Troubleshooting

### **"Connection refused" errors in API logs**
- ML service is not running
- Check port 8000: `netstat -ano | findstr :8000`

### **"ML classification service is unavailable"**
- ML service crashed or stopped
- Check ML service terminal for errors

### **Internal server errors when uploading**
- Make sure you applied the JSON property name fix
- Rebuild the API: `dotnet build`
- Restart all services

### **Audio upload button disabled**
- Rate limit reached (5/day for free tier)
- Wait until next day or check database to reset counter

---

## 🎯 What This Demo Does

- **Simulates audio classification** with random noise types
- **No TensorFlow required** (works with Python 3.13!)
- **Real German legal advice** via integrated assistant
- **Perfect for development/testing**

When you're ready for production, you'll replace `main_demo.py` with `main.py` (requires TensorFlow and actual ML model).
