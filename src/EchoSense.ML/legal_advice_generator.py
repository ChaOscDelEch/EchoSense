"""
Smart Context-Aware Legal Advice Generator
Provides personalized legal guidance based on German tenant rights law
"""

from datetime import datetime
from typing import Dict, List, Tuple
import logging

logger = logging.getLogger(__name__)


class LegalAdviceResult:
    """Result object for legal advice"""
    def __init__(
        self,
        answer: str,
        sources: List[str],
        confidence: float,
        disclaimer: str
    ):
        self.answer = answer
        self.sources = sources
        self.confidence = confidence
        self.disclaimer = disclaimer


def determine_urgency_level(
    noise_type: str,
    time_of_day: str,
    duration_minutes: int,
    previous_complaints: int
) -> Tuple[str, int]:
    """
    Determine urgency level based on context
    Returns: (urgency_level, priority_score)
    """
    priority_score = 0
    
    # Time-based urgency (night violations are most serious)
    try:
        hour = int(time_of_day.split(':')[0])
        
        # Night rest violation (22:00 - 06:00) = HIGH urgency
        if hour >= 22 or hour < 6:
            priority_score += 40
        # Noon rest (regional, 13:00-15:00) = MEDIUM urgency
        elif 13 <= hour < 15:
            priority_score += 20
        # Normal hours = LOW urgency base
        else:
            priority_score += 5
    except:
        priority_score += 10  # Default if time parsing fails
    
    # Noise type severity
    noise_severity = {
        'music': 25,
        'machinery': 25,
        'construction': 20,
        'voices': 15,
        'traffic': 10,
        'barking': 15
    }
    priority_score += noise_severity.get(noise_type.lower(), 15)
    
    # Duration impact
    if duration_minutes > 120:  # Over 2 hours
        priority_score += 20
    elif duration_minutes > 60:  # Over 1 hour
        priority_score += 10
    elif duration_minutes > 30:  # Over 30 minutes
        priority_score += 5
    
    # Previous complaints (escalation factor)
    priority_score += min(previous_complaints * 10, 30)
    
    # Determine urgency level
    if priority_score >= 70:
        return "High", priority_score
    elif priority_score >= 40:
        return "Medium", priority_score
    else:
        return "Low", priority_score


def estimate_rent_reduction(
    urgency_level: str,
    duration_minutes: int,
    previous_complaints: int,
    is_night_violation: bool
) -> str:
    """Estimate potential rent reduction percentage"""
    
    if previous_complaints == 0:
        return "Not applicable for first incident - document before claiming reduction"
    
    if urgency_level == "High" or is_night_violation:
        if previous_complaints >= 3:
            return "15-25% (severe repeated violations)"
        elif previous_complaints >= 2:
            return "10-20% (regular violations)"
        else:
            return "5-15% (significant disturbance)"
    
    elif urgency_level == "Medium":
        if previous_complaints >= 3:
            return "10-15% (repeated moderate disturbances)"
        else:
            return "5-10% (moderate disturbance)"
    
    else:  # Low urgency
        if previous_complaints >= 5:
            return "5-10% (prolonged minor disturbances)"
        else:
            return "0-5% (minor disturbance)"


def generate_legal_basis(
    noise_type: str,
    is_night_violation: bool,
    is_sunday: bool
) -> str:
    """Generate relevant legal references"""
    
    basis_parts = []
    
    # Core tenant rights law
    basis_parts.append("BGB § 535: Landlord's duty to provide habitable premises")
    basis_parts.append("BGB § 536: Rent reduction for defects in habitability")
    
    # Noise-specific laws
    if is_night_violation:
        basis_parts.append("TA Lärm: Night rest 22:00-06:00 (40 dB(A) limit for residential)")
        basis_parts.append("House rules (Hausordnung): Mandatory night quiet hours")
    
    if noise_type in ['construction', 'machinery']:
        basis_parts.append("Geräte- und Maschinenlärmschutzverordnung: Equipment noise limits")
        basis_parts.append("TA Lärm: Daytime limit 55 dB(A) for residential areas")
    
    if noise_type == 'music':
        basis_parts.append("BGB § 1004: Right to cease and desist")
        basis_parts.append("Zimmerlautstärke requirement: Music must not be audible outside")
    
    if noise_type in ['barking', 'voices']:
        basis_parts.append("BGB § 1004: Protection from disturbances")
        basis_parts.append("Tierhaltung regulations: Pet owner liability")
    
    if is_sunday:
        basis_parts.append("Sunday and holiday rest: Enhanced consideration required")
        basis_parts.append("Regional Sunday rest ordinances")
    
    basis_parts.append("BGB § 906: Limits on neighbor disturbances")
    basis_parts.append("Immissionsschutzgesetz (BImSchG): Environmental protection")
    
    return "\n".join(f"• {item}" for item in basis_parts)


def generate_next_steps(
    urgency_level: str,
    noise_type: str,
    previous_complaints: int,
    is_night_violation: bool
) -> str:
    """Generate context-specific action steps"""
    
    steps = []
    
    # Step 1: Documentation (always first)
    steps.append(f"1. Document this incident precisely:")
    steps.append(f"   - Exact date and time")
    steps.append(f"   - Duration: {'{duration}'} minutes")
    steps.append(f"   - Type of noise: {noise_type.title()}")
    steps.append(f"   - Take photos/videos if possible")
    
    # Step 2: Initial contact
    if previous_complaints == 0:
        if noise_type in ['music', 'voices', 'barking']:
            steps.append(f"\n2. Friendly approach first:")
            steps.append(f"   - Speak politely with noise source")
            steps.append(f"   - Explain the disturbance")
            steps.append(f"   - Request consideration")
        else:
            steps.append(f"\n2. Initial contact:")
            steps.append(f"   - Contact responsible party")
            steps.append(f"   - Request noise reduction")
    else:
        steps.append(f"\n2. Formal escalation (you've complained {previous_complaints} time(s) before):")
        steps.append(f"   - Write certified letter to landlord (Einschreiben)")
        steps.append(f"   - Reference previous complaints")
        steps.append(f"   - Set 14-day deadline for action")
    
    # Step 3: Landlord involvement
    if previous_complaints < 2:
        steps.append(f"\n3. Inform your landlord in writing:")
        steps.append(f"   - Describe the disturbance")
        steps.append(f"   - Request intervention")
        steps.append(f"   - Keep copy for your records")
    else:
        steps.append(f"\n3. Consider rent reduction (Mietminderung):")
        steps.append(f"   - Calculate reduction amount")
        steps.append(f"   - Withhold from next rent payment")
        steps.append(f"   - Inform landlord in writing")
    
    # Step 4: Authorities
    if is_night_violation or urgency_level == "High":
        steps.append(f"\n4. Involve authorities:")
        steps.append(f"   - Call Ordnungsamt (Public Order Office): 115")
        steps.append(f"   - Request noise inspection")
        if is_night_violation:
            steps.append(f"   - Police for acute disturbances: 110 (non-emergency: 030-4664-[district])")
    elif previous_complaints >= 2:
        steps.append(f"\n4. Consider authority involvement:")
        steps.append(f"   - Ordnungsamt can inspect and issue fines")
        steps.append(f"   - Call 115 for public order office")
    
    # Step 5: Legal advice
    if previous_complaints >= 2 or urgency_level == "High":
        steps.append(f"\n5. Seek professional legal counsel:")
        steps.append(f"   - Berliner Mieterverein (Tenant Association): ~10€/month")
        steps.append(f"   - Provides legal advice and court representation")
        steps.append(f"   - Can send formal letters on your behalf")
    else:
        steps.append(f"\n5. If problems persist:")
        steps.append(f"   - Join Berliner Mieterverein for legal support")
        steps.append(f"   - Continue documenting all incidents")
        steps.append(f"   - Keep noise diary for minimum 2 weeks")
    
    # Step 6: Legal action (if severe)
    if previous_complaints >= 3:
        steps.append(f"\n6. Legal action options:")
        steps.append(f"   - Unterlassungsklage (injunction) - BGB § 1004")
        steps.append(f"   - Formalize rent reduction in court")
        steps.append(f"   - Consider extraordinary termination if severe")
    
    return "\n".join(steps)


def generate_tenant_rights_summary(
    noise_type: str,
    urgency_level: str,
    previous_complaints: int,
    is_night_violation: bool,
    rent_reduction_estimate: str
) -> str:
    """Generate summary of tenant rights"""
    
    rights = []
    
    rights.append("Your Rights as a Tenant:")
    rights.append(f"\n✓ Right to peaceful enjoyment of rental property (BGB § 535)")
    
    if previous_complaints > 0:
        rights.append(f"✓ Right to rent reduction (Mietminderung):")
        rights.append(f"  - Estimated reduction: {rent_reduction_estimate}")
        rights.append(f"  - Can be applied retroactively from first complaint")
    
    rights.append(f"\n✓ Landlord's obligations:")
    rights.append(f"  - Must ensure peaceful living conditions")
    rights.append(f"  - Must enforce house rules against disruptive tenants")
    rights.append(f"  - Must take action within reasonable timeframe")
    
    if is_night_violation:
        rights.append(f"\n✓ Night rest protection (22:00-06:00):")
        rights.append(f"  - Absolute quiet required in residential areas")
        rights.append(f"  - Zimmerlautstärke (room volume) must be maintained")
        rights.append(f"  - Right to call police for acute violations")
    
    if previous_complaints >= 3:
        rights.append(f"\n✓ Escalation rights (after repeated violations):")
        rights.append(f"  - Can file injunction (Unterlassungsklage)")
        rights.append(f"  - May claim damages in severe cases")
        rights.append(f"  - Potential grounds for extraordinary termination")
    
    rights.append(f"\n✓ Evidence and documentation:")
    rights.append(f"  - Your noise diary is valid evidence")
    rights.append(f"  - Witness statements strengthen your case")
    rights.append(f"  - Professional noise measurements (optional but strong)")
    
    return "\n".join(rights)


def get_legal_advice_for_noise(
    noise_type: str,
    time_of_day: str,
    duration_minutes: int,
    location_type: str = "residential",
    previous_complaints: int = 0
) -> LegalAdviceResult:
    """
    Main function to generate comprehensive legal advice
    
    Args:
        noise_type: Type of noise (music, construction, traffic, etc.)
        time_of_day: Time in HH:MM format
        duration_minutes: How long the disturbance lasted
        location_type: Building type (residential, mixed-use, commercial)
        previous_complaints: Number of previous complaints filed
    
    Returns:
        LegalAdviceResult with comprehensive legal guidance
    """
    
    try:
        # Parse time to check for violations
        hour = int(time_of_day.split(':')[0]) if time_of_day else 12
        is_night_violation = hour >= 22 or hour < 6
        is_noon_rest = 13 <= hour < 15
        
        # Check if it's Sunday (simplified - in production check actual date)
        is_sunday = False  # Would check datetime.now().weekday() == 6
        
        # Determine urgency
        urgency_level, priority_score = determine_urgency_level(
            noise_type, time_of_day, duration_minutes, previous_complaints
        )
        
        # Estimate rent reduction
        rent_reduction = estimate_rent_reduction(
            urgency_level, duration_minutes, previous_complaints, is_night_violation
        )
        
        # Build comprehensive advice
        advice_parts = []
        
        # Opening assessment
        if is_night_violation:
            advice_parts.append(
                f"⚠️ NIGHT REST VIOLATION: This {noise_type} disturbance at {time_of_day} "
                f"clearly violates German quiet hours (Ruhezeiten). Night rest is legally "
                f"protected from 22:00 to 06:00, and you have strong grounds for action."
            )
        elif is_noon_rest:
            advice_parts.append(
                f"📋 NOON REST PERIOD: This {noise_type} disturbance at {time_of_day} may "
                f"violate regional noon quiet hours (typically 13:00-15:00). Check your "
                f"house rules (Hausordnung) for specific regulations."
            )
        elif noise_type in ['construction', 'machinery']:
            advice_parts.append(
                f"🏗️ CONSTRUCTION/EQUIPMENT NOISE: This {noise_type} at {time_of_day} is "
                f"within permitted hours (weekdays 07:00-20:00, Saturdays 08:00-17:00), but "
                f"excessive volume or duration may still constitute a disturbance."
            )
        else:
            advice_parts.append(
                f"📢 NOISE DISTURBANCE: The {noise_type} at {time_of_day} lasting "
                f"{duration_minutes} minutes may constitute an actionable disturbance under "
                f"German rental law, depending on intensity and frequency."
            )
        
        # Context-specific analysis
        if location_type == "residential":
            advice_parts.append(
                f"\n🏘️ RESIDENTIAL AREA PROTECTION: Your building (Wohngebiet) has the "
                f"strictest noise limits under TA Lärm: 55 dB(A) during the day, 40 dB(A) "
                f"at night. Typical {noise_type} exceeds these limits."
            )
        
        # Previous complaints context
        if previous_complaints == 0:
            advice_parts.append(
                f"\n📝 FIRST INCIDENT: Document this thoroughly. A single incident may not "
                f"justify rent reduction, but establishes a pattern if repeated. Take the "
                f"friendly approach first if possible."
            )
        elif previous_complaints == 1:
            advice_parts.append(
                f"\n📝 SECOND COMPLAINT: This is your second complaint. Continue documentation "
                f"and escalate to formal written notice to your landlord. Rent reduction may "
                f"become justified if this continues."
            )
        elif previous_complaints >= 2:
            advice_parts.append(
                f"\n⚠️ REPEATED VIOLATIONS: This is complaint #{previous_complaints + 1}. You "
                f"now have strong grounds for rent reduction and potential legal action. "
                f"Your landlord has failed to resolve this ongoing disturbance."
            )
        
        # Combine advice
        advice = "\n".join(advice_parts)
        
        # Generate other sections
        legal_basis = generate_legal_basis(noise_type, is_night_violation, is_sunday)
        next_steps = generate_next_steps(urgency_level, noise_type, previous_complaints, is_night_violation)
        tenant_rights = generate_tenant_rights_summary(
            noise_type, urgency_level, previous_complaints, is_night_violation, rent_reduction
        )
        
        # Combine all parts for full answer
        full_answer = f"{advice}\n\n{'='*60}\n⚖️ LEGAL BASIS:\n{'='*60}\n{legal_basis}\n\n"
        full_answer += f"{'='*60}\n🚀 RECOMMENDED NEXT STEPS:\n{'='*60}\n{next_steps}\n\n"
        full_answer += f"{'='*60}\n💰 YOUR TENANT RIGHTS:\n{'='*60}\n{tenant_rights}\n\n"
        full_answer += f"{'='*60}\n📊 CASE EVALUATION:\n{'='*60}\n"
        full_answer += f"Urgency Level: {urgency_level.upper()}\n"
        full_answer += f"Priority Score: {priority_score}/100\n"
        full_answer += f"Estimated Rent Reduction: {rent_reduction}\n"
        full_answer += f"Success Probability: {min(95, 60 + previous_complaints * 10)}% with proper documentation"
        
        # Legal sources
        sources = [
            "TA Lärm (Technical Instructions on Noise Abatement)",
            "BGB § 535 (Landlord's obligations)",
            "BGB § 536 (Rent reduction for defects)",
            "BGB § 906 (Protection from neighbor disturbances)",
            "BGB § 1004 (Right to cease and desist)",
            "Immissionsschutzgesetz (BImSchG)",
            "Geräte- und Maschinenlärmschutzverordnung"
        ]
        
        # Confidence score
        confidence = 0.7 + (min(previous_complaints, 3) * 0.08)  # Higher confidence with more documentation
        if is_night_violation:
            confidence += 0.1  # Night violations are clear-cut
        
        disclaimer = (
            "⚠️ IMPORTANT LEGAL DISCLAIMER:\n"
            "This analysis is based on general German tenant law and provides educational "
            "information only. It does NOT constitute professional legal advice. Every case "
            "has unique circumstances that require professional evaluation.\n\n"
            "For specific legal advice:\n"
            "• Berliner Mieterverein: https://www.berliner-mieterverein.de (recommended!)\n"
            "• Qualified attorney (Rechtsanwalt) specialized in rental law\n"
            "• Consumer protection centers (Verbraucherzentrale)\n\n"
            "Always consult a legal professional before taking formal action or claiming "
            "rent reductions."
        )
        
        return LegalAdviceResult(
            answer=full_answer,
            sources=sources,
            confidence=confidence,
            disclaimer=disclaimer
        )
        
    except Exception as e:
        logger.error(f"Error generating legal advice: {e}")
        # Return fallback advice
        return LegalAdviceResult(
            answer="Error generating personalized advice. Please contact Berliner Mieterverein for professional guidance.",
            sources=["BGB § 535", "BGB § 536"],
            confidence=0.3,
            disclaimer="This is fallback advice. Seek professional legal counsel."
        )
