using Blazored.LocalStorage;

namespace EchoSense.BlazorApp.Services;

public interface ILanguageService
{
    string CurrentLanguage { get; }
    event Action? OnLanguageChanged;
    Task SetLanguageAsync(string language);
    Task<string> GetLanguageAsync();
    string GetText(string key);
    bool IsGerman { get; }
    bool IsEnglish { get; }
}

public class LanguageService : ILanguageService
{
    private readonly ILocalStorageService _localStorage;
    private string _currentLanguage = "de";
    private const string LanguageStorageKey = "selectedLanguage";

    public string CurrentLanguage => _currentLanguage;
    public bool IsGerman => _currentLanguage == "de";
    public bool IsEnglish => _currentLanguage == "en";

    public event Action? OnLanguageChanged;

    // Translation dictionary
    private readonly Dictionary<string, Dictionary<string, string>> _translations = new()
    {
        ["de"] = new Dictionary<string, string>
        {
            // Navigation
            ["Dashboard"] = "Dashboard",
            ["UploadAudio"] = "Audio hochladen",
            ["LegalAdvice"] = "Rechtsberatung",
            ["MyReports"] = "Meine Beschwerden",
            ["MyAudioFiles"] = "Meine Audio-Dateien",
            ["Account"] = "Konto",
            ["Profile"] = "Profil",
            ["Settings"] = "Einstellungen",
            ["Logout"] = "Abmelden",
            ["Loading"] = "Laden",

            // Dashboard
            ["Dashboard.Welcome"] = "Willkommen bei EchoSense",
            ["Dashboard.Title"] = "EchoSense Dashboard",
            ["Dashboard.Subtitle"] = "KI-gestützte Lärmbeschwerde für deutsche Mieter",
            ["Dashboard.Description"] = "Dokumentieren Sie Lärmbelästigungen professionell, erhalten Sie rechtliche Beratung basierend auf deutschem Mietrecht und generieren Sie offizielle Berichte für Behörden.",
            ["Dashboard.NoAccount"] = "Noch kein Konto?",
            ["Dashboard.RegisterPrompt"] = "Registrieren Sie sich kostenlos, um alle Funktionen von EchoSense zu nutzen:",
            ["Dashboard.Feature1"] = "Audio-Aufnahmen mit KI-Analyse",
            ["Dashboard.Feature2"] = "Personalisierte Rechtsberatung",
            ["Dashboard.Feature3"] = "Automatische PDF-Berichte",
            ["Dashboard.Feature4"] = "Beschwerde-Verwaltung",
            ["Dashboard.RegisterFree"] = "Kostenlos registrieren",
            ["Dashboard.Login"] = "Anmelden",
            ["Dashboard.QuickActions"] = "Schnellaktionen",
            ["Dashboard.UploadAudio"] = "Audio hochladen",
            ["Dashboard.UploadAudioDesc"] = "Neue Lärmbeschwerde starten",
            ["Dashboard.LegalAdvice"] = "Rechtsberatung",
            ["Dashboard.LegalAdviceDesc"] = "Mietrecht-Beratung erhalten",
            ["Dashboard.Reports"] = "Beschwerden",
            ["Dashboard.ReportsDesc"] = "Ihre Berichte verwalten",
            ["Dashboard.TestDemo"] = "Demo testen",
            ["Dashboard.TestDemoDesc"] = "Funktionen ausprobieren",
            ["WelcomeTitle"] = "Willkommen bei EchoSense",
            ["WelcomeSubtitle"] = "KI-gestützte Lärmbeschwerde für deutsche Mieter",
            ["WelcomeDescription"] = "Dokumentieren Sie Lärmbelästigungen professionell, erhalten Sie rechtliche Beratung basierend auf deutschem Mietrecht und generieren Sie offizielle Berichte für Behörden.",
            ["BackendAPI"] = "Backend-API",
            ["AIService"] = "KI-Dienst",
            ["LegalConsultation"] = "Rechtsberatung",
            ["GermanTenantLaw"] = "Deutsches Mietrecht",
            ["QuickActions"] = "Schnellaktionen",
            ["UploadAudioAction"] = "Audio hochladen",
            ["LegalAdviceAction"] = "Rechtsberatung",
            ["ReportsAction"] = "Beschwerden",
            ["TestDemoAction"] = "Demo testen",
            ["Ready"] = "Bereit für Benutzeranmeldung",
            ["ServiceUnavailable"] = "Dienst nicht verfügbar",
            ["AudioAnalysisAvailable"] = "Audio-Analyse verfügbar",
            ["DemoModeActive"] = "Demo-Modus aktiv",
            ["TenantRightsTitle"] = "Ihre Rechte als Mieter",
            ["RightToQuietLiving"] = "Recht auf ruhiges Wohnen",
            ["DocumentationDuty"] = "Dokumentationspflicht",
            ["QuietHours"] = "Ruhezeiten beachten",
            ["NightRest"] = "Nachtruhe: 22:00 - 06:00 Uhr",
            ["NoonRest"] = "Mittagsruhe: 13:00 - 15:00 Uhr (regional)",
            ["SundayRest"] = "Sonn- und Feiertage: Ganztägige Ruhe",
            ["UsefulLinks"] = "Nützliche Links",

            // Service Status
            ["ServiceReady"] = "Bereit für Benutzeranmeldung",
            ["ServiceUnavailable"] = "Dienst nicht verfügbar",
            ["AudioAnalysisAvailable"] = "Audio-Analyse verfügbar",
            ["DemoModeActive"] = "Demo-Modus aktiv",

            // Upload Audio Page
            ["UploadAudio.Title"] = "Audio-Datei hochladen",
            ["UploadAudio.Description"] = "Laden Sie eine Audio-Aufnahme Ihrer Lärmbeschwerde hoch. Unsere KI analysiert automatisch den Lärmtyp und schätzt die Lautstärke.",
            ["UploadAudio.DropZone"] = "Audio-Datei hier ablegen oder klicken zum Auswählen",
            ["UploadAudio.SupportedFormats"] = "Unterstützte Formate: MP3, WAV, M4A, OGG",
            ["UploadAudio.MaxSize"] = "Maximale Dateigröße: 50MB",
            ["UploadAudio.SelectFile"] = "Datei auswählen",
            ["UploadAudio.Processing"] = "KI analysiert Ihre Audio-Datei...",
            ["UploadAudio.SelectedFile"] = "Ausgewählte Datei",
            ["UploadAudio.FileName"] = "Name:",
            ["UploadAudio.FileSize"] = "Größe:",
            ["UploadAudio.FileType"] = "Typ:",
            ["UploadAudio.StartAnalysis"] = "Analyse starten",
            ["UploadAudio.Remove"] = "Entfernen",
            ["UploadAudio.Result"] = "Analyseergebnis",
            ["UploadAudio.NoiseType"] = "Lärmtyp:",
            ["UploadAudio.Confidence"] = "Vertrauen:",
            ["UploadAudio.EstimatedVolume"] = "Geschätzte Lautstärke:",
            ["UploadAudio.NextSteps"] = "Nächste Schritte:",
            ["UploadAudio.GetLegalAdvice"] = "Rechtsberatung erhalten",
            ["UploadAudio.CreateReport"] = "Beschwerde erstellen",
            ["AudioFiles.ViewLegalAdvice"] = "Rechtsberatung anzeigen",
            ["UploadAudio.AnalyzeAnother"] = "Weitere Datei analysieren",
            ["UploadAudio.TipsTitle"] = "Tipps für bessere Aufnahmen",
            ["UploadAudio.TipQuiet"] = "Ruhige Umgebung: Vermeiden Sie störende Hintergrundgeräusche",
            ["UploadAudio.TipProximity"] = "Nähe zur Quelle: Nehmen Sie so nah wie möglich am Lärm auf",
            ["UploadAudio.TipDuration"] = "Dauer: Mindestens 10 Sekunden für beste Ergebnisse",
            ["UploadAudio.TipVolume"] = "Lautstärke: Stellen Sie sicher, dass der Lärm deutlich hörbar ist",
            ["UploadAudio.TipNightNoise"] = "Nachtruhe: Besondere rechtliche Grenzen gelten (22:00-06:00 Uhr)",
            ["UploadAudio.NoiseTypesTitle"] = "Erkennbare Lärmtypen",
            ["UploadAudio.Construction"] = "Baustelle",
            ["UploadAudio.Music"] = "Musik",
            ["UploadAudio.Voices"] = "Stimmen",
            ["UploadAudio.Traffic"] = "Verkehr",
            ["UploadAudio.DogBarking"] = "Hundegebell",
            ["UploadAudio.Machinery"] = "Maschinen",
            ["UploadAudio.MLResults"] = "ML-Klassifizierungsergebnisse",
            ["UploadAudio.AIAnalysisLoading"] = "KI-Analyse wird geladen...",
            ["UploadAudio.AIAnalysisReady"] = "KI-Analyse bereit!",
            ["UploadAudio.AskAI"] = "KI mehr fragen",
            ["UploadAudio.CreateReportAction"] = "KI-Rechtsanalyse herunterladen",
            ["UploadAudio.DownloadAudio"] = "Audio herunterladen",
            ["UploadAudio.ViewMyFiles"] = "Meine Audio-Dateien anzeigen",
            ["UploadAudio.LegalContext"] = "Rechtlicher Kontext",
            ["UploadAudio.LegalContextText"] = "Unsere KI analysiert Ihr Audio anhand deutscher Lärmvorschriften (TA Lärm, BImSchG) und bietet spezifische Beratung für Mieterrechte.",
            ["UploadAudio.Location"] = "Standort (Optional)",
            ["UploadAudio.LocationPlaceholder"] = "z.B. Berlin, Mitte",
            ["UploadAudio.IncidentTime"] = "Vorfallzeit (Optional)",
            ["UploadAudio.BuildingType"] = "Gebäudetyp (Optional)",
            ["UploadAudio.SelectOption"] = "-- Auswählen --",
            ["UploadAudio.ResidentialArea"] = "Wohngebiet",
            ["UploadAudio.MixedUseArea"] = "Mischgebiet",
            ["UploadAudio.CommercialArea"] = "Gewerbe-/Industriegebiet",
            ["UploadAudio.AudioFileSaved"] = "Audiodatei gespeichert!",
            ["UploadAudio.ReanalyzeText"] = "Sie können diese Audiodatei später aus Ihrer Audiodateiliste erneut analysieren.",

            // Noise Types
            ["NoiseType.construction"] = "Baulärm",
            ["NoiseType.music"] = "Musik",
            ["NoiseType.traffic"] = "Verkehrslärm",
            ["NoiseType.barking"] = "Hundegebell",
            ["NoiseType.machinery"] = "Maschinenlärm",
            ["NoiseType.voices"] = "Stimmen",

            // Confidence Explanations
            ["Confidence.Explanation"] = "Vertrauen = Wie sicher die KI bei ihrer Klassifizierung ist",
            ["Confidence.LowWarning"] = "⚠️ Niedrige Sicherheit - Manuelle Überprüfung empfohlen",
            ["Confidence.LowWarningDetails"] = "Die KI-Klassifizierung hat eine niedrige Vertrauenswürdigkeit ({0}%). Dies könnte bedeuten: unklare Audioqualität, gemischte Geräuschquellen oder Hintergrundgeräusche. Erwägen Sie eine erneute Aufnahme in einer ruhigeren Umgebung.",

            // Audio Files Page
            ["AudioFiles.Title"] = "Meine Audio-Dateien",
            ["AudioFiles.Description"] = "Verwalten Sie Ihre hochgeladenen Audiodateien und Analyseergebnisse",
            ["AudioFiles.NoFiles"] = "Keine Audiodateien gefunden",
            ["AudioFiles.NoFilesDetails"] = "Sie haben noch keine Audiodateien hochgeladen. Beginnen Sie mit dem Hochladen auf der Audio hochladen-Seite.",
            ["AudioFiles.UploadedOn"] = "Hochgeladen am",
            ["AudioFiles.FileSize"] = "Dateigröße",
            ["AudioFiles.Classification"] = "Klassifizierung",
            ["AudioFiles.Actions"] = "Aktionen",
            ["AudioFiles.Download"] = "Herunterladen",
            ["AudioFiles.Reanalyze"] = "Erneut analysieren",
            ["AudioFiles.Delete"] = "Löschen",
            ["AudioFiles.ConfirmDelete"] = "Möchten Sie diese Audiodatei wirklich löschen? Diese Aktion kann nicht rückgängig gemacht werden.",
            ["AudioFiles.DeleteSuccess"] = "Audiodatei erfolgreich gelöscht",
            ["AudioFiles.DeleteError"] = "Fehler beim Löschen der Audiodatei",

            // AI Chat
            ["AiChat.Title"] = "KI-Chat",
            ["AiChat.Welcome"] = "Willkommen im KI-Chat!",
            ["AiChat.WelcomeMessage"] = "Stellen Sie mir Fragen zu Ihrer Lärmbeschwerde, deutschem Mietrecht oder benötigen Sie weitere Analyse.",
            ["AiChat.TypeMessage"] = "Nachricht eingeben...",
            ["AiChat.Send"] = "Senden",
            ["AiChat.You"] = "Sie",
            ["AiChat.AI"] = "KI",
            ["AiChat.LoadingConversation"] = "Lade Unterhaltung...",
            ["AiChat.Tip"] = "Tipp: Fragen Sie nach spezifischen rechtlichen Grenzwerten, Dokumentationsanforderungen oder nächsten Schritten.",
            ["AiChat.Context"] = "Kontext",
            ["AiChat.FileName"] = "Dateiname",
            ["AiChat.Classification"] = "Klassifizierung",
            ["Common.Back"] = "Zurück",

            // Dashboard Status Cards
            ["Dashboard.RecentReports"] = "Aktuelle Beschwerden",
            ["Dashboard.ViewAll"] = "Alle anzeigen",
            ["Dashboard.Date"] = "Datum",
            ["Dashboard.NoiseType"] = "Lärmtyp",
            ["Dashboard.Status"] = "Status",
            ["Dashboard.Actions"] = "Aktionen",
            ["Dashboard.View"] = "Anzeigen",
            ["Dashboard.TenantRights"] = "Ihre Rechte als Mieter",
            ["Dashboard.RightToQuiet"] = "Recht auf ruhiges Wohnen",
            ["Dashboard.RightToQuietDesc"] = "Als Mieter in Deutschland haben Sie Anspruch auf eine ruhige Wohnung. Lärmbelästigungen können zu Mietminderungen berechtigen.",
            ["Dashboard.Documentation"] = "Dokumentationspflicht",
            ["Dashboard.DocumentationDesc"] = "Halten Sie Lärmbelästigungen mit Datum, Uhrzeit und Dauer fest. EchoSense hilft Ihnen dabei, professionelle Dokumentationen zu erstellen.",
            ["Dashboard.QuietHours"] = "Ruhezeiten beachten",
            ["Dashboard.NightRest"] = "Nachtruhe: 22:00 - 06:00 Uhr",
            ["Dashboard.NoonRest"] = "Mittagsruhe: 13:00 - 15:00 Uhr (regional)",
            ["Dashboard.SundayRest"] = "Sonn- und Feiertage: Ganztägige Ruhe",
            ["Dashboard.UsefulLinks"] = "Nützliche Links",
            ["Dashboard.GermanTenantAssoc"] = "Deutscher Mieterbund",
            ["Dashboard.EnvironmentalAgency"] = "Umweltbundesamt - Lärm",
            ["Dashboard.ConsumerCenter"] = "Verbraucherzentrale",
            ["Dashboard.AIConsultation"] = "EchoSense KI-Beratung",

            // Status translations
            ["Status.Pending"] = "Ausstehend",
            ["Status.Processing"] = "In Bearbeitung",
            ["Status.Classified"] = "Klassifiziert",
            ["Status.Reviewed"] = "Überprüft",
            ["Status.Archived"] = "Archiviert",
            ["Status.Rejected"] = "Abgelehnt",

            // Priority Levels
            ["High"] = "Hoch",
            ["Medium"] = "Mittel",
            ["Low"] = "Niedrig",

            // Legal Advice Page
            ["LegalAdvice.Title"] = "Rechtsberatung - Deutsches Mietrecht",
            ["LegalAdvice.Description"] = "Erhalten Sie personalisierte Rechtsberatung basierend auf deutschem Mietrecht. Beantworten Sie einige Fragen zu Ihrer Lärmbeschwerde.",
            ["LegalAdvice.NoiseType"] = "Art des Lärms",
            ["LegalAdvice.NoiseTypeQuestion"] = "Welche Art von Lärm belästigt Sie?",
            ["LegalAdvice.TimeOfDisturbance"] = "Zeitpunkt der Störung",
            ["LegalAdvice.TimeQuestion"] = "Wann tritt der Lärm auf?",
            ["LegalAdvice.Time"] = "Uhrzeit:",
            ["LegalAdvice.Duration"] = "Dauer (Minuten):",
            ["LegalAdvice.Environment"] = "Wohnumgebung",
            ["LegalAdvice.EnvironmentQuestion"] = "In welcher Art von Gebäude wohnen Sie?",
            ["LegalAdvice.PreviousComplaints"] = "Vorherige Beschwerden",
            ["LegalAdvice.ComplaintsQuestion"] = "Haben Sie bereits Beschwerden eingereicht?",
            ["LegalAdvice.ComplaintsCount"] = "Anzahl vorheriger Beschwerden:",
            ["LegalAdvice.Previous"] = "Zurück",
            ["LegalAdvice.Continue"] = "Weiter",
            ["LegalAdvice.GetAdvice"] = "Beratung erhalten",
            ["LegalAdvice.YourData"] = "Ihre Angaben",
            ["LegalAdvice.Tip"] = "Tipp",
            ["LegalAdvice.TipDescription"] = "Je detaillierter Ihre Angaben, desto präziser kann unsere KI-Rechtsberatung werden.",
            ["LegalAdvice.Success"] = "Rechtsberatung erhalten!",
            ["LegalAdvice.SuccessDescription"] = "Basierend auf Ihren Angaben und deutschem Mietrecht haben wir eine personalisierte Beratung für Sie erstellt.",
            ["LegalAdvice.LegalAssessment"] = "Rechtliche Einschätzung",
            ["LegalAdvice.LegalBasis"] = "Rechtliche Grundlage",
            ["LegalAdvice.RecommendedSteps"] = "Empfohlene Schritte",
            ["LegalAdvice.TenantRights"] = "Ihre Rechte als Mieter",
            ["LegalAdvice.CaseEvaluation"] = "Fallbewertung",
            ["LegalAdvice.NextSteps"] = "Nächste Schritte",
            ["LegalAdvice.Creating"] = "Rechtsberatung wird erstellt...",
            ["LegalAdvice.CreatingDescription"] = "Unsere KI analysiert Ihren Fall basierend auf deutschem Mietrecht.",

            // Legal Advice Steps
            ["LegalAdvice.Step1.Title"] = "1. Art des Lärms",
            ["LegalAdvice.Step1.Question"] = "Welche Art von Lärm belästigt Sie?",
            ["LegalAdvice.Step2.Title"] = "2. Zeitpunkt der Störung",
            ["LegalAdvice.Step2.Question"] = "Wann tritt der Lärm auf?",
            ["LegalAdvice.Step2.Time"] = "Uhrzeit",
            ["LegalAdvice.Step2.Duration"] = "Dauer (Minuten)",
            ["LegalAdvice.Step3.Title"] = "3. Wohnumgebung",
            ["LegalAdvice.Step3.Question"] = "In welcher Art von Gebäude wohnen Sie?",
            ["LegalAdvice.Step4.Title"] = "4. Vorherige Beschwerden",
            ["LegalAdvice.Step4.Question"] = "Haben Sie bereits Beschwerden eingereicht?",
            ["LegalAdvice.Step4.PreviousComplaints"] = "Anzahl vorheriger Beschwerden",
            ["LegalAdvice.Step4.None"] = "Noch keine",
            ["LegalAdvice.Step4.One"] = "1 Beschwerde",
            ["LegalAdvice.Step4.Two"] = "2 Beschwerden",
            ["LegalAdvice.Step4.Three"] = "3 Beschwerden",
            ["LegalAdvice.Step4.FourPlus"] = "4+ Beschwerden",

            // Legal Advice Navigation
            ["LegalAdvice.Navigation.Back"] = "Zurück",
            ["LegalAdvice.Navigation.Next"] = "Weiter",
            ["LegalAdvice.Navigation.GetAdvice"] = "Beratung erhalten",

            // Legal Advice Summary
            ["LegalAdvice.Summary.Title"] = "Ihre Angaben",
            ["LegalAdvice.Summary.NoiseType"] = "Lärmtyp",
            ["LegalAdvice.Summary.Time"] = "Zeit",
            ["LegalAdvice.Summary.Duration"] = "Dauer",
            ["LegalAdvice.Summary.Minutes"] = "Min.",
            ["LegalAdvice.Summary.BuildingType"] = "Gebäudetyp",
            ["LegalAdvice.Summary.Complaints"] = "Beschwerden",

            // Legal Advice Tip
            ["LegalAdvice.Tip.Title"] = "Tipp",
            ["LegalAdvice.Tip.Description"] = "Je detaillierter Ihre Angaben, desto präziser kann unsere KI-Rechtsberatung werden.",

            // Legal Advice Results
            ["LegalAdvice.Results.Title"] = "Rechtsberatung erhalten!",
            ["LegalAdvice.Results.Description"] = "Basierend auf Ihren Angaben und deutschem Mietrecht haben wir eine personalisierte Beratung für Sie erstellt.",
            ["LegalAdvice.Results.Assessment"] = "Rechtliche Einschätzung",
            ["LegalAdvice.Results.LegalBasis"] = "Rechtliche Grundlage",
            ["LegalAdvice.Results.RecommendedSteps"] = "Empfohlene Schritte",
            ["LegalAdvice.Results.TenantRights"] = "Ihre Rechte als Mieter",
            ["LegalAdvice.Results.CaseEvaluation"] = "Fallbewertung",
            ["LegalAdvice.Results.Urgency"] = "Dringlichkeit",
            ["LegalAdvice.Results.SuccessChances"] = "Erfolgsaussichten",
            ["LegalAdvice.Results.NextStepsTitle"] = "Nächste Schritte",
            ["LegalAdvice.Results.CreatePDF"] = "PDF-Bericht erstellen",
            ["LegalAdvice.Results.SendEmail"] = "Per E-Mail senden",
            ["LegalAdvice.Results.StartNew"] = "Neue Beratung starten",

            // Legal Advice Processing
            ["LegalAdvice.Processing.Title"] = "Rechtsberatung wird erstellt...",
            ["LegalAdvice.Processing.Description"] = "Unsere KI analysiert Ihren Fall basierend auf deutschem Mietrecht.",

            // Noise Types (for Legal Advice buttons)
            ["NoiseType.Construction"] = "Baustelle",
            ["NoiseType.Music"] = "Musik",
            ["NoiseType.Traffic"] = "Verkehr",
            ["NoiseType.DogBarking"] = "Hundegebell",
            ["NoiseType.Machinery"] = "Maschinen",
            ["NoiseType.Voices"] = "Stimmen",

            // Building Types (for Legal Advice buttons)
            ["BuildingType.ApartmentBuilding"] = "Mehrfamilienhaus",
            ["BuildingType.SingleFamily"] = "Einfamilienhaus",
            ["BuildingType.Apartment"] = "Wohnung",
            ["BuildingType.Townhouse"] = "Reihenhaus",

            // MyReports Page
            ["MyReports.Title"] = "Meine Lärmberichte",
            ["MyReports.Description"] = "Verwalten Sie Ihre eingereichten Lärmberichte und verfolgen Sie deren Status.",
            ["MyReports.FilterStatus"] = "Status filtern:",
            ["MyReports.FilterAll"] = "Alle",
            ["MyReports.FilterPending"] = "Ausstehend",
            ["MyReports.FilterInProgress"] = "In Bearbeitung",
            ["MyReports.FilterResolved"] = "Gelöst",
            ["MyReports.FilterRejected"] = "Abgelehnt",
            ["MyReports.FilterTime"] = "Zeitraum:",
            ["MyReports.FilterAllTime"] = "Alle Zeit",
            ["MyReports.FilterToday"] = "Heute",
            ["MyReports.FilterWeek"] = "Diese Woche",
            ["MyReports.FilterMonth"] = "Dieser Monat",
            ["MyReports.FilterYear"] = "Dieses Jahr",
            ["MyReports.Search"] = "Suchen:",
            ["MyReports.SearchPlaceholder"] = "Nach Beschreibung suchen...",
            ["MyReports.Loading"] = "Berichte werden geladen...",
            ["MyReports.NoReports"] = "Noch keine Berichte eingereicht",
            ["MyReports.NoReportsDescription"] = "Sie haben noch keine Lärmberichte eingereicht. Erstellen Sie Ihren ersten Bericht, um Lärmbelästigungen zu dokumentieren.",
            ["MyReports.CreateFirst"] = "Ersten Bericht erstellen",
            ["MyReports.NoFound"] = "Keine Berichte gefunden",
            ["MyReports.NoFoundDescription"] = "Keine Berichte entsprechen Ihren Filterkriterien. Versuchen Sie andere Filter oder erstellen Sie einen neuen Bericht.",
            ["MyReports.ClearFilters"] = "Filter zurücksetzen",
            ["MyReports.Previous"] = "Vorherige",
            ["MyReports.Next"] = "Nächste",
            ["MyReports.View"] = "Anzeigen",
            ["MyReports.Edit"] = "Bearbeiten",
            ["MyReports.Download"] = "Herunterladen",
            ["MyReports.TotalReports"] = "Berichte gesamt",
            ["MyReports.Pending"] = "Ausstehend",
            ["MyReports.Archived"] = "Archiviert",
            ["MyReports.SuccessRate"] = "Erfolgsrate",
            ["MyReports.Unknown"] = "Unbekannt",
            ["MyReports.AIConfidence"] = "KI-Vertrauen",
            ["MyReports.Attachments"] = "Anhänge",
            ["MyReports.ViewDetails"] = "Details ansehen",
            ["MyReports.DownloadPDF"] = "PDF herunterladen",
            ["MyReports.Classification"] = "Klassifizierung",

            // Error messages
            ["Error.InvalidFile"] = "Ungültiges Dateiformat oder Datei zu groß. Bitte wählen Sie eine gültige Audio-Datei unter 50MB aus.",
            ["Error.AnalysisError"] = "Fehler bei der Analyse:",
            ["Upload.Processing.Uploading"] = "Datei wird hochgeladen...",
            ["Upload.Processing.Processing"] = "Datei wird verarbeitet...",
            ["Upload.Processing.Analyzing"] = "KI-Analyse läuft...",
            ["Upload.Processing.Complete"] = "Analyse abgeschlossen!",

            // Register Page
            ["Register.Title"] = "Registrierung",
            ["Register.Description"] = "Erstellen Sie Ihr EchoSense-Konto",
            ["Register.FirstName"] = "Vorname",
            ["Register.LastName"] = "Nachname",
            ["Register.Email"] = "E-Mail-Adresse",
            ["Register.Password"] = "Passwort",
            ["Register.ConfirmPassword"] = "Passwort bestätigen",
            ["Register.Address"] = "Adresse",
            ["Register.AddressPlaceholder"] = "Straße, Hausnummer, PLZ Ort (optional für bessere Lärmberichte)",
            ["Register.AddressHelp"] = "Optional: Hilft bei der Zuordnung Ihrer Lärmberichte",
            ["Register.AcceptTerms"] = "Ich stimme den Nutzungsbedingungen zu",
            ["Register.AcceptPrivacy"] = "Ich habe die Datenschutzerklärung gelesen",
            ["Register.Newsletter"] = "Newsletter über Rechtsupdates erhalten (optional)",
            ["Register.CreateAccount"] = "Konto erstellen",
            ["Register.Processing"] = "Registrierung...",
            ["Register.AlreadyHaveAccount"] = "Bereits ein Konto?",
            ["Register.LoginNow"] = "Jetzt anmelden",
            ["Register.SecurityTitle"] = "Sicherheit & Datenschutz",
            ["Register.SecurityDescription"] = "Ihre Daten werden verschlüsselt gespeichert und nach DSGVO verarbeitet. EchoSense verwendet modernste Sicherheitsstandards zum Schutz Ihrer Privatsphäre.",
            ["Register.PasswordMinLength"] = "Mindestens 8 Zeichen",
            ["Register.PasswordRequirements"] = "Mindestens 8 Zeichen mit Groß-, Kleinbuchstaben und Zahlen",
            ["Register.PasswordRepeat"] = "Passwort wiederholen",
            ["Register.FirstNamePlaceholder"] = "Max",
            ["Register.LastNamePlaceholder"] = "Mustermann",
            ["Register.EmailPlaceholder"] = "max.mustermann@example.com",

            // Register Validation Messages
            ["Register.Error.FirstNameRequired"] = "Bitte geben Sie Ihren Vornamen ein.",
            ["Register.Error.LastNameRequired"] = "Bitte geben Sie Ihren Nachnamen ein.",
            ["Register.Error.EmailRequired"] = "Bitte geben Sie Ihre E-Mail-Adresse ein.",
            ["Register.Error.EmailInvalid"] = "Bitte geben Sie eine gültige E-Mail-Adresse ein.",
            ["Register.Error.PasswordRequired"] = "Bitte geben Sie ein Passwort ein.",
            ["Register.Error.PasswordTooShort"] = "Das Passwort muss mindestens 8 Zeichen lang sein.",
            ["Register.Error.PasswordWeak"] = "Das Passwort muss Groß-, Kleinbuchstaben und Zahlen enthalten.",
            ["Register.Error.PasswordMismatch"] = "Die Passwörter stimmen nicht überein.",
            ["Register.Error.TermsRequired"] = "Bitte stimmen Sie den Nutzungsbedingungen zu.",
            ["Register.Error.PrivacyRequired"] = "Bitte bestätigen Sie, dass Sie die Datenschutzerklärung gelesen haben.",
            ["Register.Error.Failed"] = "Registrierung fehlgeschlagen. Bitte versuchen Sie es erneut.",
            ["Register.Error.Generic"] = "Ein Fehler ist aufgetreten. Bitte versuchen Sie es später erneut.",
            ["Register.Success"] = "Registrierung erfolgreich! Sie werden zur Anmeldung weitergeleitet...",
            ["TermsOfService"] = "Nutzungsbedingungen",
            ["PrivacyPolicy"] = "Datenschutzerklärung",

            // Footer
            ["FooterTitle"] = "EchoSense - Für Ihre Rechte als Mieter",
            ["FooterDescription"] = "KI-gestützte Lärmbeschwerde-App für deutsche Mieter. Dokumentieren Sie Lärmbelästigungen professionell und erhalten Sie rechtliche Beratung basierend auf deutschem Mietrecht.",
            ["LegalNotice"] = "Rechtlicher Hinweis",
            ["LegalDisclaimer"] = "Diese App dient zur Information und ersetzt keine professionelle Rechtsberatung. Konsultieren Sie bei rechtlichen Fragen einen Anwalt."
        },
        ["en"] = new Dictionary<string, string>
        {
            // Navigation
            ["Dashboard"] = "Dashboard",
            ["UploadAudio"] = "Upload Audio",
            ["LegalAdvice"] = "Legal Advice",
            ["MyReports"] = "My Reports",
            ["MyAudioFiles"] = "My Audio Files",
            ["Account"] = "Account",
            ["Profile"] = "Profile",
            ["Settings"] = "Settings",
            ["Logout"] = "Logout",
            ["Loading"] = "Loading",

            // Dashboard
            ["Dashboard.Welcome"] = "Welcome to EchoSense",
            ["Dashboard.Title"] = "EchoSense Dashboard",
            ["Dashboard.Subtitle"] = "AI-powered noise complaint platform for German tenants",
            ["Dashboard.Description"] = "Document noise disturbances professionally, receive legal advice based on German rental law and generate official reports for authorities.",
            ["Dashboard.NoAccount"] = "Don't have an account yet?",
            ["Dashboard.RegisterPrompt"] = "Register for free to use all EchoSense features:",
            ["Dashboard.Feature1"] = "Audio recordings with AI analysis",
            ["Dashboard.Feature2"] = "Personalized legal advice",
            ["Dashboard.Feature3"] = "Automatic PDF reports",
            ["Dashboard.Feature4"] = "Complaint management",
            ["Dashboard.RegisterFree"] = "Register for free",
            ["Dashboard.Login"] = "Sign in",
            ["Dashboard.QuickActions"] = "Quick Actions",
            ["Dashboard.UploadAudio"] = "Upload Audio",
            ["Dashboard.UploadAudioDesc"] = "Start new noise complaint",
            ["Dashboard.LegalAdvice"] = "Legal Advice",
            ["Dashboard.LegalAdviceDesc"] = "Get rental law consultation",
            ["Dashboard.Reports"] = "Complaints",
            ["Dashboard.ReportsDesc"] = "Manage your reports",
            ["Dashboard.TestDemo"] = "Test Demo",
            ["Dashboard.TestDemoDesc"] = "Try out features",
            ["WelcomeTitle"] = "Welcome to EchoSense",
            ["WelcomeSubtitle"] = "AI-powered noise complaints for German tenants",
            ["WelcomeDescription"] = "Document noise disturbances professionally, receive legal advice based on German rental law, and generate official reports for authorities.",
            ["BackendAPI"] = "Backend API",
            ["AIService"] = "AI Service",
            ["LegalConsultation"] = "Legal Consultation",
            ["GermanTenantLaw"] = "German Rental Law",
            ["QuickActions"] = "Quick Actions",
            ["UploadAudioAction"] = "Upload Audio",
            ["LegalAdviceAction"] = "Legal Advice",
            ["ReportsAction"] = "Reports",
            ["TestDemoAction"] = "Test Demo",
            ["Ready"] = "Ready for user login",
            ["ServiceUnavailable"] = "Service unavailable",
            ["AudioAnalysisAvailable"] = "Audio analysis available",
            ["DemoModeActive"] = "Demo mode active",
            ["TenantRightsTitle"] = "Your Rights as a Tenant",
            ["RightToQuietLiving"] = "Right to quiet living",
            ["DocumentationDuty"] = "Documentation duty",
            ["QuietHours"] = "Observe quiet hours",
            ["NightRest"] = "Night rest: 10:00 PM - 6:00 AM",
            ["NoonRest"] = "Noon rest: 1:00 PM - 3:00 PM (regional)",
            ["SundayRest"] = "Sundays and holidays: All-day rest",
            ["UsefulLinks"] = "Useful Links",

            // Service Status
            ["ServiceReady"] = "Ready for user login",
            ["ServiceUnavailable"] = "Service unavailable",
            ["AudioAnalysisAvailable"] = "Audio analysis available",
            ["DemoModeActive"] = "Demo mode active",

            // Upload Audio Page
            ["UploadAudio.Title"] = "Upload Audio File",
            ["UploadAudio.Description"] = "Upload an audio recording of your noise complaint. Our AI automatically analyzes the noise type and estimates the volume.",
            ["UploadAudio.DropZone"] = "Drop audio file here or click to select",
            ["UploadAudio.SupportedFormats"] = "Supported formats: MP3, WAV, M4A, OGG",
            ["UploadAudio.MaxSize"] = "Maximum file size: 50MB",
            ["UploadAudio.SelectFile"] = "Select file",
            ["UploadAudio.Processing"] = "AI is analyzing your audio file...",
            ["UploadAudio.SelectedFile"] = "Selected file",
            ["UploadAudio.FileName"] = "Name:",
            ["UploadAudio.FileSize"] = "Size:",
            ["UploadAudio.FileType"] = "Type:",
            ["UploadAudio.StartAnalysis"] = "Start analysis",
            ["UploadAudio.Remove"] = "Remove",
            ["UploadAudio.Result"] = "Analysis result",
            ["UploadAudio.NoiseType"] = "Noise type:",
            ["UploadAudio.Confidence"] = "Confidence:",
            ["UploadAudio.EstimatedVolume"] = "Estimated volume:",
            ["UploadAudio.NextSteps"] = "Next steps:",
            ["UploadAudio.GetLegalAdvice"] = "Get legal advice",
            ["UploadAudio.CreateReport"] = "Create complaint",
            ["AudioFiles.ViewLegalAdvice"] = "View Legal Advice",
            ["UploadAudio.AnalyzeAnother"] = "Analyze another file",
            ["UploadAudio.TipsTitle"] = "Tips for better recordings",
            ["UploadAudio.TipQuiet"] = "Quiet environment: Avoid disturbing background noise",
            ["UploadAudio.TipProximity"] = "Close to source: Record as close to the noise as possible",
            ["UploadAudio.TipDuration"] = "Duration: At least 10 seconds for best results",
            ["UploadAudio.TipVolume"] = "Volume: Make sure the noise is clearly audible",
            ["UploadAudio.TipNightNoise"] = "Night noise: Special legal limits apply (22:00-06:00)",
            ["UploadAudio.NoiseTypesTitle"] = "Recognizable noise types",
            ["UploadAudio.Construction"] = "Construction",
            ["UploadAudio.Music"] = "Music",
            ["UploadAudio.Voices"] = "Voices",
            ["UploadAudio.Traffic"] = "Traffic",
            ["UploadAudio.DogBarking"] = "Dog barking",
            ["UploadAudio.Machinery"] = "Machinery",
            ["UploadAudio.MLResults"] = "ML Classification Results",
            ["UploadAudio.AIAnalysisLoading"] = "Loading AI analysis...",
            ["UploadAudio.AIAnalysisReady"] = "AI Analysis Ready!",
            ["UploadAudio.AskAI"] = "Ask AI More Questions",
            ["UploadAudio.CreateReportAction"] = "Download AI Legal Analysis",
            ["UploadAudio.DownloadAudio"] = "Download Audio",
            ["UploadAudio.ViewMyFiles"] = "View My Audio Files",
            ["UploadAudio.LegalContext"] = "Legal Context",
            ["UploadAudio.LegalContextText"] = "Our AI analyzes your audio against German noise regulations (TA Lärm, BImSchG) and provides specific guidance for tenant rights.",
            ["UploadAudio.Location"] = "Location (Optional)",
            ["UploadAudio.LocationPlaceholder"] = "e.g., Berlin, Mitte",
            ["UploadAudio.IncidentTime"] = "Incident Time (Optional)",
            ["UploadAudio.BuildingType"] = "Building Type (Optional)",
            ["UploadAudio.SelectOption"] = "-- Select --",
            ["UploadAudio.ResidentialArea"] = "Residential Area",
            ["UploadAudio.MixedUseArea"] = "Mixed-Use Area",
            ["UploadAudio.CommercialArea"] = "Commercial/Industrial Area",
            ["UploadAudio.AudioFileSaved"] = "Audio File Saved!",
            ["UploadAudio.ReanalyzeText"] = "You can re-analyze this audio later from your audio files list.",

            // Noise Types
            ["NoiseType.construction"] = "Construction",
            ["NoiseType.music"] = "Music",
            ["NoiseType.traffic"] = "Traffic",
            ["NoiseType.barking"] = "Barking",
            ["NoiseType.machinery"] = "Machinery",
            ["NoiseType.voices"] = "Voices",

            // Confidence Explanations
            ["Confidence.Explanation"] = "Confidence = How certain the AI is about its classification",
            ["Confidence.LowWarning"] = "⚠️ Low Confidence - Manual Review Recommended",
            ["Confidence.LowWarningDetails"] = "The AI classification has low confidence ({0}%). This could indicate: unclear audio quality, mixed noise sources, or background interference. Consider re-recording in a quieter environment.",

            // Audio Files Page
            ["AudioFiles.Title"] = "My Audio Files",
            ["AudioFiles.Description"] = "Manage your uploaded audio files and analysis results",
            ["AudioFiles.NoFiles"] = "No Audio Files Found",
            ["AudioFiles.NoFilesDetails"] = "You haven't uploaded any audio files yet. Get started by uploading on the Upload Audio page.",
            ["AudioFiles.UploadedOn"] = "Uploaded on",
            ["AudioFiles.FileSize"] = "File Size",
            ["AudioFiles.Classification"] = "Classification",
            ["AudioFiles.Actions"] = "Actions",
            ["AudioFiles.Download"] = "Download",
            ["AudioFiles.Reanalyze"] = "Re-analyze",
            ["AudioFiles.Delete"] = "Delete",
            ["AudioFiles.ConfirmDelete"] = "Are you sure you want to delete this audio file? This action cannot be undone.",
            ["AudioFiles.DeleteSuccess"] = "Audio file deleted successfully",
            ["AudioFiles.DeleteError"] = "Error deleting audio file",

            // AI Chat
            ["AiChat.Title"] = "AI Chat",
            ["AiChat.Welcome"] = "Welcome to AI Chat!",
            ["AiChat.WelcomeMessage"] = "Ask me questions about your noise complaint, German rental law, or need further analysis.",
            ["AiChat.TypeMessage"] = "Type your message...",
            ["AiChat.Send"] = "Send",
            ["AiChat.You"] = "You",
            ["AiChat.AI"] = "AI",
            ["AiChat.LoadingConversation"] = "Loading conversation...",
            ["AiChat.Tip"] = "Tip: Ask about specific legal limits, documentation requirements, or next steps.",
            ["AiChat.Context"] = "Context",
            ["AiChat.FileName"] = "File Name",
            ["AiChat.Classification"] = "Classification",
            ["Common.Back"] = "Back",

            // Dashboard Status Cards
            ["Dashboard.RecentReports"] = "Recent complaints",
            ["Dashboard.ViewAll"] = "View all",
            ["Dashboard.Date"] = "Date",
            ["Dashboard.NoiseType"] = "Noise type",
            ["Dashboard.Status"] = "Status",
            ["Dashboard.Actions"] = "Actions",
            ["Dashboard.View"] = "View",
            ["Dashboard.TenantRights"] = "Your rights as a tenant",
            ["Dashboard.RightToQuiet"] = "Right to quiet living",
            ["Dashboard.RightToQuietDesc"] = "As a tenant in Germany, you have the right to a quiet apartment. Noise disturbances may entitle you to rent reductions.",
            ["Dashboard.Documentation"] = "Documentation duty",
            ["Dashboard.DocumentationDesc"] = "Record noise disturbances with date, time and duration. EchoSense helps you create professional documentation.",
            ["Dashboard.QuietHours"] = "Observe quiet hours",
            ["Dashboard.NightRest"] = "Night rest: 10:00 PM - 6:00 AM",
            ["Dashboard.NoonRest"] = "Noon rest: 1:00 PM - 3:00 PM (regional)",
            ["Dashboard.SundayRest"] = "Sundays and holidays: All-day rest",
            ["Dashboard.UsefulLinks"] = "Useful links",
            ["Dashboard.GermanTenantAssoc"] = "German Tenant Association",
            ["Dashboard.EnvironmentalAgency"] = "Environmental Agency - Noise",
            ["Dashboard.ConsumerCenter"] = "Consumer Center",
            ["Dashboard.AIConsultation"] = "EchoSense AI Consultation",

            // Status translations
            ["Status.Pending"] = "Pending",
            ["Status.Processing"] = "Processing",
            ["Status.Classified"] = "Classified",
            ["Status.Reviewed"] = "Reviewed",
            ["Status.Archived"] = "Archived",
            ["Status.Rejected"] = "Rejected",

            // Priority Levels
            ["High"] = "High",
            ["Medium"] = "Medium",
            ["Low"] = "Low",

            // Legal Advice Page
            ["LegalAdvice.Title"] = "Legal Advice - German Rental Law",
            ["LegalAdvice.Description"] = "Get personalized legal advice based on German rental law. Answer some questions about your noise complaint.",
            ["LegalAdvice.NoiseType"] = "Type of noise",
            ["LegalAdvice.NoiseTypeQuestion"] = "What type of noise is bothering you?",
            ["LegalAdvice.TimeOfDisturbance"] = "Time of disturbance",
            ["LegalAdvice.TimeQuestion"] = "When does the noise occur?",
            ["LegalAdvice.Time"] = "Time:",
            ["LegalAdvice.Duration"] = "Duration (minutes):",
            ["LegalAdvice.Environment"] = "Living environment",
            ["LegalAdvice.EnvironmentQuestion"] = "What type of building do you live in?",
            ["LegalAdvice.PreviousComplaints"] = "Previous complaints",
            ["LegalAdvice.ComplaintsQuestion"] = "Have you already filed complaints?",
            ["LegalAdvice.ComplaintsCount"] = "Number of previous complaints:",
            ["LegalAdvice.Previous"] = "Previous",
            ["LegalAdvice.Continue"] = "Continue",
            ["LegalAdvice.GetAdvice"] = "Get advice",
            ["LegalAdvice.YourData"] = "Your information",
            ["LegalAdvice.Tip"] = "Tip",
            ["LegalAdvice.TipDescription"] = "The more detailed your information, the more precise our AI legal advice can be.",
            ["LegalAdvice.Success"] = "Legal advice received!",
            ["LegalAdvice.SuccessDescription"] = "Based on your information and German rental law, we have created personalized advice for you.",
            ["LegalAdvice.LegalAssessment"] = "Legal assessment",
            ["LegalAdvice.LegalBasis"] = "Legal basis",
            ["LegalAdvice.RecommendedSteps"] = "Recommended steps",
            ["LegalAdvice.TenantRights"] = "Your rights as a tenant",
            ["LegalAdvice.CaseEvaluation"] = "Case evaluation",
            ["LegalAdvice.NextSteps"] = "Next steps",
            ["LegalAdvice.Creating"] = "Creating legal advice...",
            ["LegalAdvice.CreatingDescription"] = "Our AI is analyzing your case based on German rental law.",

            // Legal Advice Steps
            ["LegalAdvice.Step1.Title"] = "1. Type of noise",
            ["LegalAdvice.Step1.Question"] = "What type of noise is bothering you?",
            ["LegalAdvice.Step2.Title"] = "2. Time of disturbance",
            ["LegalAdvice.Step2.Question"] = "When does the noise occur?",
            ["LegalAdvice.Step2.Time"] = "Time",
            ["LegalAdvice.Step2.Duration"] = "Duration (minutes)",
            ["LegalAdvice.Step3.Title"] = "3. Living environment",
            ["LegalAdvice.Step3.Question"] = "What type of building do you live in?",
            ["LegalAdvice.Step4.Title"] = "4. Previous complaints",
            ["LegalAdvice.Step4.Question"] = "Have you already filed complaints?",
            ["LegalAdvice.Step4.PreviousComplaints"] = "Number of previous complaints",
            ["LegalAdvice.Step4.None"] = "None yet",
            ["LegalAdvice.Step4.One"] = "1 complaint",
            ["LegalAdvice.Step4.Two"] = "2 complaints",
            ["LegalAdvice.Step4.Three"] = "3 complaints",
            ["LegalAdvice.Step4.FourPlus"] = "4+ complaints",

            // Legal Advice Navigation
            ["LegalAdvice.Navigation.Back"] = "Back",
            ["LegalAdvice.Navigation.Next"] = "Next",
            ["LegalAdvice.Navigation.GetAdvice"] = "Get advice",

            // Legal Advice Summary
            ["LegalAdvice.Summary.Title"] = "Your information",
            ["LegalAdvice.Summary.NoiseType"] = "Noise type",
            ["LegalAdvice.Summary.Time"] = "Time",
            ["LegalAdvice.Summary.Duration"] = "Duration",
            ["LegalAdvice.Summary.Minutes"] = "min.",
            ["LegalAdvice.Summary.BuildingType"] = "Building type",
            ["LegalAdvice.Summary.Complaints"] = "Complaints",

            // Legal Advice Tip
            ["LegalAdvice.Tip.Title"] = "Tip",
            ["LegalAdvice.Tip.Description"] = "The more detailed your information, the more precise our AI legal advice can be.",

            // Legal Advice Results
            ["LegalAdvice.Results.Title"] = "Legal advice received!",
            ["LegalAdvice.Results.Description"] = "Based on your information and German rental law, we have created personalized advice for you.",
            ["LegalAdvice.Results.Assessment"] = "Legal assessment",
            ["LegalAdvice.Results.LegalBasis"] = "Legal basis",
            ["LegalAdvice.Results.RecommendedSteps"] = "Recommended steps",
            ["LegalAdvice.Results.TenantRights"] = "Your rights as a tenant",
            ["LegalAdvice.Results.CaseEvaluation"] = "Case evaluation",
            ["LegalAdvice.Results.Urgency"] = "Urgency",
            ["LegalAdvice.Results.SuccessChances"] = "Success chances",
            ["LegalAdvice.Results.NextStepsTitle"] = "Next steps",
            ["LegalAdvice.Results.CreatePDF"] = "Create PDF report",
            ["LegalAdvice.Results.SendEmail"] = "Send via email",
            ["LegalAdvice.Results.StartNew"] = "Start new consultation",

            // Legal Advice Processing
            ["LegalAdvice.Processing.Title"] = "Creating legal advice...",
            ["LegalAdvice.Processing.Description"] = "Our AI is analyzing your case based on German rental law.",

            // Noise Types (for Legal Advice buttons)
            ["NoiseType.Construction"] = "Construction",
            ["NoiseType.Music"] = "Music",
            ["NoiseType.Traffic"] = "Traffic",
            ["NoiseType.DogBarking"] = "Dog barking",
            ["NoiseType.Machinery"] = "Machinery",
            ["NoiseType.Voices"] = "Voices",

            // Building Types (for Legal Advice buttons)
            ["BuildingType.ApartmentBuilding"] = "Apartment building",
            ["BuildingType.SingleFamily"] = "Single-family home",
            ["BuildingType.Apartment"] = "Apartment",
            ["BuildingType.Townhouse"] = "Townhouse",

            // MyReports Page
            ["MyReports.Title"] = "My Noise Reports",
            ["MyReports.Description"] = "Manage your submitted noise reports and track their status.",
            ["MyReports.FilterStatus"] = "Filter by status:",
            ["MyReports.FilterAll"] = "All",
            ["MyReports.FilterPending"] = "Pending",
            ["MyReports.FilterInProgress"] = "In progress",
            ["MyReports.FilterResolved"] = "Resolved",
            ["MyReports.FilterRejected"] = "Rejected",
            ["MyReports.FilterTime"] = "Time period:",
            ["MyReports.FilterAllTime"] = "All time",
            ["MyReports.FilterToday"] = "Today",
            ["MyReports.FilterWeek"] = "This week",
            ["MyReports.FilterMonth"] = "This month",
            ["MyReports.FilterYear"] = "This year",
            ["MyReports.Search"] = "Search:",
            ["MyReports.SearchPlaceholder"] = "Search by description...",
            ["MyReports.Loading"] = "Loading reports...",
            ["MyReports.NoReports"] = "No reports submitted yet",
            ["MyReports.NoReportsDescription"] = "You haven't submitted any noise reports yet. Create your first report to document noise disturbances.",
            ["MyReports.CreateFirst"] = "Create first report",
            ["MyReports.NoFound"] = "No reports found",
            ["MyReports.NoFoundDescription"] = "No reports match your filter criteria. Try different filters or create a new report.",
            ["MyReports.ClearFilters"] = "Clear filters",
            ["MyReports.Previous"] = "Previous",
            ["MyReports.Next"] = "Next",
            ["MyReports.View"] = "View",
            ["MyReports.Edit"] = "Edit",
            ["MyReports.Download"] = "Download",
            ["MyReports.TotalReports"] = "Total reports",
            ["MyReports.Pending"] = "Pending",
            ["MyReports.Archived"] = "Archived",
            ["MyReports.SuccessRate"] = "Success rate",
            ["MyReports.Unknown"] = "Unknown",
            ["MyReports.AIConfidence"] = "AI confidence",
            ["MyReports.Attachments"] = "Attachments",
            ["MyReports.ViewDetails"] = "View details",
            ["MyReports.DownloadPDF"] = "Download PDF",
            ["MyReports.Classification"] = "Classification",

            // Error messages
            ["Error.InvalidFile"] = "Invalid file format or file too large. Please select a valid audio file under 50MB.",
            ["Error.AnalysisError"] = "Analysis error:",
            ["Upload.Processing.Uploading"] = "Uploading file...",
            ["Upload.Processing.Processing"] = "Processing file...",
            ["Upload.Processing.Analyzing"] = "AI analysis running...",
            ["Upload.Processing.Complete"] = "Analysis complete!",

            // Register Page
            ["Register.Title"] = "Registration",
            ["Register.Description"] = "Create your EchoSense account",
            ["Register.FirstName"] = "First name",
            ["Register.LastName"] = "Last name",
            ["Register.Email"] = "Email address",
            ["Register.Password"] = "Password",
            ["Register.ConfirmPassword"] = "Confirm password",
            ["Register.Address"] = "Address",
            ["Register.AddressPlaceholder"] = "Street, house number, ZIP city (optional for better noise reports)",
            ["Register.AddressHelp"] = "Optional: Helps with assigning your noise reports",
            ["Register.AcceptTerms"] = "I agree to the terms of service",
            ["Register.AcceptPrivacy"] = "I have read the privacy policy",
            ["Register.Newsletter"] = "Receive newsletter about legal updates (optional)",
            ["Register.CreateAccount"] = "Create account",
            ["Register.Processing"] = "Registering...",
            ["Register.AlreadyHaveAccount"] = "Already have an account?",
            ["Register.LoginNow"] = "Sign in now",
            ["Register.SecurityTitle"] = "Security & Privacy",
            ["Register.SecurityDescription"] = "Your data is stored encrypted and processed according to GDPR. EchoSense uses state-of-the-art security standards to protect your privacy.",
            ["Register.PasswordMinLength"] = "At least 8 characters",
            ["Register.PasswordRequirements"] = "At least 8 characters with uppercase, lowercase letters and numbers",
            ["Register.PasswordRepeat"] = "Repeat password",
            ["Register.FirstNamePlaceholder"] = "John",
            ["Register.LastNamePlaceholder"] = "Doe",
            ["Register.EmailPlaceholder"] = "john.doe@example.com",

            // Register Validation Messages
            ["Register.Error.FirstNameRequired"] = "Please enter your first name.",
            ["Register.Error.LastNameRequired"] = "Please enter your last name.",
            ["Register.Error.EmailRequired"] = "Please enter your email address.",
            ["Register.Error.EmailInvalid"] = "Please enter a valid email address.",
            ["Register.Error.PasswordRequired"] = "Please enter a password.",
            ["Register.Error.PasswordTooShort"] = "Password must be at least 8 characters long.",
            ["Register.Error.PasswordWeak"] = "Password must contain uppercase, lowercase letters and numbers.",
            ["Register.Error.PasswordMismatch"] = "Passwords do not match.",
            ["Register.Error.TermsRequired"] = "Please agree to the terms of service.",
            ["Register.Error.PrivacyRequired"] = "Please confirm that you have read the privacy policy.",
            ["Register.Error.Failed"] = "Registration failed. Please try again.",
            ["Register.Error.Generic"] = "An error occurred. Please try again later.",
            ["Register.Success"] = "Registration successful! You will be redirected to sign in...",
            ["TermsOfService"] = "Terms of Service",
            ["PrivacyPolicy"] = "Privacy Policy",

            // Footer
            ["FooterTitle"] = "EchoSense - For Your Rights as a Tenant",
            ["FooterDescription"] = "AI-powered noise complaint app for German tenants. Document noise disturbances professionally and receive legal advice based on German rental law.",
            ["LegalNotice"] = "Legal Notice",
            ["LegalDisclaimer"] = "This app serves for information purposes and does not replace professional legal advice. Consult a lawyer for legal questions."
        }
    };

    public LanguageService(ILocalStorageService localStorage)
    {
        _localStorage = localStorage;
    }

    public async Task<string> GetLanguageAsync()
    {
        try
        {
            var language = await _localStorage.GetItemAsync<string>(LanguageStorageKey);
            if (!string.IsNullOrEmpty(language) && _translations.ContainsKey(language))
            {
                _currentLanguage = language;
            }
            return _currentLanguage;
        }
        catch (InvalidOperationException)
        {
            // Handle prerendering - localStorage not available
            return _currentLanguage;
        }
        catch
        {
            return _currentLanguage;
        }
    }

    public async Task SetLanguageAsync(string language)
    {
        if (_translations.ContainsKey(language))
        {
            var wasChanged = _currentLanguage != language;
            _currentLanguage = language;

            try
            {
                await _localStorage.SetItemAsync(LanguageStorageKey, language);
            }
            catch (InvalidOperationException)
            {
                // Handle prerendering - localStorage not available
            }
            catch
            {
                // Handle other localStorage errors
            }

            // Always invoke the event to ensure UI updates
            OnLanguageChanged?.Invoke();
        }
    }

    public string GetText(string key)
    {
        if (_translations.ContainsKey(_currentLanguage) &&
            _translations[_currentLanguage].ContainsKey(key))
        {
            return _translations[_currentLanguage][key];
        }

        // Fallback to German if key not found in current language
        if (_translations.ContainsKey("de") &&
            _translations["de"].ContainsKey(key))
        {
            return _translations["de"][key];
        }

        // Return key itself as last resort
        return key;
    }
}