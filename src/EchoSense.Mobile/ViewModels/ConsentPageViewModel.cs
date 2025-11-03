using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace EchoSense.Mobile.ViewModels;

public class ConsentPageViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _hasReadPrivacyPolicy;
    public bool HasReadPrivacyPolicy
    {
        get => _hasReadPrivacyPolicy;
        set => SetProperty(ref _hasReadPrivacyPolicy, value);
    }

    private bool _acceptDataCollection;
    public bool AcceptDataCollection
    {
        get => _acceptDataCollection;
        set => SetProperty(ref _acceptDataCollection, value);
    }

    private bool _acceptLocationTracking;
    public bool AcceptLocationTracking
    {
        get => _acceptLocationTracking;
        set => SetProperty(ref _acceptLocationTracking, value);
    }

    private bool _acceptAudioRecording;
    public bool AcceptAudioRecording
    {
        get => _acceptAudioRecording;
        set => SetProperty(ref _acceptAudioRecording, value);
    }

    private bool _acceptDataRetention;
    public bool AcceptDataRetention
    {
        get => _acceptDataRetention;
        set => SetProperty(ref _acceptDataRetention, value);
    }

    public bool AllConsentsGiven =>
        HasReadPrivacyPolicy &&
        AcceptDataCollection &&
        AcceptLocationTracking &&
        AcceptAudioRecording &&
        AcceptDataRetention;

    public ICommand ContinueCommand { get; }
    public ICommand ViewPrivacyPolicyCommand { get; }
    public ICommand ViewDataRetentionPolicyCommand { get; }

    public string PrivacyPolicyText { get; } = """
        DATENSCHUTZERKLÄRUNG FÜR ECHOSENSE

        1. ZWECK DER DATENVERARBEITUNG
        EchoSense sammelt Audiodaten und Standortinformationen ausschließlich zum Zweck der Dokumentation von Lärmbelästigungen für rechtliche und administrative Verfahren.

        2. ARTEN DER VERARBEITETEN DATEN
        - Kurze Audioaufnahmen (10-60 Sekunden)
        - Geografische Koordinaten (optional)
        - Zeitstempel der Aufnahmen
        - Klassifizierungsergebnisse der KI
        - Benutzerkonto-Informationen

        3. RECHTSGRUNDLAGE (DSGVO)
        - Art. 6 Abs. 1 lit. a: Einwilligung des Betroffenen
        - Art. 6 Abs. 1 lit. f: Berechtigte Interessen (Lärmschutz)

        4. DATENSPEICHERUNG UND -RETENTION
        - Audiodaten: Maximal 90 Tage
        - Berichte: 90 Tage nach Erstellung
        - Automatische Löschung nach Ablauf der Frist

        5. KEINE SPRACHERERKENNUNG
        EchoSense führt KEINE Spracherkennung oder Identifikation von Personen durch. Die KI klassifiziert nur die Art des Geräuschs.

        6. IHRE RECHTE
        - Recht auf Auskunft (Art. 15 DSGVO)
        - Recht auf Berichtigung (Art. 16 DSGVO)
        - Recht auf Löschung (Art. 17 DSGVO)
        - Recht auf Datenübertragbarkeit (Art. 20 DSGVO)
        - Widerrufsrecht der Einwilligung

        7. DATENSCHUTZ-KONTAKT
        Bei Fragen zum Datenschutz: privacy@echosense.app

        Diese Einwilligung können Sie jederzeit widerrufen.
        """;

    public string DataRetentionText { get; } = """
        DATENAUFBEWAHRUNG UND -LÖSCHUNG

        1. AUFBEWAHRUNGSFRISTEN
        - Audioaufnahmen: 90 Tage ab Aufnahmedatum
        - Lärmberichte: 90 Tage ab Erstellung
        - Benutzerdaten: Bis zur Löschung des Kontos

        2. AUTOMATISCHE LÖSCHUNG
        - Tägliche Überprüfung abgelaufener Daten
        - Sichere Löschung ohne Wiederherstellungsmöglichkeit
        - Benachrichtigung vor Löschung (7 Tage vorher)

        3. VORZEITIGE LÖSCHUNG
        Sie können jederzeit die Löschung Ihrer Daten beantragen:
        - Sofortige Löschung auf Anfrage
        - Bestätigung der Löschung per E-Mail
        - Keine Aufbewahrung von Sicherungskopien

        4. GESETZLICHE AUFBEWAHRUNG
        In besonderen Fällen können längere Aufbewahrungsfristen gelten:
        - Laufende Gerichtsverfahren
        - Behördliche Anordnungen
        - Strafverfahren

        5. DATENEXPORT
        Vor der Löschung können Sie Ihre Daten exportieren:
        - PDF-Berichte herunterladen
        - Metadaten als JSON-Datei
        - Audiodateien (falls gewünscht)

        Durch die Nutzung von EchoSense stimmen Sie diesen Richtlinien zu.
        """;

    public ConsentPageViewModel()
    {
        ContinueCommand = new Command(OnContinue, () => AllConsentsGiven);
        ViewPrivacyPolicyCommand = new Command(async () => await ViewPrivacyPolicy());
        ViewDataRetentionPolicyCommand = new Command(async () => await ViewDataRetentionPolicy());

        // Watch for property changes to update command state
        PropertyChanged += (s, e) =>
        {
            if (e.PropertyName != nameof(AllConsentsGiven))
            {
                OnPropertyChanged(nameof(AllConsentsGiven));
                ((Command)ContinueCommand).ChangeCanExecute();
            }
        };
    }

    private async Task ViewPrivacyPolicy()
    {
        await Shell.Current.DisplayAlert(
            "Datenschutzerklärung",
            PrivacyPolicyText,
            "Schließen");
    }

    private async Task ViewDataRetentionPolicy()
    {
        await Shell.Current.DisplayAlert(
            "Datenaufbewahrung",
            DataRetentionText,
            "Schließen");
    }

    private async void OnContinue()
    {
        if (!AllConsentsGiven)
        {
            await Shell.Current.DisplayAlert(
                "Einwilligung erforderlich",
                "Bitte stimmen Sie allen Datenschutzbestimmungen zu, um fortzufahren.",
                "OK");
            return;
        }

        // Store consent preferences
        Preferences.Set("consent_given", true);
        Preferences.Set("consent_date", DateTime.UtcNow.ToString("O"));
        Preferences.Set("consent_privacy_policy", HasReadPrivacyPolicy);
        Preferences.Set("consent_data_collection", AcceptDataCollection);
        Preferences.Set("consent_location", AcceptLocationTracking);
        Preferences.Set("consent_audio", AcceptAudioRecording);
        Preferences.Set("consent_retention", AcceptDataRetention);

        // Navigate to main app
        await Shell.Current.GoToAsync("//Main");
    }

    protected bool SetProperty<T>(ref T backingStore, T value, [CallerMemberName] string propertyName = "")
    {
        if (EqualityComparer<T>.Default.Equals(backingStore, value))
            return false;

        backingStore = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}