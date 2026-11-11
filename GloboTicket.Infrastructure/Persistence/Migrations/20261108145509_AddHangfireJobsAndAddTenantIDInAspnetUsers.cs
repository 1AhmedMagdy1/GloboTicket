using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GloboTicket.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHangfireJobsAndAddTenantIDInAspnetUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApplicationUserId1",
                table: "PhoneNumbers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "AspNetUsers",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<bool>(
                name: "IsSuspended",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TenantID",
                table: "AspNetUsers",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserProfileID",
                table: "AspNetUsers",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    ID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserID = table.Column<string>(type: "text", nullable: false),
                    TokenHash = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.ID);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_AspNetUsers_UserID",
                        column: x => x.UserID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SuspensionLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AffectedUserId = table.Column<string>(type: "text", nullable: false),
                    SuspensionActorID = table.Column<string>(type: "text", nullable: false),
                    UnsuspensionActorID = table.Column<string>(type: "text", nullable: true),
                    SuspendedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UnsuspendedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    ApplicationUserId = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SuspensionLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SuspensionLogs_AspNetUsers_AffectedUserId",
                        column: x => x.AffectedUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SuspensionLogs_AspNetUsers_ApplicationUserId",
                        column: x => x.ApplicationUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SuspensionLogs_AspNetUsers_SuspensionActorID",
                        column: x => x.SuspensionActorID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SuspensionLogs_AspNetUsers_UnsuspensionActorID",
                        column: x => x.UnsuspensionActorID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PhoneNumbers_ApplicationUserId1",
                table: "PhoneNumbers",
                column: "ApplicationUserId1");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserID",
                table: "RefreshTokens",
                column: "UserID",
                unique: true,
                filter: "\"RevokedAt\" is Null");

            migrationBuilder.CreateIndex(
                name: "IX_SuspensionLogs_AffectedUserId",
                table: "SuspensionLogs",
                column: "AffectedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SuspensionLogs_ApplicationUserId",
                table: "SuspensionLogs",
                column: "ApplicationUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SuspensionLogs_SuspensionActorID",
                table: "SuspensionLogs",
                column: "SuspensionActorID");

            migrationBuilder.CreateIndex(
                name: "IX_SuspensionLogs_UnsuspensionActorID",
                table: "SuspensionLogs",
                column: "UnsuspensionActorID");

            migrationBuilder.AddForeignKey(
                name: "FK_PhoneNumbers_AspNetUsers_ApplicationUserId1",
                table: "PhoneNumbers",
                column: "ApplicationUserId1",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PhoneNumbers_AspNetUsers_ApplicationUserId1",
                table: "PhoneNumbers");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropTable(
                name: "SuspensionLogs");

            migrationBuilder.DropIndex(
                name: "IX_PhoneNumbers_ApplicationUserId1",
                table: "PhoneNumbers");

            migrationBuilder.DropColumn(
                name: "ApplicationUserId1",
                table: "PhoneNumbers");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "IsSuspended",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "TenantID",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "UserProfileID",
                table: "AspNetUsers");
        }
    }
}
