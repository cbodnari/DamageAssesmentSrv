using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DamageAssesmentSrv.Migrations
{
    /// <inheritdoc />
    public partial class AddAssessmentRouting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CorporationDamageType_Corporations_CorporationId",
                table: "CorporationDamageType");

            migrationBuilder.DropForeignKey(
                name: "FK_CorporationDamageType_DamageTypes_DamageTypeId",
                table: "CorporationDamageType");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CorporationDamageType",
                table: "CorporationDamageType");

            migrationBuilder.DropColumn(
                name: "Override",
                table: "Corporations");

            migrationBuilder.RenameTable(
                name: "CorporationDamageType",
                newName: "CorporationDamageTypes");

            migrationBuilder.RenameIndex(
                name: "IX_CorporationDamageType_DamageTypeId",
                table: "CorporationDamageTypes",
                newName: "IX_CorporationDamageTypes_DamageTypeId");

            migrationBuilder.AddColumn<string>(
                name: "OverrideCountryCode",
                table: "Corporations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "OverrideThreshold",
                table: "Corporations",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_CorporationDamageTypes",
                table: "CorporationDamageTypes",
                columns: new[] { "CorporationId", "DamageTypeId" });

            migrationBuilder.UpdateData(
                table: "Corporations",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "OverrideCountryCode", "OverrideThreshold" },
                values: new object[] { "", null });

            migrationBuilder.UpdateData(
                table: "Corporations",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "OverrideCountryCode", "OverrideThreshold" },
                values: new object[] { "DE", 5000m });

            migrationBuilder.AddForeignKey(
                name: "FK_CorporationDamageTypes_Corporations_CorporationId",
                table: "CorporationDamageTypes",
                column: "CorporationId",
                principalTable: "Corporations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CorporationDamageTypes_DamageTypes_DamageTypeId",
                table: "CorporationDamageTypes",
                column: "DamageTypeId",
                principalTable: "DamageTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CorporationDamageTypes_Corporations_CorporationId",
                table: "CorporationDamageTypes");

            migrationBuilder.DropForeignKey(
                name: "FK_CorporationDamageTypes_DamageTypes_DamageTypeId",
                table: "CorporationDamageTypes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CorporationDamageTypes",
                table: "CorporationDamageTypes");

            migrationBuilder.DropColumn(
                name: "OverrideCountryCode",
                table: "Corporations");

            migrationBuilder.DropColumn(
                name: "OverrideThreshold",
                table: "Corporations");

            migrationBuilder.RenameTable(
                name: "CorporationDamageTypes",
                newName: "CorporationDamageType");

            migrationBuilder.RenameIndex(
                name: "IX_CorporationDamageTypes_DamageTypeId",
                table: "CorporationDamageType",
                newName: "IX_CorporationDamageType_DamageTypeId");

            migrationBuilder.AddColumn<string>(
                name: "Override",
                table: "Corporations",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CorporationDamageType",
                table: "CorporationDamageType",
                columns: new[] { "CorporationId", "DamageTypeId" });

            migrationBuilder.UpdateData(
                table: "Corporations",
                keyColumn: "Id",
                keyValue: 1,
                column: "Override",
                value: "");

            migrationBuilder.UpdateData(
                table: "Corporations",
                keyColumn: "Id",
                keyValue: 2,
                column: "Override",
                value: "DE threshold 5000");

            migrationBuilder.AddForeignKey(
                name: "FK_CorporationDamageType_Corporations_CorporationId",
                table: "CorporationDamageType",
                column: "CorporationId",
                principalTable: "Corporations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CorporationDamageType_DamageTypes_DamageTypeId",
                table: "CorporationDamageType",
                column: "DamageTypeId",
                principalTable: "DamageTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
