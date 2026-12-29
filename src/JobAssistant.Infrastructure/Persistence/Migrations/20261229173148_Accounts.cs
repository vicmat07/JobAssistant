using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobAssistant.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Accounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                table: "ProfileImports",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                table: "JobSearches",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                table: "CandidateProfiles",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                table: "ApplicationSubmissions",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserClaims_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_UserTokens_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProfileImports_OwnerId",
                table: "ProfileImports",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearches_OwnerId",
                table: "JobSearches",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateProfiles_OwnerId",
                table: "CandidateProfiles",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationSubmissions_OwnerId",
                table: "ApplicationSubmissions",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_UserClaims_UserId",
                table: "UserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_NormalizedEmail",
                table: "Users",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_Users_NormalizedUserName",
                table: "Users",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            // Data from before there were accounts goes to a user nobody can log in as, so that no account sees it
            // until it is handed over (see the README).
            migrationBuilder.Sql(
                """
                IF EXISTS (SELECT 1 FROM CandidateProfiles) OR EXISTS (SELECT 1 FROM ProfileImports)
                    OR EXISTS (SELECT 1 FROM ApplicationSubmissions) OR EXISTS (SELECT 1 FROM JobSearches)
                    INSERT INTO Users (Id, UserName, NormalizedUserName, EmailConfirmed, PhoneNumberConfirmed,
                        TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
                    VALUES ('00000000-0000-0000-0000-000000000000', 'unassigned', 'UNASSIGNED', 0, 0, 0, 1, 0);
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_ApplicationSubmissions_Users_OwnerId",
                table: "ApplicationSubmissions",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CandidateProfiles_Users_OwnerId",
                table: "CandidateProfiles",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JobSearches_Users_OwnerId",
                table: "JobSearches",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProfileImports_Users_OwnerId",
                table: "ProfileImports",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ApplicationSubmissions_Users_OwnerId",
                table: "ApplicationSubmissions");

            migrationBuilder.DropForeignKey(
                name: "FK_CandidateProfiles_Users_OwnerId",
                table: "CandidateProfiles");

            migrationBuilder.DropForeignKey(
                name: "FK_JobSearches_Users_OwnerId",
                table: "JobSearches");

            migrationBuilder.DropForeignKey(
                name: "FK_ProfileImports_Users_OwnerId",
                table: "ProfileImports");

            migrationBuilder.DropTable(
                name: "UserClaims");

            migrationBuilder.DropTable(
                name: "UserTokens");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropIndex(
                name: "IX_ProfileImports_OwnerId",
                table: "ProfileImports");

            migrationBuilder.DropIndex(
                name: "IX_JobSearches_OwnerId",
                table: "JobSearches");

            migrationBuilder.DropIndex(
                name: "IX_CandidateProfiles_OwnerId",
                table: "CandidateProfiles");

            migrationBuilder.DropIndex(
                name: "IX_ApplicationSubmissions_OwnerId",
                table: "ApplicationSubmissions");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "ProfileImports");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "JobSearches");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "ApplicationSubmissions");
        }
    }
}
