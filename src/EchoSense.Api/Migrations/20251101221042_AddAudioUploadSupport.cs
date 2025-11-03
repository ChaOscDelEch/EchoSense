using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EchoSense.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAudioUploadSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DailyAudioUploadCount",
                table: "Users",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastUploadResetDate",
                table: "Users",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AnalysisLocation",
                table: "AiConversations",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AudioFileId",
                table: "AiConversations",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BuildingType",
                table: "AiConversations",
                type: "TEXT",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "IncidentTime",
                table: "AiConversations",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MlClassificationJson",
                table: "AiConversations",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AudioFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ReportId = table.Column<Guid>(type: "TEXT", nullable: true),
                    FileName = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    FilePath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    FileType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    MimeType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    FileSizeBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    FileHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    AnalyzedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    MlClassificationJson = table.Column<string>(type: "TEXT", nullable: true),
                    AiConversationId = table.Column<Guid>(type: "TEXT", nullable: true),
                    UploadLocation = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    IncidentTime = table.Column<DateTime>(type: "TEXT", nullable: true),
                    BuildingType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AudioFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AudioFiles_Reports_ReportId",
                        column: x => x.ReportId,
                        principalTable: "Reports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_AudioFiles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiConversations_AudioFileId",
                table: "AiConversations",
                column: "AudioFileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AudioFiles_ExpiresAt",
                table: "AudioFiles",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_AudioFiles_FileHash",
                table: "AudioFiles",
                column: "FileHash");

            migrationBuilder.CreateIndex(
                name: "IX_AudioFiles_IsDeleted",
                table: "AudioFiles",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AudioFiles_ReportId",
                table: "AudioFiles",
                column: "ReportId");

            migrationBuilder.CreateIndex(
                name: "IX_AudioFiles_UploadedAt",
                table: "AudioFiles",
                column: "UploadedAt");

            migrationBuilder.CreateIndex(
                name: "IX_AudioFiles_UserId",
                table: "AudioFiles",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AiConversations_AudioFiles_AudioFileId",
                table: "AiConversations",
                column: "AudioFileId",
                principalTable: "AudioFiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AiConversations_AudioFiles_AudioFileId",
                table: "AiConversations");

            migrationBuilder.DropTable(
                name: "AudioFiles");

            migrationBuilder.DropIndex(
                name: "IX_AiConversations_AudioFileId",
                table: "AiConversations");

            migrationBuilder.DropColumn(
                name: "DailyAudioUploadCount",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LastUploadResetDate",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "AnalysisLocation",
                table: "AiConversations");

            migrationBuilder.DropColumn(
                name: "AudioFileId",
                table: "AiConversations");

            migrationBuilder.DropColumn(
                name: "BuildingType",
                table: "AiConversations");

            migrationBuilder.DropColumn(
                name: "IncidentTime",
                table: "AiConversations");

            migrationBuilder.DropColumn(
                name: "MlClassificationJson",
                table: "AiConversations");
        }
    }
}
