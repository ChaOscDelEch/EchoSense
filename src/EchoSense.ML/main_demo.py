from fastapi import FastAPI, HTTPException, UploadFile, File
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel
import base64
import logging
from typing import Dict, Optional
import io
import tempfile
import os
from datetime import datetime
import random

# Import smart legal advice generator
from legal_advice_generator import get_legal_advice_for_noise

# Configure logging
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

app = FastAPI(
    title="EchoSense ML Service - Demo Version",
    description="Audio classification microservice for noise event detection (Demo Mode)",
    version="1.0.0-demo"
)

# CORS middleware
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],  # Configure appropriately for production
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

class AudioAnalysisResult(BaseModel):
    classification: str
    confidence: float
    noise_type: str
    decibel_estimate: Optional[float]
    timestamp: str
    file_info: Dict[str, str]

class LegalAdviceRequest(BaseModel):
    noise_type: str
    time_of_day: str
    duration_minutes: int
    location_type: str = "residential"
    previous_complaints: int = 0

class LegalAdviceResponse(BaseModel):
    advice: str
    legal_basis: str
    next_steps: str
    urgency_level: str
    tenant_rights: str
    estimated_case_strength: str

# Demo noise types and their characteristics
DEMO_NOISE_TYPES = {
    "construction": {"typical_db": 85, "legal_hours": "08:00-18:00 weekdays"},
    "music": {"typical_db": 75, "legal_hours": "08:00-22:00"},
    "traffic": {"typical_db": 70, "legal_hours": "24/7 (limited options)"},
    "barking": {"typical_db": 60, "legal_hours": "08:00-22:00"},
    "machinery": {"typical_db": 80, "legal_hours": "08:00-18:00 weekdays"},
    "voices": {"typical_db": 65, "legal_hours": "08:00-22:00"}
}

@app.get("/")
async def root():
    return {
        "message": "EchoSense ML Service - Demo Version",
        "status": "running",
        "version": "1.0.0-demo",
        "endpoints": {
            "audio_classification": "/classify-audio",
            "legal_advice": "/legal-advice",
            "health_check": "/health"
        }
    }

@app.get("/health")
async def health_check():
    return {
        "status": "healthy", 
        "timestamp": datetime.now().isoformat(),
        "service": "EchoSense ML",
        "mode": "demo"
    }

@app.post("/classify-audio", response_model=AudioAnalysisResult)
async def classify_audio(file: UploadFile = File(...)):
    """
    Demo audio classification - returns simulated results
    In production, this would use YAMNet or similar ML model
    """
    try:
        logger.info(f"Received audio file: {file.filename}")
        
        # Read file content for basic validation
        content = await file.read()
        file_size = len(content)
        
        # Demo: Randomly select a noise type for demonstration
        noise_types = list(DEMO_NOISE_TYPES.keys())
        detected_noise = random.choice(noise_types)
        noise_info = DEMO_NOISE_TYPES[detected_noise]
        
        # Simulate confidence based on "file quality"
        confidence = min(0.95, max(0.6, (file_size / 100000) * random.uniform(0.8, 1.0)))
        
        # Simulate decibel level
        base_db = noise_info["typical_db"]
        estimated_db = base_db + random.uniform(-10, 15)
        
        result = AudioAnalysisResult(
            classification=f"Noise detected: {detected_noise.title()}",
            confidence=round(confidence, 2),
            noise_type=detected_noise,
            decibel_estimate=round(estimated_db, 1),
            timestamp=datetime.now().isoformat(),
            file_info={
                "filename": file.filename,
                "size_bytes": str(file_size),
                "content_type": file.content_type or "audio/unknown"
            }
        )
        
        logger.info(f"Classification result: {result.classification} ({result.confidence})")
        return result
        
    except Exception as e:
        logger.error(f"Error processing audio: {str(e)}")
        raise HTTPException(status_code=500, detail=f"Audio processing failed: {str(e)}")

@app.post("/legal-advice", response_model=LegalAdviceResponse)
async def get_legal_advice(request: LegalAdviceRequest):
    """
    Get legal advice based on noise complaint details using smart context-aware analysis
    """
    try:
        logger.info(f"Legal advice request for {request.noise_type} at {request.time_of_day}")
        
        # Use the smart legal advice generator
        advice_result = get_legal_advice_for_noise(
            noise_type=request.noise_type,
            time_of_day=request.time_of_day,
            duration_minutes=request.duration_minutes,
            location_type=request.location_type,
            previous_complaints=request.previous_complaints
        )
        
        # Extract structured components from the comprehensive advice
        full_advice = advice_result.answer
        sources_text = ", ".join(advice_result.sources[:3]) if advice_result.sources else "BGB § 535, § 536"
        
        # Determine urgency from advice content
        if "NIGHT REST VIOLATION" in full_advice or "⚠️" in full_advice:
            urgency_level = "High"
        elif "NOON REST" in full_advice or request.previous_complaints >= 2:
            urgency_level = "Medium"
        else:
            urgency_level = "Low"
        
        # Calculate case strength
        base_strength = int(advice_result.confidence * 100)
        case_strength_pct = min(95, base_strength)
        
        return LegalAdviceResponse(
            advice=full_advice,
            legal_basis=sources_text,
            next_steps=advice_result.disclaimer,
            urgency_level=urgency_level,
            tenant_rights=f"Confidence: {advice_result.confidence:.0%} | See detailed analysis above",
            estimated_case_strength=f"{case_strength_pct}% with proper documentation"
        )
        
    except Exception as e:
        logger.error(f"Error getting legal advice: {str(e)}")
        # Fallback advice
        return LegalAdviceResponse(
            advice="Contact your landlord in writing about the noise disturbance. Document all incidents with dates and times.",
            legal_basis="German Civil Code (BGB) - Right to peaceful enjoyment",
            next_steps="1. Document the noise, 2. Contact landlord, 3. Consider mediation if needed",
            urgency_level="Medium",
            tenant_rights="Right to rent reduction for significant noise disturbance",
            estimated_case_strength="Moderate - depends on documentation and frequency"
        )

@app.get("/demo-info")
async def demo_info():
    """Information about the demo service"""
    return {
        "demo_mode": True,
        "message": "This is a demonstration version of the EchoSense ML service",
        "features": {
            "audio_classification": "Simulated results using random selection",
            "legal_advice": "Real German tenant law knowledge base",
            "noise_types": list(DEMO_NOISE_TYPES.keys())
        },
        "note": "Upload any audio file to test the classification endpoint",
        "legal_assistant": "Provides real legal advice based on German tenant rights"
    }

if __name__ == "__main__":
    import uvicorn
    print("🚀 Starting EchoSense ML Service (Demo Mode)")
    print("📋 Available endpoints:")
    print("   • http://localhost:8000 - Service info")
    print("   • http://localhost:8000/docs - API documentation")
    print("   • http://localhost:8000/classify-audio - Audio classification")
    print("   • http://localhost:8000/legal-advice - Legal assistance")
    print("   • http://localhost:8000/demo-info - Demo information")
    
    uvicorn.run(app, host="0.0.0.0", port=8000)