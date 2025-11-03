"""
EchoSense Legal Assistant - RAG-based chatbot for German tenant rights
"""

from fastapi import FastAPI, HTTPException
from pydantic import BaseModel
from typing import List, Dict, Optional
import logging
from datetime import datetime

# This would typically use a vector database like Weaviate, Pinecone, or ChromaDB
# For now, we'll create a simple in-memory knowledge base

app = FastAPI(
    title="EchoSense Legal Assistant",
    description="RAG-based chatbot for German tenant rights and noise complaint procedures",
    version="1.0.0"
)

# Configure logging
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

class LegalQuery(BaseModel):
    question: str
    context: Optional[str] = None
    language: str = "de"  # German by default

class LegalResponse(BaseModel):
    answer: str
    sources: List[str]
    confidence: float
    disclaimer: str
    timestamp: str

# Sample legal knowledge base (in production, this would be in a vector database)
LEGAL_KNOWLEDGE: Dict[str, Dict[str, str]] = {
    "noise_complaints": {
        "content": """
        In Deutschland haben Mieter das Recht auf eine ruhige Wohnung. Lärmbelästigung kann verschiedene Formen annehmen:
        
        1. Ruhestörung durch Nachbarn (Musik, laute Gespräche)
        2. Baulärm (nur zu bestimmten Zeiten erlaubt)
        3. Gewerbelärm von nahegelegenen Betrieben
        
        Rechtliche Grundlagen:
        - BGB § 906: Immissionsschutz
        - BGB § 1004: Beseitigungs- und Unterlassungsanspruch
        - Mietrecht: Mietminderung bei erheblicher Lärmbelästigung möglich
        
        Vorgehen bei Lärmbelästigung:
        1. Dokumentation führen (Datum, Uhrzeit, Art des Lärms)
        2. Gespräch mit Verursacher suchen
        3. Vermieter informieren
        4. Bei anhaltenden Problemen: Rechtliche Schritte prüfen
        """,
        "sources": ["BGB § 906", "BGB § 1004", "Mietrecht", "Lärmschutzverordnung"]
    },
    "quiet_hours": {
        "content": """
        Ruhezeiten in Deutschland (Hausordnung und gesetzliche Regelungen):
        
        Nachtruhe: 22:00 - 06:00 Uhr
        - Absolute Ruhe in Wohngebieten
        - Zimmerlautstärke ist einzuhalten
        
        Mittagsruhe: 12:00 - 14:00 Uhr (regional unterschiedlich)
        - Nicht bundeseinheitlich geregelt
        - Oft in Hausordnungen festgelegt
        
        Sonn- und Feiertage:
        - Ganztags erhöhte Rücksichtnahme
        - Lärmintensive Arbeiten meist verboten
        
        Besondere Regelungen:
        - Rasenmähen nur zu bestimmten Zeiten
        - Musikinstrumente: Zimmerlautstärke erforderlich
        - Baulärm: Werktags 07:00-20:00 Uhr, samstags bis 17:00 Uhr
        """,
        "sources": ["Länderverordnungen", "Hausordnung", "Geräte- und Maschinenlärmschutzverordnung"]
    },
    "tenant_rights": {
        "content": """
        Mieterschutz bei Lärmbelästigung:
        
        Rechte des Mieters:
        1. Recht auf vertragsgemäße Nutzung der Mietsache
        2. Mietminderung bei erheblicher Beeinträchtigung (5-25% je nach Fall)
        3. Schadensersatzansprüche in besonderen Fällen
        4. Außerordentliche Kündigung bei schwerwiegenden Fällen
        
        Pflichten des Vermieters:
        1. Gewährleistung des vertragsgemäßen Gebrauchs
        2. Einschreiten gegen lärmende Nachbarn
        3. Durchsetzung der Hausordnung
        
        Beweislast:
        - Mieter muss Lärmbelästigung nachweisen
        - Lärmmessungen oder Zeugenaussagen erforderlich
        - Lärmprotokoll über mehrere Wochen empfohlen
        """,
        "sources": ["BGB § 535", "BGB § 536", "Mietrecht", "BGH-Urteile"]
    },
    "legal_steps": {
        "content": """
        Rechtliche Schritte bei Lärmbelästigung:
        
        1. Außergerichtliche Lösung:
        - Gespräch mit Störer
        - Schriftliche Abmahnung
        - Einschaltung des Vermieters
        - Mediation/Schlichtung
        
        2. Gerichtliche Schritte:
        - Unterlassungsklage (§ 1004 BGB)
        - Mietminderung durchsetzen
        - Schadensersatzklage
        - Ordnungswidrigkeitenverfahren
        
        3. Behördliche Hilfe:
        - Ordnungsamt kontaktieren
        - Lärmschutzbeauftragte einschalten
        - Polizei bei akuter Ruhestörung
        
        Kosten und Fristen:
        - Anwaltskosten: Je nach Streitwert
        - Gerichtskosten: Abhängig vom Verfahren
        - Verjährung: 3 Jahre (§ 195 BGB)
        """,
        "sources": ["ZPO", "BGB § 195", "Ordnungswidrigkeitengesetz", "Anwaltsvergütungsgesetz"]
    }
}

def search_knowledge_base(query: str) -> List[Dict]:
    """Simple keyword-based search (in production, use vector similarity)"""
    results = []
    query_lower = query.lower()
    
    keywords_map = {
        "lärm": ["noise_complaints", "quiet_hours"],
        "nachbarn": ["noise_complaints", "tenant_rights"],
        "ruhe": ["quiet_hours", "noise_complaints"],
        "miete": ["tenant_rights", "legal_steps"],
        "recht": ["tenant_rights", "legal_steps"],
        "klage": ["legal_steps"],
        "vermieter": ["tenant_rights"],
        "musik": ["noise_complaints", "quiet_hours"],
        "bau": ["noise_complaints", "quiet_hours"],
    }
    
    # Find relevant sections
    relevant_sections = set()
    for keyword, sections in keywords_map.items():
        if keyword in query_lower:
            relevant_sections.update(sections)
    
    # If no keywords matched, return most general sections
    if not relevant_sections:
        relevant_sections = {"noise_complaints", "tenant_rights"}
    
    for section_id in relevant_sections:
        if section_id in LEGAL_KNOWLEDGE:
            section = LEGAL_KNOWLEDGE[section_id]
            results.append({
                "id": section_id,
                "content": section["content"],
                "sources": section["sources"],
                "relevance": 0.8  # Mock relevance score
            })
    
    return results

def generate_answer(query: str, context_docs: List[Dict]) -> str:
    """Generate answer based on retrieved documents"""
    
    # Simple template-based answer generation
    # In production, use an LLM or more sophisticated NLG
    
    if not context_docs:
        return "Entschuldigung, ich konnte keine relevanten Informationen zu Ihrer Frage finden."
    
    answer_parts = []
    
    # Extract key information from relevant documents
    for doc in context_docs[:2]:  # Use top 2 documents
        content = doc["content"].strip()
        # Take first few sentences as summary
        sentences = content.split('\n')[:3]
        summary = '\n'.join(s.strip() for s in sentences if s.strip())
        answer_parts.append(summary)
    
    # Combine and format
    answer = "\n\n".join(answer_parts)
    
    # Add specific guidance based on query type
    query_lower = query.lower()
    if "was" in query_lower and ("tun" in query_lower or "machen" in query_lower):
        answer += "\n\nEmpfohlenes Vorgehen:\n1. Dokumentieren Sie alle Lärmvorfälle\n2. Sprechen Sie zunächst mit den Verursachern\n3. Informieren Sie Ihren Vermieter schriftlich\n4. Bei anhaltenden Problemen rechtliche Beratung suchen"
    
    return answer

@app.get("/", response_model=dict)
async def health_check():
    """Health check endpoint"""
    return {
        "status": "healthy",
        "service": "EchoSense Legal Assistant",
        "version": "1.0.0",
        "timestamp": datetime.utcnow().isoformat()
    }

@app.post("/ask", response_model=LegalResponse)
async def ask_legal_question(query: LegalQuery):
    """Answer legal questions about German tenant rights and noise complaints"""
    
    try:
        # Search knowledge base
        relevant_docs = search_knowledge_base(query.question)
        
        # Generate answer
        answer = generate_answer(query.question, relevant_docs)
        
        # Collect sources
        sources = []
        for doc in relevant_docs:
            sources.extend(doc["sources"])
        sources = list(set(sources))  # Remove duplicates
        
        # Calculate confidence (mock implementation)
        confidence = 0.85 if relevant_docs else 0.3
        
        # Legal disclaimer
        disclaimer = """
        WICHTIGER HINWEIS: Diese Informationen dienen nur der allgemeinen Orientierung und 
        stellen keine Rechtsberatung dar. Für spezifische rechtliche Fragen wenden Sie sich 
        bitte an einen qualifizierten Rechtsanwalt oder eine Mieterberatung.
        """
        
        return LegalResponse(
            answer=answer,
            sources=sources,
            confidence=confidence,
            disclaimer=disclaimer.strip(),
            timestamp=datetime.utcnow().isoformat()
        )
        
    except Exception as e:
        logger.error(f"Error processing legal query: {e}")
        raise HTTPException(
            status_code=500,
            detail="Fehler bei der Bearbeitung Ihrer Anfrage"
        )

@app.get("/topics", response_model=List[dict])
async def get_available_topics():
    """Get list of available legal topics"""
    
    topics = []
    for topic_id, topic_data in LEGAL_KNOWLEDGE.items():
        # Extract topic title from content
        lines = topic_data["content"].strip().split('\n')
        title = lines[0].strip() if lines else topic_id.replace('_', ' ').title()
        
        topics.append({
            "id": topic_id,
            "title": title,
            "sources": topic_data["sources"]
        })
    
    return topics

@app.get("/sources", response_model=List[str])
async def get_legal_sources():
    """Get list of all legal sources used"""
    
    all_sources = set()
    for topic_data in LEGAL_KNOWLEDGE.values():
        all_sources.update(topic_data["sources"])
    
    return sorted(list(all_sources))

# Example questions for testing
EXAMPLE_QUESTIONS = [
    "Was kann ich gegen laute Musik vom Nachbarn tun?",
    "Welche Ruhezeiten gelten in Deutschland?",
    "Kann ich die Miete wegen Lärm mindern?",
    "Wie dokumentiere ich Lärmbelästigung richtig?",
    "Wann darf ich das Ordnungsamt kontaktieren?",
    "Welche Rechte habe ich als Mieter bei Baulärm?"
]

@app.get("/examples", response_model=List[str])
async def get_example_questions():
    """Get example questions for the legal assistant"""
    return EXAMPLE_QUESTIONS

if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="0.0.0.0", port=8001)