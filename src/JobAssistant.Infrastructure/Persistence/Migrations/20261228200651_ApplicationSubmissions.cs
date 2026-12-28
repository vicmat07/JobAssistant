using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobAssistant.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ApplicationSubmissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ApplicationJobs is no longer part of the model. It is left in place so its history is not lost.

            migrationBuilder.AlterColumn<string>(
                name: "Skills",
                table: "CandidateProfiles",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "CandidateProfiles",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateTable(
                name: "ApplicationSubmissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Error = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    JobInformation = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MatchAssessment = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationSubmissions", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.ForeignKey(
                        name: "FK_ApplicationSubmissions_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EducationItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Institution = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FromDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ToDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EducationItems", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.ForeignKey(
                        name: "FK_EducationItems_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExperienceItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Employer = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FromDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ToDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Technologies = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExperienceItems", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.ForeignKey(
                        name: "FK_ExperienceItems_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Languages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Language = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Fluency = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Languages", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.ForeignKey(
                        name: "FK_Languages_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ApplicationDrafts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Resume = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CoverLetter = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ValidationReport = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApplicationSubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Documents = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationDrafts", x => x.Id)
                        .Annotation("SqlServer:Clustered", true);
                    table.ForeignKey(
                        name: "FK_ApplicationDrafts_ApplicationSubmissions_ApplicationSubmissionId",
                        column: x => x.ApplicationSubmissionId,
                        principalTable: "ApplicationSubmissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationDrafts_ApplicationSubmissionId",
                table: "ApplicationDrafts",
                column: "ApplicationSubmissionId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationSubmissions_CandidateProfileId",
                table: "ApplicationSubmissions",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationSubmissions_Status",
                table: "ApplicationSubmissions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_EducationItems_CandidateProfileId",
                table: "EducationItems",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_ExperienceItems_CandidateProfileId",
                table: "ExperienceItems",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Languages_CandidateProfileId",
                table: "Languages",
                column: "CandidateProfileId");

            // Move the profile details that used to be JSON columns into the new tables.
            migrationBuilder.Sql(
                """
                INSERT INTO ExperienceItems (Id, Employer, Title, FromDate, ToDate, Description, Technologies, CandidateProfileId)
                SELECT NEWID(), i.Employer, i.Title, i.FromDate, i.ToDate, COALESCE(i.Description, ''), COALESCE(i.Technologies, '[]'), p.Id
                FROM CandidateProfiles p
                CROSS APPLY OPENJSON(p.ExperienceItems) WITH (
                    Employer nvarchar(max), Title nvarchar(max), FromDate datetime2, ToDate datetime2,
                    Description nvarchar(max), Technologies nvarchar(max) AS JSON) i;
                """);

            migrationBuilder.Sql(
                """
                INSERT INTO Languages (Id, Language, Fluency, CandidateProfileId)
                SELECT NEWID(), i.Language,
                    CASE
                        WHEN i.Fluency IN ('Native', 'Beginner', 'Intermediate', 'Advanced') THEN i.Fluency
                        WHEN i.Fluency = 'Fluent' THEN 'Advanced'
                        ELSE 'Intermediate'
                    END,
                    p.Id
                FROM CandidateProfiles p
                CROSS APPLY OPENJSON(p.Languages) WITH (Language nvarchar(max), Fluency nvarchar(max)) i;
                """);

            // Skills used to be plain strings; their proficiency was never recorded.
            migrationBuilder.Sql(
                """
                UPDATE p
                SET Skills = COALESCE(
                    (SELECT s.value AS Name, 'Intermediate' AS Proficiency
                     FROM OPENJSON(p.Skills) s
                     FOR JSON PATH), '[]')
                FROM CandidateProfiles p;
                """);

            migrationBuilder.DropColumn(
                name: "ExperienceItems",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "Languages",
                table: "CandidateProfiles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplicationDrafts");

            migrationBuilder.DropTable(
                name: "EducationItems");

            migrationBuilder.DropTable(
                name: "ExperienceItems");

            migrationBuilder.DropTable(
                name: "Languages");

            migrationBuilder.DropTable(
                name: "ApplicationSubmissions");

            migrationBuilder.AlterColumn<string>(
                name: "Skills",
                table: "CandidateProfiles",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "CandidateProfiles",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<string>(
                name: "ExperienceItems",
                table: "CandidateProfiles",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Languages",
                table: "CandidateProfiles",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
