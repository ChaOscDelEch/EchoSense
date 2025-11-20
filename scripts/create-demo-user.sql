-- Create demo user for unauthenticated testing
INSERT OR IGNORE INTO Users (
    Id, 
    Name, 
    Email, 
    HashedPassword, 
    CreatedAt, 
    IsActive, 
    HasConsentedToPrivacyPolicy, 
    HasConsentedToAiProcessing, 
    DailyAudioUploadCount, 
    LastUploadResetDate,
    ConsentDate,
    AiProcessingConsentDate
) VALUES (
    '00000000-0000-0000-0000-000000000001',
    'Demo User',
    'demo@echosense.app',
    '',
    datetime('now'),
    1,
    1,
    1,
    0,
    datetime('now'),
    datetime('now'),
    datetime('now')
);

SELECT 'Demo user created successfully!' AS Result;
