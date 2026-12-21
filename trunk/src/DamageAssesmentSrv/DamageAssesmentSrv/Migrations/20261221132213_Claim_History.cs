using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DamageAssesmentSrv.Migrations
{
    /// <inheritdoc />
    public partial class Claim_History : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Corporations",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Corporations",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.AlterColumn<int>(
                name: "Version",
                table: "Claims",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.CreateTable(
                name: "ClaimHistories",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClaimId = table.Column<Guid>(type: "uuid", nullable: false),
                    CorporationId = table.Column<int>(type: "integer", nullable: false),
                    ExternalOrderId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CountryId = table.Column<int>(type: "integer", nullable: false),
                    DamageTypeId = table.Column<int>(type: "integer", nullable: false),
                    EstimatedDamageAmount = table.Column<decimal>(type: "numeric", nullable: false),
                    IncidentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsEmergency = table.Column<bool>(type: "boolean", nullable: false),
                    Route = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    RoutingReason = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ClaimUpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaimHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClaimHistories_Claims_ClaimId",
                        column: x => x.ClaimId,
                        principalTable: "Claims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClaimDocumentHistories",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClaimHistoryId = table.Column<long>(type: "bigint", nullable: false),
                    DocumentTypeId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaimDocumentHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClaimDocumentHistories_ClaimHistories_ClaimHistoryId",
                        column: x => x.ClaimHistoryId,
                        principalTable: "ClaimHistories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClaimDocumentHistories_DocumentTypes_DocumentTypeId",
                        column: x => x.DocumentTypeId,
                        principalTable: "DocumentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClaimDocumentHistories_ClaimHistoryId",
                table: "ClaimDocumentHistories",
                column: "ClaimHistoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimDocumentHistories_DocumentTypeId",
                table: "ClaimDocumentHistories",
                column: "DocumentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimHistories_ClaimId_Version",
                table: "ClaimHistories",
                columns: new[] { "ClaimId", "Version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClaimDocumentHistories");

            migrationBuilder.DropTable(
                name: "ClaimHistories");

            migrationBuilder.AlterColumn<long>(
                name: "Version",
                table: "Claims",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.InsertData(
                table: "Corporations",
                columns: new[] { "Id", "ApiKeyHash", "IsActive", "Name", "OverrideCountryCode", "OverrideThreshold" },
                values: new object[,]
                {
                    { 1, "1C27B140B990A873CD725B9E33693B7869EC63E171392B476CE984517A82C70D", true, "Insurance Company A", "", null },
                    { 2, "42B7114B043A33AA06EA053ABE950AFF505722ED6D47BD916244C1C484B45012", true, "Insurance Company B", "DE", 5000m }
                });
        }
    }
}
