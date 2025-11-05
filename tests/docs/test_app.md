# EchoSense App Testing Guide

## 🚀 Complete Testing Walkthrough

### Prerequisites Check
- ✅ .NET 9.0 SDK installed
- ⚠️ PostgreSQL/Docker setup needed
- 🔧 Python environment ready

### Testing Options

## Option 1: Full Stack Test (Recommended)
This requires PostgreSQL database

## Option 2: API-Only Test (Simplified)
Test the API endpoints with mock data

## Option 3: Mobile App Test
Test the MAUI mobile application

## Option 4: Python ML Service Test
Test audio classification and legal assistant

---

## 🔥 **Quick Start - API Test**

### Step 1: Start API (with database connection issues bypassed)
```bash
cd "c:\Users\sneak\Documents\IMP_FILES\EchoSense\src\EchoSense.Api"
dotnet run
```

### Step 2: Test API Endpoints
Open browser to: `https://localhost:5001/swagger`

### Step 3: Test Authentication
POST to `/api/auth/register`:
```json
{
  "email": "test@example.com",
  "password": "TestPassword123!",
  "firstName": "Test",
  "lastName": "User"
}
```

### Step 4: Test Audio Upload
POST to `/api/reports` with audio file

---

## 🎯 **Python ML Service Test**

### Step 1: Activate Python Environment
```bash
cd "c:\Users\sneak\Documents\IMP_FILES\EchoSense\src\EchoSense.ML"
python -m venv venv
venv\Scripts\activate
pip install -r requirements.txt
```

### Step 2: Start ML Service
```bash
python main.py
```

### Step 3: Test Audio Classification
```bash
curl -X POST "http://localhost:8000/classify-audio" \
  -H "Content-Type: multipart/form-data" \
  -F "file=@sample_audio.wav"
```

---

## 📱 **Mobile App Test**

### Step 1: Build Mobile App
```bash
cd "c:\Users\sneak\Documents\IMP_FILES\EchoSense\src\EchoSense.Mobile"
dotnet build -f net9.0-windows10.0.19041.0
```

### Step 2: Run Mobile App
```bash
dotnet run -f net9.0-windows10.0.19041.0
```

---

## 🔄 **Expected User Flow**

1. **User Registration**: Create account via mobile app
2. **Record Audio**: Use mobile app to record noise complaint
3. **AI Classification**: Audio analyzed by Python ML service
4. **Legal Analysis**: Get tenant rights information
5. **PDF Report**: Generate legal report for authorities
6. **Data Management**: View reports and manage consent

---

## 🐛 **Common Issues & Solutions**

### Database Connection Issues
- Use SQLite for testing: Change connection string
- Skip database features temporarily
- Use mock data for API testing

### Mobile App Issues  
- Ensure Windows SDK installed
- Use Android emulator if available
- Test on actual device

### Python Environment Issues
- Use virtual environment
- Install dependencies individually if needed
- Check Python version compatibility

---

## 🎯 **Success Criteria**

✅ API responds with Swagger UI
✅ Authentication endpoints work
✅ File upload accepts audio files  
✅ ML service classifies audio
✅ Legal assistant provides advice
✅ Mobile app records audio
✅ PDF reports generate correctly
