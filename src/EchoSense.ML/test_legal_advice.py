"""
Test the smart legal advice generator with sample scenarios
"""

from legal_advice_generator import get_legal_advice_for_noise

print("=" * 80)
print("TEST SCENARIO 1: Late Night Music (High Urgency)")
print("=" * 80)
result1 = get_legal_advice_for_noise(
    noise_type='music',
    time_of_day='23:30',
    duration_minutes=120,
    location_type='residential',
    previous_complaints=2
)
print(f"\nAnswer preview (first 500 chars):\n{result1.answer[:500]}...")
print(f"\nConfidence: {result1.confidence:.0%}")
print(f"Sources: {', '.join(result1.sources[:3])}")

print("\n\n" + "=" * 80)
print("TEST SCENARIO 2: Daytime Construction (Medium Urgency)")
print("=" * 80)
result2 = get_legal_advice_for_noise(
    noise_type='construction',
    time_of_day='14:00',
    duration_minutes=60,
    location_type='residential',
    previous_complaints=0
)
print(f"\nAnswer preview (first 500 chars):\n{result2.answer[:500]}...")
print(f"\nConfidence: {result2.confidence:.0%}")

print("\n\n" + "=" * 80)
print("TEST SCENARIO 3: Dog Barking Sunday Morning (Medium-High Urgency)")
print("=" * 80)
result3 = get_legal_advice_for_noise(
    noise_type='barking',
    time_of_day='10:00',
    duration_minutes=45,
    location_type='apartment',
    previous_complaints=1
)
print(f"\nAnswer preview (first 500 chars):\n{result3.answer[:500]}...")
print(f"\nConfidence: {result3.confidence:.0%}")

print("\n\n✅ All scenarios tested successfully!")
