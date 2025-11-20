using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using EchoSense.Shared.Models;
using System.Text.Json;

namespace EchoSense.Api.Services;

// Extended in IServices.cs; implementation remains here.

public class PdfReportService : IPdfReportService
{
    // Simple DTO for ML Classification data
    private class MlClassificationData
    {
        public string? Classification { get; set; }
        public double? Confidence { get; set; }
        public long? ProcessingTimeMs { get; set; }
    }

    public Task<byte[]> GenerateAudioAnalysisReportAsync(AudioFile audioFile, string language = "de")
    {
        var isGerman = language == "de";

        QuestPDF.Settings.License = LicenseType.Community;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Calibri"));

                page.Header().Element(c => ComposeHeader(c, audioFile, isGerman));
                page.Content().Element(c => ComposeContent(c, audioFile, isGerman));
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span(isGerman ? "Seite " : "Page ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        });

        var pdfBytes = document.GeneratePdf();
        return Task.FromResult(pdfBytes);
    }

    public Task<byte[]> GenerateLegalAdviceReportAsync(EchoSense.Shared.DTOs.LegalAdviceReportRequest request, string language = "de")
    {
        var isGerman = language == "de";

        QuestPDF.Settings.License = LicenseType.Community;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Calibri"));

                page.Header().Column(header =>
                {
                    header.Item().Text(isGerman ? "EchoSense - Rechtsberatung" : "EchoSense - Legal Advice")
                        .Bold().FontSize(20).FontColor(Colors.Blue.Darken2);
                    header.Item().PaddingTop(5).Text(text =>
                    {
                        text.Span(isGerman ? "Erstellt am: " : "Generated on: ").Bold();
                        text.Span(DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"));
                    });
                });

                page.Content().Column(column =>
                {
                    column.Item().PaddingBottom(10).Background(Colors.Blue.Lighten3).Padding(8)
                        .Text(isGerman ? "Fallübersicht" : "Case Overview").Bold();

                    var overview = new Dictionary<string, string>
                    {
                        [isGerman ? "Lärmtyp" : "Noise Type"] = request.NoiseType,
                        [isGerman ? "Tageszeit" : "Time of Day"] = request.TimeOfDay,
                        [isGerman ? "Dauer (Minuten)" : "Duration (minutes)"] = request.DurationMinutes.ToString(),
                        [isGerman ? "Gebäudetyp" : "Location Type"] = request.LocationType,
                        [isGerman ? "Vorherige Beschwerden" : "Previous Complaints"] = request.PreviousComplaints.ToString()
                    };
                    column.Item().Element(ComposeKeyValueTable(overview));

                    column.Item().PaddingTop(15).Background(Colors.Blue.Lighten3).Padding(8)
                        .Text(isGerman ? "Einschätzung" : "Assessment").Bold();
                    column.Item().PaddingTop(5).Text(request.Advice);

                    column.Item().PaddingTop(15).Background(Colors.Blue.Lighten3).Padding(8)
                        .Text(isGerman ? "Rechtsgrundlagen" : "Legal Basis").Bold();
                    column.Item().PaddingTop(5).Text(request.LegalBasis);

                    column.Item().PaddingTop(15).Background(Colors.Blue.Lighten3).Padding(8)
                        .Text(isGerman ? "Empfohlene Schritte" : "Recommended Steps").Bold();
                    column.Item().PaddingTop(5).Text(request.NextSteps);

                    column.Item().PaddingTop(15).Background(Colors.Blue.Lighten3).Padding(8)
                        .Text(isGerman ? "Mieterrechte" : "Tenant Rights").Bold();
                    column.Item().PaddingTop(5).Text(request.TenantRights);
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span(isGerman ? "Seite " : "Page ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        });

        var bytes = document.GeneratePdf();
        return Task.FromResult(bytes);
    }

    private void ComposeHeader(IContainer container, AudioFile audioFile, bool isGerman)
    {
        container.Column(column =>
        {
            column.Item().Text(isGerman ? "EchoSense - Audio-Analyse-Bericht" : "EchoSense - Audio Analysis Report")
                .Bold().FontSize(20).FontColor(Colors.Blue.Darken2);

            column.Item().PaddingTop(5).Text(text =>
            {
                text.Span(isGerman ? "Berichts-ID: " : "Report ID: ").Bold();
                text.Span(audioFile.Id.ToString());
            });

            column.Item().Text(text =>
            {
                text.Span(isGerman ? "Erstellt am: " : "Generated on: ").Bold();
                text.Span(DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"));
            });

            column.Item().PaddingTop(10).PaddingBottom(10).BorderBottom(1).BorderColor(Colors.Grey.Medium);

            column.Item().PaddingTop(5).Text(isGerman
                ? "Dieser Bericht wurde automatisch generiert und dient als Nachweis der durchgeführten Audio-Analyse. Die enthaltenen Informationen sind rechtsverbindlich und können als Beweismittel verwendet werden."
                : "This report was automatically generated and serves as proof of the conducted audio analysis. The information contained herein is legally binding and can be used as evidence.")
                .FontSize(9).Italic();
        });
    }

    private void ComposeContent(IContainer container, AudioFile audioFile, bool isGerman)
    {
        container.Column(column =>
        {
            // Section 1: Audio File Information
            column.Item().PaddingTop(20).Element(c =>
            {
                var table = new Dictionary<string, string>
                {
                    [isGerman ? "Dateiname" : "Filename"] = audioFile.FileName,
                    [isGerman ? "Hochgeladen am" : "Uploaded on"] = audioFile.UploadedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"),
                    [isGerman ? "Dateigröße" : "File Size"] = FormatFileSize(audioFile.FileSizeBytes),
                    [isGerman ? "Format" : "Format"] = audioFile.FileType?.ToUpper() ?? "UNKNOWN",
                    [isGerman ? "SHA-256 Hash" : "SHA-256 Hash"] = audioFile.FileHash ?? "N/A"
                };
                if (audioFile.AnalyzedAt.HasValue)
                {
                    table.Add(isGerman ? "Analysiert am" : "Analyzed on", audioFile.AnalyzedAt.Value.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"));
                }
                ComposeSection(c, isGerman ? "1. Audiodatei-Informationen" : "1. Audio File Information", ComposeKeyValueTable(table));
            });

            // Section 2: ML Classification Results
            if (!string.IsNullOrEmpty(audioFile.MlClassificationJson))
            {
                try
                {
                    var mlClassification = JsonSerializer.Deserialize<MlClassificationData>(audioFile.MlClassificationJson);
                    if (mlClassification != null)
                    {
                        column.Item().PaddingTop(15).Element(c =>
                        {
                            ComposeSection(c,
                                isGerman ? "2. KI-Klassifizierungsergebnisse" : "2. AI Classification Results",
                                ComposeClassificationSection(mlClassification, isGerman));
                        });
                    }
                }
                catch (JsonException)
                {
                    // Skip if JSON is invalid
                }
            }

            // Section 3: Context Information
            if (!string.IsNullOrEmpty(audioFile.UploadLocation) || audioFile.IncidentTime.HasValue || !string.IsNullOrEmpty(audioFile.BuildingType))
            {
                column.Item().PaddingTop(15).Element(c =>
                {
                    ComposeSection(c,
                        isGerman ? "3. Kontextinformationen" : "3. Context Information",
                        ComposeContextSection(audioFile, isGerman));
                });
            }

            // Section 4: AI Legal Analysis
            if (audioFile.AiConversation != null)
            {
                column.Item().PaddingTop(15).Element(c =>
                {
                    ComposeSection(c,
                        isGerman ? "4. KI-Rechtsanalyse" : "4. AI Legal Analysis",
                        ComposeAiAnalysisSection(audioFile.AiConversation, isGerman));
                });
            }

            // Section 5: German Law References
            column.Item().PaddingTop(15).Element(c =>
            {
                ComposeSection(c,
                    isGerman ? "5. Relevante Rechtsgrundlagen" : "5. Relevant Legal Framework",
                    ComposeLegalReferences(isGerman));
            });

            // Section 6: Chain of Custody
            column.Item().PaddingTop(15).Element(c =>
            {
                ComposeSection(c,
                    isGerman ? "6. Beweiskette (Chain of Custody)" : "6. Chain of Custody",
                    ComposeChainOfCustody(audioFile, isGerman));
            });
        });
    }

    private void ComposeSection(IContainer container, string title, Action<IContainer> body)
    {
        container.Column(column =>
        {
            column.Item().Background(Colors.Blue.Lighten3).Padding(8).Text(title).Bold().FontSize(12);
            column.Item().PaddingTop(10).Element(body);
        });
    }

    private Action<IContainer> ComposeKeyValueTable(Dictionary<string, string> data)
    {
        return container =>
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(3);
                });

                foreach (var kvp in data)
                {
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .Text(kvp.Key).Bold();
                    table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .Text(kvp.Value);
                }
            });
        };
    }

    private Action<IContainer> ComposeClassificationSection(MlClassificationData classification, bool isGerman)
    {
        return container =>
        {
            var table = new Dictionary<string, string>();

            if (!string.IsNullOrEmpty(classification.Classification))
            {
                table.Add(
                    isGerman ? "Klassifizierung" : "Classification",
                    classification.Classification);
            }

            if (classification.Confidence.HasValue)
            {
                table.Add(
                    isGerman ? "Konfidenz" : "Confidence",
                    $"{classification.Confidence.Value:P2}");
            }

            if (classification.ProcessingTimeMs.HasValue)
            {
                table.Add(
                    isGerman ? "Verarbeitungszeit" : "Processing Time",
                    $"{classification.ProcessingTimeMs.Value} ms");
            }

            // Inline table composition to avoid nested container closures
            container.Table(tbl =>
            {
                tbl.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(3);
                });

                foreach (var kvp in table)
                {
                    tbl.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .Text(kvp.Key).Bold();
                    tbl.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .Text(kvp.Value);
                }
            });
        };
    }

    private Action<IContainer> ComposeContextSection(AudioFile audioFile, bool isGerman)
    {
        return container =>
        {
            var table = new Dictionary<string, string>();

            if (!string.IsNullOrEmpty(audioFile.UploadLocation))
            {
                table.Add(
                    isGerman ? "Standort" : "Location",
                    audioFile.UploadLocation);
            }

            if (audioFile.IncidentTime.HasValue)
            {
                table.Add(
                    isGerman ? "Vorfall-Zeit" : "Incident Time",
                    audioFile.IncidentTime.Value.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"));
            }

            if (!string.IsNullOrEmpty(audioFile.BuildingType))
            {
                table.Add(
                    isGerman ? "Gebäudetyp" : "Building Type",
                    audioFile.BuildingType);
            }

            // Inline table composition to avoid nested container closures
            container.Table(tbl =>
            {
                tbl.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(3);
                });

                foreach (var kvp in table)
                {
                    tbl.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .Text(kvp.Key).Bold();
                    tbl.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .Text(kvp.Value);
                }
            });
        };
    }

    private Action<IContainer> ComposeAiAnalysisSection(AiConversation conversation, bool isGerman)
    {
        return container =>
        {
            container.Column(column =>
            {
                var table = new Dictionary<string, string>
                {
                    [isGerman ? "Konversations-ID" : "Conversation ID"] = conversation.Id.ToString(),
                    [isGerman ? "Gestartet am" : "Started on"] = conversation.StartedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"),
                    [isGerman ? "Tokens verwendet" : "Tokens used"] = conversation.TotalTokensUsed.ToString(),
                    [isGerman ? "Modell" : "Model"] = conversation.ModelUsed
                };

                if (conversation.EndedAt.HasValue)
                {
                    table.Add(
                        isGerman ? "Beendet am" : "Ended on",
                        conversation.EndedAt.Value.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"));
                }

                // Inline table composition to avoid nested container closures
                column.Item().Table(tbl =>
                {
                    tbl.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(3);
                    });

                    foreach (var kvp in table)
                    {
                        tbl.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                            .Text(kvp.Key).Bold();
                        tbl.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                            .Text(kvp.Value);
                    }
                });

                if (conversation.Messages?.Any() == true)
                {
                    column.Item().PaddingTop(10).Text(isGerman ? "Konversationsverlauf:" : "Conversation History:")
                        .Bold();

                    // Sort messages in memory after loading from DB
                    var sortedMessages = conversation.Messages.OrderBy(m => m.Timestamp).ToList();

                    foreach (var message in sortedMessages)
                    {
                        column.Item().PaddingTop(5).Column(innerColumn =>
                        {
                            innerColumn.Item().Text(text =>
                            {
                                text.Span($"[{message.Timestamp.ToLocalTime():HH:mm:ss}] ").FontSize(9);
                                text.Span(message.Role == "user" ? (isGerman ? "Benutzer: " : "User: ") : "AI: ").Bold();
                            });

                            innerColumn.Item().PaddingLeft(20).Text(message.Content ?? "")
                                .FontSize(10);
                        });
                    }
                }
            });
        };
    }

    private Action<IContainer> ComposeLegalReferences(bool isGerman)
    {
        return container =>
        {
            container.Column(column =>
            {
                if (isGerman)
                {
                    column.Item().Text("Relevante deutsche Rechtsnormen:").Bold();
                    column.Item().PaddingTop(5).Text("• BGB § 535: Inhalt und Hauptpflichten des Mietvertrags (Vermieter muss Gebrauch gewährleisten)");
                    column.Item().Text("• BGB § 536: Mietminderung bei Mängeln (Lärmbelästigung = Mangel)");
                    column.Item().Text("• TA Lärm: Grenzwerte für Geräuschimmissionen (tags: 55 dB(A), nachts: 40 dB(A) für Wohngebiete)");
                    column.Item().Text("• BImSchG: Bundes-Immissionsschutzgesetz (Schutz vor schädlichen Umwelteinwirkungen)");
                }
                else
                {
                    column.Item().Text("Relevant German Legal Norms:").Bold();
                    column.Item().PaddingTop(5).Text("• BGB § 535: Content and main obligations of rental agreement (landlord must ensure usability)");
                    column.Item().Text("• BGB § 536: Rent reduction for defects (noise pollution = defect)");
                    column.Item().Text("• TA Lärm: Limits for noise emissions (day: 55 dB(A), night: 40 dB(A) for residential areas)");
                    column.Item().Text("• BImSchG: Federal Immission Control Act (protection from harmful environmental impacts)");
                }
            });
        };
    }

    private Action<IContainer> ComposeChainOfCustody(AudioFile audioFile, bool isGerman)
    {
        return container =>
        {
            var table = new Dictionary<string, string>
            {
                [isGerman ? "Erfasst am" : "Captured on"] = audioFile.UploadedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"),
                [isGerman ? "Benutzer-ID" : "User ID"] = audioFile.UserId.ToString(),
                [isGerman ? "Dateipfad" : "File path"] = audioFile.FilePath,
                [isGerman ? "SHA-256 Hash" : "SHA-256 Hash"] = audioFile.FileHash ?? "N/A",
                [isGerman ? "Status" : "Status"] = audioFile.IsDeleted
                    ? (isGerman ? "Gelöscht" : "Deleted")
                    : (isGerman ? "Aktiv" : "Active")
            };

            if (audioFile.ExpiresAt != default)
            {
                table.Add(
                    isGerman ? "Läuft ab am" : "Expires on",
                    audioFile.ExpiresAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"));
            }

            // Inline table composition to avoid nested container closures
            container.Table(tbl =>
            {
                tbl.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(3);
                });

                foreach (var kvp in table)
                {
                    tbl.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .Text(kvp.Key).Bold();
                    tbl.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .Text(kvp.Value);
                }
            });

            container.PaddingTop(10).Text(isGerman
                ? "Die Integrität dieser Datei kann durch Verifizierung des SHA-256 Hash überprüft werden. Jede Änderung der Datei würde einen anderen Hash erzeugen."
                : "The integrity of this file can be verified by checking the SHA-256 hash. Any modification of the file would produce a different hash.")
                .FontSize(9).Italic();
        };
    }

    private string FormatFileSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}
