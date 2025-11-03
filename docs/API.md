# 🔌 API Documentation

Complete REST API reference for EchoSense backend services.

---

## 🌐 Base URLs

- **Development:** `http://localhost:5000` or `https://localhost:5001`
- **Production:** `https://api.echosense.de` *(future)*

---

## 🔐 Authentication

Most endpoints require authentication via JWT token.

### **Get Token**

**Endpoint:** `POST /api/auth/login`

**Request:**
```json
{
  "email": "user@example.com",
  "password": "Password123!"
}
```

**Response:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "email": "user@example.com",
  "expiresAt": "2025-11-04T15:00:00Z"
}
```

### **Using the Token**

Include in all subsequent requests:
```
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

---

## 📋 Endpoints

### **Authentication Endpoints**

#### **Login**

```http
POST /api/auth/login
```

**Request Body:**
```json
{
  "email": "string",
  "password": "string"
}
```

**Responses:**
- `200 OK` - Login successful, returns token
- `401 Unauthorized` - Invalid credentials
- `400 Bad Request` - Validation errors

---

#### **Register**

```http
POST /api/auth/register
```

**Request Body:**
```json
{
  "email": "string",
  "password": "string",
  "confirmPassword": "string"
}
```

**Validation:**
- Email: Valid email format
- Password: Min 8 chars, 1 uppercase, 1 number, 1 special char
- Passwords must match

**Responses:**
- `201 Created` - User registered successfully
- `400 Bad Request` - Validation errors or email already exists

---

### **Audio Endpoints**

#### **Upload Audio**

```http
POST /api/audio/upload
```

**Authentication:** Required

**Content-Type:** `multipart/form-data`

**Form Fields:**
- `file` (required): Audio file (WAV, MP3, OGG, M4A, FLAC)
- `location` (optional): String - e.g., "Berlin, Mitte"
- `incidentTime` (optional): DateTime ISO 8601
- `buildingType` (optional): String - "residential", "mixed-use", "commercial"

**Example Request (cURL):**
```bash
curl -X POST http://localhost:5000/api/audio/upload \
  -H "Authorization: Bearer {token}" \
  -F "file=@recording.wav" \
  -F "location=Berlin, Mitte" \
  -F "buildingType=residential"
```

**Response (200 OK):**
```json
{
  "audioFileId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "fileName": "recording.wav",
  "fileSizeBytes": 524288,
  "uploadedAt": "2025-11-03T14:30:00Z",
  "mlResult": {
    "classification": "Music detected",
    "confidence": 0.87,
    "noiseType": "music",
    "decibelEstimate": 75.3,
    "timestamp": "2025-11-03T14:30:05Z",
    "fileInfo": {
      "filename": "recording.wav",
      "size_bytes": "524288",
      "content_type": "audio/wav"
    }
  },
  "aiConversationId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "message": "Audio file uploaded successfully"
}
```

**Error Responses:**
- `400 Bad Request` - Invalid file type/size
- `403 Forbidden` - Rate limit exceeded
- `429 Too Many Requests` - Daily upload limit reached
- `503 Service Unavailable` - ML service down

---

#### **Get Analysis**

```http
GET /api/audio/{id}
```

**Authentication:** Required

**Path Parameters:**
- `id` (UUID): Audio file ID

**Response (200 OK):**
```json
{
  "audioFile": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "fileName": "recording.wav",
    "fileSizeBytes": 524288,
    "uploadedAt": "2025-11-03T14:30:00Z",
    "analyzedAt": "2025-11-03T14:30:10Z"
  },
  "mlResult": {
    "classification": "Music detected",
    "confidence": 0.87,
    "noiseType": "music",
    "decibelEstimate": 75.3
  },
  "aiResult": {
    "conversationId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
    "summary": "Basierend auf der Klassifizierung als Musik...",
    "generatedAt": "2025-11-03T14:30:10Z",
    "tokensUsed": 850
  }
}
```

**Error Responses:**
- `404 Not Found` - Audio file doesn't exist or not owned by user

---

#### **List Audio Files**

```http
GET /api/audio?page=1&pageSize=10
```

**Authentication:** Required

**Query Parameters:**
- `page` (optional, default: 1): Page number
- `pageSize` (optional, default: 10, max: 50): Items per page

**Response (200 OK):**
```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "fileName": "recording.wav",
      "fileSizeBytes": 524288,
      "uploadedAt": "2025-11-03T14:30:00Z",
      "noiseType": "music",
      "hasAiAnalysis": true
    }
  ],
  "totalCount": 23,
  "page": 1,
  "pageSize": 10,
  "totalPages": 3
}
```

---

#### **Download Audio**

```http
GET /api/audio/{id}/download
```

**Authentication:** Required

**Path Parameters:**
- `id` (UUID): Audio file ID

**Response (200 OK):**
- Content-Type: audio/wav (or original MIME type)
- Content-Disposition: attachment; filename="recording.wav"
- Binary audio data

**Error Responses:**
- `404 Not Found` - File doesn't exist or deleted

---

#### **Re-analyze Audio**

```http
POST /api/audio/{id}/re-analyze
```

**Authentication:** Required

**Path Parameters:**
- `id` (UUID): Audio file ID

**Purpose:** Regenerate AI analysis (useful if ML result was updated or you want fresh analysis)

**Response (200 OK):**
```json
{
  "conversationId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "summary": "Updated analysis...",
  "generatedAt": "2025-11-03T15:00:00Z"
}
```

---

#### **Delete Audio**

```http
DELETE /api/audio/{id}
```

**Authentication:** Required

**Path Parameters:**
- `id` (UUID): Audio file ID

**Note:** This is a soft delete. File is marked as deleted but retained for audit purposes.

**Response (204 No Content)**

---

#### **Check Upload Limit**

```http
GET /api/audio/upload-limit
```

**Authentication:** Required

**Response (200 OK):**
```json
{
  "canUpload": true,
  "remainingUploads": 3,
  "maxUploadsPerDay": 5,
  "resetTime": "2025-11-04T00:00:00Z",
  "message": "You can upload 3 more file(s) today"
}
```

---

### **AI Chat Endpoints**

#### **Send Message**

```http
POST /api/ai/chat
```

**Authentication:** Required

**Request Body:**
```json
{
  "conversationId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "message": "What are my rights if the noise continues?"
}
```

**Response (200 OK):**
```json
{
  "response": "Als Mieter haben Sie mehrere Rechte...",
  "tokensUsed": 450,
  "timestamp": "2025-11-03T14:35:00Z"
}
```

---

#### **Get Conversation**

```http
GET /api/ai/conversations/{id}
```

**Authentication:** Required

**Response (200 OK):**
```json
{
  "id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "audioFileId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "startedAt": "2025-11-03T14:30:00Z",
  "messageCount": 5,
  "messages": [
    {
      "role": "system",
      "content": "You are a German noise law expert...",
      "timestamp": "2025-11-03T14:30:00Z"
    },
    {
      "role": "assistant",
      "content": "Basierend auf der Klassifizierung...",
      "timestamp": "2025-11-03T14:30:10Z"
    }
  ]
}
```

---

## 🔄 Rate Limiting

### **Free Tier**
- **Audio Uploads:** 5 per day per user
- **API Calls:** 100 per minute per user
- **AI Messages:** 20 per day per user

### **Premium Tier** *(Future)*
- Audio Uploads: 50 per day
- API Calls: 1000 per minute
- AI Messages: Unlimited

### **Rate Limit Headers**

All responses include:
```
X-RateLimit-Limit: 5
X-RateLimit-Remaining: 3
X-RateLimit-Reset: 1699123456
```

---

## ❌ Error Responses

### **Standard Error Format**

```json
{
  "error": "ValidationError",
  "message": "File type not supported",
  "statusCode": 400,
  "details": {
    "allowedTypes": ["WAV", "MP3", "OGG", "M4A", "FLAC"]
  }
}
```

### **HTTP Status Codes**

- `200 OK` - Success
- `201 Created` - Resource created
- `204 No Content` - Success, no response body
- `400 Bad Request` - Validation error
- `401 Unauthorized` - Missing/invalid token
- `403 Forbidden` - Insufficient permissions
- `404 Not Found` - Resource doesn't exist
- `429 Too Many Requests` - Rate limit exceeded
- `500 Internal Server Error` - Server error
- `503 Service Unavailable` - Dependency unavailable (e.g., ML service)

---

## 📊 ML Service API

The Python ML service has its own API (called internally by the main API).

### **Classify Audio**

```http
POST http://localhost:8000/classify-audio
```

**Content-Type:** `multipart/form-data`

**Form Fields:**
- `file`: Audio file

**Response:**
```json
{
  "classification": "Music detected",
  "confidence": 0.87,
  "noise_type": "music",
  "decibel_estimate": 75.3,
  "timestamp": "2025-11-03T14:30:05Z",
  "file_info": {
    "filename": "recording.wav",
    "size_bytes": "524288",
    "content_type": "audio/wav"
  }
}
```

### **Health Check**

```http
GET http://localhost:8000/health
```

**Response:**
```json
{
  "status": "healthy",
  "timestamp": "2025-11-03T14:30:00Z",
  "service": "EchoSense ML",
  "mode": "demo"
}
```

---

## 🧪 Testing the API

### **Using cURL**

```bash
# Login
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"test@echosense.de","password":"Test123!"}'

# Upload audio (save token from login)
curl -X POST http://localhost:5000/api/audio/upload \
  -H "Authorization: Bearer {your-token}" \
  -F "file=@recording.wav" \
  -F "location=Berlin" \
  -F "buildingType=residential"
```

### **Using Swagger UI**

1. Run the API: `cd src/EchoSense.Api && dotnet run`
2. Open: `http://localhost:5000/swagger`
3. Click "Authorize" button
4. Login to get token
5. Enter token in format: `Bearer {token}`
6. Try endpoints interactively

### **Using Postman**

Import the Postman collection: `docs/EchoSense.postman_collection.json` *(coming soon)*

---

## 📞 Support

- **Issues:** [GitHub Issues](https://github.com/yourusername/echosense/issues)
- **Discussions:** [GitHub Discussions](https://github.com/yourusername/echosense/discussions)

---

*Last updated: November 3, 2025*
