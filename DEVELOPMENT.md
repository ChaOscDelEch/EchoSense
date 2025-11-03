# EchoSense Development Guide

## 🚀 Quick Start

### Prerequisites
- **Visual Studio 2022** or **VS Code** with C# extension
- **.NET 8.0 SDK**
- **Python 3.9+**
- **PostgreSQL 14+**
- **Docker** (optional, for containerized development)

### 1. Clone and Setup

```bash
cd EchoSense
```

### 2. Database Setup

#### Option A: Local PostgreSQL
```bash
# Install PostgreSQL and create database
createdb echosense_dev
```

#### Option B: Docker PostgreSQL
```bash
docker run -d --name echosense-postgres \
  -e POSTGRES_DB=echosense_dev \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=dev_password \
  -p 5432:5432 \
  postgres:15-alpine
```

### 3. Backend API Setup

```bash
cd src/EchoSense.Api

# Restore packages
dotnet restore

# Update database
dotnet ef database update

# Run the API
dotnet run
```

API will be available at:
- HTTP: http://localhost:5001
- HTTPS: https://localhost:7001
- Swagger: https://localhost:7001/swagger

### 4. ML Service Setup

```bash
cd src/EchoSense.ML

# Create virtual environment
python -m venv venv
source venv/bin/activate  # On Windows: venv\Scripts\activate

# Install dependencies
pip install -r requirements.txt

# Run the service
uvicorn main:app --reload --port 8000

# Test the service
python test_service.py
```

ML Service will be available at:
- API: http://localhost:8000
- Docs: http://localhost:8000/docs
- Legal Assistant: http://localhost:8001

### 5. Mobile App Setup

```bash
cd src/EchoSense.Mobile

# Restore packages
dotnet restore

# For Android development
dotnet build -f net8.0-android

# For iOS development (Mac only)
dotnet build -f net8.0-ios
```

## 🏗️ Development Workflow

### API Development

1. **Make changes** to controllers or services
2. **Test endpoints** using Swagger UI at https://localhost:7001/swagger
3. **Check logs** in the console for debugging
4. **Update database** if model changes: `dotnet ef migrations add NewFeature`

### ML Service Development

1. **Modify classification logic** in `main.py`
2. **Test changes** using `test_service.py`
3. **Add new models** by updating the model loading code
4. **Update API contracts** in response models

### Mobile Development

1. **Use Hot Reload** for rapid UI development
2. **Test on emulators** for Android/iOS
3. **Debug API calls** using network logging
4. **Test audio features** on physical devices

## 🧪 Testing

### Backend Tests
```bash
cd src/EchoSense.Api
dotnet test
```

### ML Service Tests
```bash
cd src/EchoSense.ML
python test_service.py
pytest tests/ # If you add more tests
```

### Integration Tests
```bash
# Start all services with docker-compose
docker-compose up -d

# Test full workflow
curl -X POST http://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"name":"Test User","email":"test@example.com","password":"testpass123","acceptPrivacyPolicy":true}'
```

## 📱 Mobile Development

### Android Setup
1. Install **Android Studio** or **Visual Studio 2022** with mobile workload
2. Create **Android Virtual Device (AVD)**
3. Enable **Developer Mode** on physical device

```bash
# Run on Android emulator
dotnet build -t:Run -f net8.0-android

# Deploy to connected device
adb devices
dotnet build -t:Install -f net8.0-android
```

### iOS Setup (Mac only)
1. Install **Xcode**
2. Configure **iOS Simulator**
3. Set up **Apple Developer Account** for device testing

```bash
# Run on iOS simulator
dotnet build -t:Run -f net8.0-ios
```

### Audio Recording Testing
- **Always test on physical devices** - audio recording doesn't work well in emulators
- **Grant microphone permissions** in device settings
- **Test in noisy environment** to validate classification
- **Check file sizes** - recordings should be 10-60 seconds

## 🔧 Configuration

### API Configuration (`appsettings.json`)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=echosense_dev;Username=postgres;Password=dev_password"
  },
  "JWT": {
    "Secret": "your-32-character-secret-key"
  },
  "MLService": {
    "BaseUrl": "http://localhost:8000"
  }
}
```

### Mobile Configuration (`MauiProgram.cs`)
```csharp
builder.Services.AddHttpClient("EchoSenseAPI", client =>
{
    client.BaseAddress = new Uri("https://localhost:7001");
});
```

## 🐳 Docker Development

### Full Stack with Docker Compose
```bash
# Build and start all services
docker-compose up --build

# View logs
docker-compose logs -f api
docker-compose logs -f ml-service

# Stop services
docker-compose down
```

### Individual Service Containers
```bash
# API only
cd src/EchoSense.Api
docker build -t echosense-api .
docker run -p 5001:80 echosense-api

# ML Service only
cd src/EchoSense.ML
docker build -t echosense-ml .
docker run -p 8000:8000 echosense-ml
```

## 🔍 Debugging

### API Debugging
- Use **Visual Studio debugger** or **VS Code debugger**
- Set breakpoints in controllers and services
- Check **Entity Framework logs** for database issues
- Monitor **HTTP traffic** with Fiddler or browser dev tools

### ML Service Debugging
- Use **Python debugger** (pdb) or **VS Code Python debugger**
- Check **TensorFlow logs** for model loading issues
- Test **audio processing** with sample files
- Validate **API responses** with Postman or curl

### Mobile Debugging
- Use **Visual Studio Mobile debugger**
- Check **device logs** in Android Studio or Xcode
- Test **API connectivity** with network debugger
- Validate **audio recording** with device microphone tests

## 📊 Performance Monitoring

### API Performance
- Monitor **response times** in Swagger UI
- Check **database query performance** with EF Core logging
- Watch **memory usage** during file uploads
- Profile **PDF generation** times

### ML Performance
- Track **model loading times** (first request ~30s)
- Monitor **classification times** (~1-2s per audio file)
- Check **memory usage** (~500MB for YAMNet)
- Validate **audio preprocessing** efficiency

## 🚨 Troubleshooting

### Common Issues

#### Database Connection
```bash
# Check PostgreSQL is running
pg_ctl status

# Test connection
psql -h localhost -U postgres -d echosense_dev
```

#### ML Service Not Starting
```bash
# Check Python dependencies
pip list | grep tensorflow

# Test model download
python -c "import tensorflow_hub as hub; hub.load('https://tfhub.dev/google/yamnet/1')"
```

#### Mobile Build Errors
```bash
# Clean and rebuild
dotnet clean
dotnet restore
dotnet build
```

#### Audio Recording Issues
- Check **microphone permissions** in device settings
- Ensure **physical device testing** (not emulator)
- Validate **audio format support** (WAV, MP3, M4A)
- Test **file upload** with small sample files

### Getting Help
1. **Check logs** in console output
2. **Review API documentation** at /swagger endpoint
3. **Test individual components** in isolation
4. **Create minimal reproduction** cases
5. **Check GitHub Issues** for known problems

## 🎯 Next Steps

### Immediate Improvements
1. **Add unit tests** for all services
2. **Implement caching** with Redis
3. **Add rate limiting** for API endpoints  
4. **Improve error handling** throughout the application
5. **Add health checks** for all services

### Advanced Features
1. **Real-time notifications** with SignalR
2. **Background job processing** with Hangfire
3. **Advanced analytics** dashboard with charts
4. **Multi-language support** for international use
5. **Push notifications** for mobile app

### Security Enhancements
1. **API key authentication** for service-to-service calls
2. **File upload validation** and virus scanning
3. **Audit logging** for all user actions
4. **Data encryption** at rest and in transit
5. **HTTPS enforcement** in production

Happy coding! 🎉