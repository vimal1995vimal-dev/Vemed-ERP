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
            migrationBuilder.DropIndex(
                name: "IX_EmployeeDocuments_ManagementApprovedByUserId",
                schema: "hr",
                table: "EmployeeDocuments");

            migrationBuilder.DropColumn(
                name: "ManagementApprovedByUserId",
                schema: "hr",
                table: "EmployeeDocuments");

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
