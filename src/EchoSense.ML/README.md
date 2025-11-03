# EchoSense ML Service

Audio classification microservice using Google's YAMNet model for sound event detection.

## Features

- **Audio Classification**: Classifies uploaded audio files into noise categories
- **YAMNet Integration**: Uses Google's pre-trained YAMNet model from TensorFlow Hub
- **Noise Category Mapping**: Maps YAMNet classes to EchoSense-specific noise categories
- **Multiple Input Formats**: Supports WAV, MP3, and other common audio formats
- **REST API**: FastAPI-based service with automatic documentation

## Supported Noise Categories

- **Music**: Musical instruments, singing, recorded music
- **Speech**: Conversation, shouting, narration
- **Traffic**: Vehicles, engines, road noise
- **Construction**: Power tools, drilling, hammering
- **Animal**: Dog barking, cat meowing, bird sounds
- **Impact**: Banging, slamming, impact noises
- **Machinery**: Motors, air conditioning, mechanical sounds
- **Siren**: Emergency vehicles, alarms
- **Other**: Unclassified or ambiguous sounds

## Installation

### Local Development

1. **Install Python dependencies**:
   ```bash
   pip install -r requirements.txt
   ```

2. **Run the service**:
   ```bash
   uvicorn main:app --reload --port 8000
   ```

3. **Test the service**:
   ```bash
   python test_service.py
   ```

### Docker

1. **Build the image**:
   ```bash
   docker build -t echosense-ml .
   ```

2. **Run the container**:
   ```bash
   docker run -p 8000:8000 echosense-ml
   ```

## API Endpoints

### Health Check
```
GET /
```

Returns service health status and model loading information.

### Classify Audio (Base64)
```
POST /classify
Content-Type: application/json

{
  "audio_data": "base64_encoded_audio",
  "sample_rate": 16000,
  "format": "wav"
}
```

### Classify Audio File
```
POST /classify-file
Content-Type: multipart/form-data

file: audio_file.wav
```

### List Models
```
GET /models
```

Returns information about loaded ML models.

## Response Format

```json
{
  "prediction": "Music",
  "confidence": 0.85,
  "all_predictions": {
    "Music": 0.85,
    "Speech": 0.10,
    "Other": 0.05
  },
  "model_version": "yamnet-v1.0",
  "processed_at": "2024-01-01T12:00:00.000Z"
}
```

## Model Information

- **Base Model**: Google YAMNet (Yet Another Mobile Network)
- **Input**: 16kHz mono audio, any duration
- **Output**: 521 AudioSet classes mapped to 8 noise categories
- **Performance**: Real-time classification on CPU

## Audio Processing Pipeline

1. **Format Conversion**: Convert input to 16kHz mono WAV
2. **Normalization**: Normalize audio amplitude
3. **Feature Extraction**: Compute log-mel spectrograms
4. **Classification**: Run YAMNet inference
5. **Category Mapping**: Map to EchoSense noise categories
6. **Confidence Scoring**: Calculate category-specific confidence scores

## Environment Variables

- `MODEL_CACHE_DIR`: Directory for caching downloaded models
- `LOG_LEVEL`: Logging level (DEBUG, INFO, WARNING, ERROR)
- `MAX_AUDIO_LENGTH`: Maximum audio duration in seconds (default: 300)

## Performance Considerations

- **First Request**: May take 10-30 seconds due to model download
- **Subsequent Requests**: ~1-2 seconds for typical audio clips
- **Memory Usage**: ~500MB when YAMNet is loaded
- **CPU Usage**: Optimized for CPU inference

## Development

### Model Updates

To use a different model or version:

1. Update the TensorFlow Hub URL in `main.py`
2. Modify the class mapping logic in `map_to_noise_categories()`
3. Update the model version string in responses

### Adding New Categories

1. Define new categories in `noise_mapping` dictionary
2. Add corresponding keywords for classification
3. Update API documentation and tests

### Testing

```bash
# Run all tests
python test_service.py

# Test specific endpoint
curl -X GET http://localhost:8000/

# Test with audio file
curl -X POST -F "file=@test.wav" http://localhost:8000/classify-file
```

## Troubleshooting

### Model Download Issues
- Ensure stable internet connection for TensorFlow Hub
- Check firewall settings for outbound HTTPS
- Use local model cache if offline

### Audio Processing Errors
- Verify audio format is supported by librosa
- Check file is not corrupted
- Ensure audio duration is reasonable (<5 minutes)

### Performance Issues
- Increase memory allocation for Docker
- Consider GPU deployment for high-throughput scenarios
- Monitor CPU usage during processing

## Production Deployment

### Scaling
- Use multiple service instances behind load balancer
- Consider GPU instances for higher throughput
- Implement model caching and warming strategies

### Monitoring
- Track response times and error rates
- Monitor memory usage and model loading times
- Log classification results for model improvement

### Security
- Validate file uploads and sizes
- Implement rate limiting
- Use HTTPS in production
- Sanitize file metadata