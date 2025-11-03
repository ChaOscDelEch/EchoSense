"""
Test script for EchoSense ML Service
"""

import requests
import base64
import json
import numpy as np
import soundfile as sf
from pathlib import Path

def create_test_audio():
    """Create a simple test audio file"""
    # Generate 2 seconds of sine wave (440 Hz - A note)
    sample_rate = 16000
    duration = 2.0
    frequency = 440.0
    
    t = np.linspace(0, duration, int(sample_rate * duration))
    waveform = 0.3 * np.sin(2 * np.pi * frequency * t)
    
    # Save to temporary file
    test_file = "test_audio.wav"
    sf.write(test_file, waveform, sample_rate)
    return test_file

def test_health_check():
    """Test the health check endpoint"""
    try:
        response = requests.get("http://localhost:8000/")
        print("Health Check Response:")
        print(json.dumps(response.json(), indent=2))
        return response.status_code == 200
    except requests.exceptions.ConnectionError:
        print("❌ Could not connect to ML service. Make sure it's running on port 8000.")
        return False

def test_classification():
    """Test audio classification"""
    
    # Create test audio
    test_file = create_test_audio()
    
    try:
        # Read and encode audio
        with open(test_file, "rb") as f:
            audio_data = f.read()
        
        audio_b64 = base64.b64encode(audio_data).decode()
        
        # Prepare request
        payload = {
            "audio_data": audio_b64,
            "sample_rate": 16000,
            "format": "wav"
        }
        
        # Send request
        response = requests.post(
            "http://localhost:8000/classify",
            json=payload,
            headers={"Content-Type": "application/json"}
        )
        
        if response.status_code == 200:
            result = response.json()
            print("\n🎵 Classification Result:")
            print(f"Prediction: {result['prediction']}")
            print(f"Confidence: {result['confidence']:.2%}")
            print(f"Model Version: {result['model_version']}")
            print(f"Processed At: {result['processed_at']}")
            
            print("\nAll Predictions:")
            for category, score in result['all_predictions'].items():
                print(f"  {category}: {score:.2%}")
            
            return True
        else:
            print(f"❌ Classification failed: {response.status_code}")
            print(response.text)
            return False
            
    except Exception as e:
        print(f"❌ Error during classification test: {e}")
        return False
    
    finally:
        # Clean up
        Path(test_file).unlink(missing_ok=True)

def test_file_upload():
    """Test file upload classification"""
    
    # Create test audio
    test_file = create_test_audio()
    
    try:
        with open(test_file, "rb") as f:
            files = {"file": (test_file, f, "audio/wav")}
            response = requests.post(
                "http://localhost:8000/classify-file",
                files=files
            )
        
        if response.status_code == 200:
            result = response.json()
            print("\n📁 File Upload Classification Result:")
            print(f"Prediction: {result['prediction']}")
            print(f"Confidence: {result['confidence']:.2%}")
            return True
        else:
            print(f"❌ File upload classification failed: {response.status_code}")
            print(response.text)
            return False
            
    except Exception as e:
        print(f"❌ Error during file upload test: {e}")
        return False
    
    finally:
        # Clean up
        Path(test_file).unlink(missing_ok=True)

def test_models_endpoint():
    """Test the models listing endpoint"""
    try:
        response = requests.get("http://localhost:8000/models")
        if response.status_code == 200:
            models = response.json()
            print("\n🤖 Available Models:")
            print(json.dumps(models, indent=2))
            return True
        else:
            print(f"❌ Models endpoint failed: {response.status_code}")
            return False
    except Exception as e:
        print(f"❌ Error testing models endpoint: {e}")
        return False

def main():
    """Run all tests"""
    print("🔬 Testing EchoSense ML Service\n")
    
    tests = [
        ("Health Check", test_health_check),
        ("Audio Classification", test_classification),
        ("File Upload Classification", test_file_upload),
        ("Models Endpoint", test_models_endpoint)
    ]
    
    passed = 0
    total = len(tests)
    
    for test_name, test_func in tests:
        print(f"\n{'='*50}")
        print(f"Running: {test_name}")
        print('='*50)
        
        if test_func():
            print(f"✅ {test_name} PASSED")
            passed += 1
        else:
            print(f"❌ {test_name} FAILED")
    
    print(f"\n{'='*50}")
    print(f"Test Results: {passed}/{total} tests passed")
    print('='*50)
    
    if passed == total:
        print("🎉 All tests passed!")
    else:
        print("⚠️  Some tests failed. Check the ML service.")

if __name__ == "__main__":
    main()