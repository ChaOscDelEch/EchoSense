from fastapi import FastAPI, HTTPException, UploadFile, File
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel
import base64
import numpy as np
import librosa
import tensorflow as tf
import tensorflow_hub as hub
import logging
from typing import Dict, Optional
import io
import tempfile
import os
from datetime import datetime

# Configure logging
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

app = FastAPI(
    title="EchoSense ML Service",
    description="Audio classification microservice for noise event detection",
    version="1.0.0"
)

# CORS middleware
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],  # Configure appropriately for production
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Global model variable
yamnet_model = None
class_names = None

class AudioClassificationRequest(BaseModel):
    audio_data: str  # Base64 encoded audio
    sample_rate: int = 16000
    format: str = "wav"

class AudioClassificationResponse(BaseModel):
    prediction: str
    confidence: float
    all_predictions: Dict[str, float]
    model_version: str
    processed_at: str

class HealthResponse(BaseModel):
    status: str
    model_loaded: bool
    timestamp: str

@app.on_event("startup")
async def load_model():
    """Load YAMNet model on startup"""
    global yamnet_model, class_names
    
    try:
        logger.info("Loading YAMNet model...")
        
        # Load YAMNet from TensorFlow Hub
        yamnet_model = hub.load('https://tfhub.dev/google/yamnet/1')
        
        # Load class names
        class_map_path = yamnet_model.class_map_path().numpy()
        class_names = []
        
        with tf.io.gfile.GFile(class_map_path) as csvfile:
            import csv
            reader = csv.DictReader(csvfile)
            for row in reader:
                class_names.append(row['display_name'])
        
        logger.info(f"Model loaded successfully with {len(class_names)} classes")
        
    except Exception as e:
        logger.error(f"Failed to load model: {e}")
        # Use fallback dummy model for development
        yamnet_model = None
        class_names = ['Unknown', 'Music', 'Speech', 'Traffic', 'Construction', 'Dog bark', 'Siren']

def preprocess_audio(audio_data: np.ndarray, sample_rate: int = 16000) -> np.ndarray:
    """Preprocess audio data for YAMNet"""
    
    # Convert to mono if stereo
    if len(audio_data.shape) > 1:
        audio_data = np.mean(audio_data, axis=1)
    
    # Resample to 16kHz if needed
    if sample_rate != 16000:
        audio_data = librosa.resample(audio_data, orig_sr=sample_rate, target_sr=16000)
    
    # Normalize audio
    audio_data = audio_data.astype(np.float32)
    
    # Ensure audio is the right length (at least 0.975 seconds for YAMNet)
    min_length = int(0.975 * 16000)
    if len(audio_data) < min_length:
        # Pad with zeros
        audio_data = np.pad(audio_data, (0, min_length - len(audio_data)))
    
    return audio_data

def classify_audio_yamnet(waveform: np.ndarray) -> Dict[str, float]:
    """Classify audio using YAMNet model"""
    
    if yamnet_model is None:
        # Fallback classification for development
        return {
            'Unknown': 0.8,
            'Music': 0.1,
            'Speech': 0.05,
            'Traffic': 0.03,
            'Construction': 0.02
        }
    
    try:
        # Run inference
        scores, embeddings, spectrogram = yamnet_model(waveform)
        
        # Get mean scores across time
        mean_scores = np.mean(scores, axis=0)
        
        # Create class predictions dictionary
        predictions = {}
        top_indices = np.argsort(mean_scores)[-10:][::-1]  # Top 10 classes
        
        for i in top_indices:
            class_name = class_names[i] if i < len(class_names) else f"Class_{i}"
            confidence = float(mean_scores[i])
            predictions[class_name] = confidence
        
        return predictions
        
    except Exception as e:
        logger.error(f"Error during YAMNet classification: {e}")
        # Return fallback
        return {'Error': 1.0}

def map_to_noise_categories(predictions: Dict[str, float]) -> Dict[str, float]:
    """Map YAMNet classes to our noise categories"""
    
    noise_mapping = {
        'Music': ['Music', 'Musical instrument', 'Singing', 'Piano', 'Guitar', 'Drum'],
        'Speech': ['Speech', 'Conversation', 'Narration', 'Shouting', 'Screaming'],
        'Traffic': ['Traffic', 'Vehicle', 'Car', 'Truck', 'Bus', 'Motor vehicle', 'Engine'],
        'Construction': ['Construction', 'Hammer', 'Drilling', 'Power tool', 'Sawing'],
        'Animal': ['Dog', 'Cat', 'Bird', 'Animal', 'Bark', 'Meow', 'Chirp'],
        'Impact': ['Bang', 'Thump', 'Slam', 'Door slam', 'Impact'],
        'Machinery': ['Machine', 'Motor', 'Electric motor', 'Air conditioning'],
        'Siren': ['Siren', 'Emergency vehicle', 'Alarm', 'Smoke detector']
    }
    
    category_scores = {}
    
    for category, keywords in noise_mapping.items():
        score = 0.0
        for pred_class, confidence in predictions.items():
            for keyword in keywords:
                if keyword.lower() in pred_class.lower():
                    score = max(score, confidence)
        category_scores[category] = score
    
    # Add 'Other' category for unmatched sounds
    max_category_score = max(category_scores.values()) if category_scores else 0.0
    if max_category_score < 0.3:  # If no strong match
        category_scores['Other'] = 1.0 - max_category_score
    
    return category_scores

@app.get("/", response_model=HealthResponse)
async def health_check():
    """Health check endpoint"""
    return HealthResponse(
        status="healthy",
        model_loaded=yamnet_model is not None,
        timestamp=datetime.utcnow().isoformat()
    )

@app.post("/classify", response_model=AudioClassificationResponse)
async def classify_audio(request: AudioClassificationRequest):
    """Classify audio from base64 encoded data"""
    
    try:
        # Decode base64 audio data
        audio_bytes = base64.b64decode(request.audio_data)
        
        # Load audio data
        with tempfile.NamedTemporaryFile(suffix=f".{request.format}") as temp_file:
            temp_file.write(audio_bytes)
            temp_file.flush()
            
            # Load with librosa
            waveform, sr = librosa.load(temp_file.name, sr=request.sample_rate)
        
        # Preprocess audio
        processed_audio = preprocess_audio(waveform, sr)
        
        # Classify with YAMNet
        raw_predictions = classify_audio_yamnet(processed_audio)
        
        # Map to our noise categories
        noise_predictions = map_to_noise_categories(raw_predictions)
        
        # Get top prediction
        if noise_predictions:
            top_class = max(noise_predictions, key=noise_predictions.get)
            confidence = noise_predictions[top_class]
        else:
            top_class = "Unknown"
            confidence = 0.0
        
        return AudioClassificationResponse(
            prediction=top_class,
            confidence=confidence,
            all_predictions=noise_predictions,
            model_version="yamnet-v1.0",
            processed_at=datetime.utcnow().isoformat()
        )
        
    except Exception as e:
        logger.error(f"Classification error: {e}")
        raise HTTPException(
            status_code=500, 
            detail=f"Classification failed: {str(e)}"
        )

@app.post("/classify-file")
async def classify_audio_file(file: UploadFile = File(...)):
    """Classify audio from uploaded file"""
    
    try:
        # Read file content
        audio_bytes = await file.read()
        
        # Load audio data
        with tempfile.NamedTemporaryFile(suffix=".wav") as temp_file:
            temp_file.write(audio_bytes)
            temp_file.flush()
            
            # Load with librosa
            waveform, sr = librosa.load(temp_file.name, sr=16000)
        
        # Preprocess audio
        processed_audio = preprocess_audio(waveform, sr)
        
        # Classify with YAMNet
        raw_predictions = classify_audio_yamnet(processed_audio)
        
        # Map to our noise categories
        noise_predictions = map_to_noise_categories(raw_predictions)
        
        # Get top prediction
        if noise_predictions:
            top_class = max(noise_predictions, key=noise_predictions.get)
            confidence = noise_predictions[top_class]
        else:
            top_class = "Unknown"
            confidence = 0.0
        
        return AudioClassificationResponse(
            prediction=top_class,
            confidence=confidence,
            all_predictions=noise_predictions,
            model_version="yamnet-v1.0",
            processed_at=datetime.utcnow().isoformat()
        )
        
    except Exception as e:
        logger.error(f"File classification error: {e}")
        raise HTTPException(
            status_code=500,
            detail=f"File classification failed: {str(e)}"
        )

@app.get("/models")
async def list_models():
    """List available models"""
    return {
        "models": [
            {
                "name": "yamnet",
                "version": "1.0",
                "description": "Google YAMNet audio event classifier",
                "loaded": yamnet_model is not None
            }
        ]
    }

if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="0.0.0.0", port=8000)