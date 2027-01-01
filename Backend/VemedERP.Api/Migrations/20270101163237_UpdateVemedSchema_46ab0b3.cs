using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VemedERP.Api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateVemedSchema_46ab0b3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Older PostgreSQL migration histories may not contain this legacy
            // document-approval column/index. Make the cleanup idempotent.
            migrationBuilder.Sql(
                "DROP INDEX IF EXISTS hr.\\"IX_EmployeeDocuments_ManagementApprovedByUserId\\";");

            migrationBuilder.Sql(
                "ALTER TABLE hr.\\"EmployeeDocuments\\" DROP COLUMN IF EXISTS \\"ManagementApprovedByUserId\\";");

            migrationBuilder.AlterColumn<string>(
                name: "FinalizedByUserId",
                schema: "hr",
                table: "PayrollEntries",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(450)",
                oldMaxLength: 450,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "FinalizedByUserId",
                schema: "hr",
                table: "PayrollEntries",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ManagementApprovedByUserId",
                schema: "hr",
                table: "EmployeeDocuments",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeDocuments_ManagementApprovedByUserId",
                schema: "hr",
                table: "EmployeeDocuments",
                column: "ManagementApprovedByUserId");
        }
    }
}
