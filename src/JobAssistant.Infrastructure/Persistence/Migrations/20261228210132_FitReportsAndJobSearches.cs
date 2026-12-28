using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobAssistant.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FitReportsAndJobSearches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ApplicationSubmissions_CandidateProfileId",
                table: "ApplicationSubmissions");

            migrationBuilder.DropColumn(
                name: "Documents",
                table: "ApplicationDrafts");

            migrationBuilder.RenameColumn(
                name: "MatchAssessment",
                table: "ApplicationSubmissions",
                newName: "FitReport");

            // Older assessments had a score estimated by the model, so there are no points to show per requirement.
            migrationBuilder.Sql(
                """
                UPDATE s
                SET FitReport = (
                    SELECT
                        CAST(JSON_VALUE(s.FitReport, '$.FitScore') AS int) AS FitScore,
                        CASE
                            WHEN CAST(JSON_VALUE(s.FitReport, '$.FitScore') AS int) >= 75 THEN 'Strong'
                            WHEN CAST(JSON_VALUE(s.FitReport, '$.FitScore') AS int) > 50 THEN 'Possible'
                            ELSE 'Weak'
                        END AS Recommendation,
                        'The score was estimated by an earlier version.' AS Summary,
                        JSON_QUERY(COALESCE((
                            SELECT
                                m.SkillName AS Requirement,
                                COALESCE(r.RequirementType, 'Required') AS Type,
                                CASE m.MatchType WHEN 'Match' THEN 'Met' ELSE 'Missing' END AS Verdict,
                                '' AS Explanation,
                                JSON_QUERY(CASE WHEN COALESCE(m.Evidence, '') = '' THEN '[]'
                                    ELSE '[' + (SELECT 'Profile' AS Source, m.Evidence AS Text FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) + ']'
                                END) AS Evidence,
                                0 AS Points,
                                0 AS MaxPoints
                            FROM OPENJSON(s.FitReport, '$.RequirementMatches') WITH (
                                SkillName nvarchar(max), Evidence nvarchar(max), MatchType nvarchar(30)) m
                            OUTER APPLY (
                                SELECT TOP 1 q.RequirementType
                                FROM OPENJSON(s.JobInformation, '$.Requirements') WITH (
                                    Description nvarchar(max), RequirementType nvarchar(30)) q
                                WHERE q.Description = m.SkillName) r
                            FOR JSON PATH), '[]')) AS Requirements,
                        JSON_VALUE(s.FitReport, '$.CreatedAt') AS CreatedAt
                    FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
                FROM ApplicationSubmissions s
                WHERE s.FitReport IS NOT NULL;
                """);

            // Older letters were one text that already includes the greeting and signature.
            migrationBuilder.Sql(
                """
                UPDATE d
                SET CoverLetter = (
                    SELECT
                        COALESCE(JSON_VALUE(d.Resume, '$.CandidateName'), '') AS CandidateName,
                        JSON_VALUE(d.Resume, '$.Email') AS Email,
                        JSON_VALUE(d.Resume, '$.Phone') AS Phone,
                        JSON_VALUE(d.Resume, '$.Location') AS Location,
                        JSON_VALUE(s.JobInformation, '$.Company') AS Company,
                        JSON_VALUE(s.JobInformation, '$.Title') AS JobTitle,
                        '' AS Greeting,
                        d.CoverLetter AS Opening,
                        JSON_QUERY('[]') AS Body,
                        '' AS Closing,
                        '' AS SignOff
                    FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
                FROM ApplicationDrafts d
                JOIN ApplicationSubmissions s ON s.Id = d.ApplicationSubmissionId;
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "JobSearchId",
                table: "ApplicationSubmissions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceJobId",
                table: "ApplicationSubmissions",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "JobSearches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Query = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Region = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MaxResults = table.Column<int>(type: "int", nullable: false),
                    IntervalHours = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    NextRunAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastRunAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobSearches", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.ForeignKey(
                        name: "FK_JobSearches_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationSubmissions_CandidateProfileId_SourceJobId",
                table: "ApplicationSubmissions",
                columns: new[] { "CandidateProfileId", "SourceJobId" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationSubmissions_JobSearchId",
                table: "ApplicationSubmissions",
                column: "JobSearchId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearches_CandidateProfileId",
                table: "JobSearches",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearches_IsActive_NextRunAt",
                table: "JobSearches",
                columns: new[] { "IsActive", "NextRunAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_ApplicationSubmissions_JobSearches_JobSearchId",
                table: "ApplicationSubmissions",
                column: "JobSearchId",
                principalTable: "JobSearches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ApplicationSubmissions_JobSearches_JobSearchId",
                table: "ApplicationSubmissions");

            migrationBuilder.DropTable(
                name: "JobSearches");

            migrationBuilder.DropIndex(
                name: "IX_ApplicationSubmissions_CandidateProfileId_SourceJobId",
                table: "ApplicationSubmissions");

            migrationBuilder.DropIndex(
                name: "IX_ApplicationSubmissions_JobSearchId",
                table: "ApplicationSubmissions");

            migrationBuilder.DropColumn(
                name: "JobSearchId",
                table: "ApplicationSubmissions");

            migrationBuilder.DropColumn(
                name: "SourceJobId",
                table: "ApplicationSubmissions");

            migrationBuilder.RenameColumn(
                name: "FitReport",
                table: "ApplicationSubmissions",
                newName: "MatchAssessment");

            migrationBuilder.AddColumn<string>(
                name: "Documents",
                table: "ApplicationDrafts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationSubmissions_CandidateProfileId",
                table: "ApplicationSubmissions",
                column: "CandidateProfileId");
        }
    }
}
