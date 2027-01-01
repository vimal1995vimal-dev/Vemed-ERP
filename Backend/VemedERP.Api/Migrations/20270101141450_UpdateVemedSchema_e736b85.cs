using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VemedERP.Api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateVemedSchema_e736b85 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReportingManagerEmployeeId",
                schema: "hr",
                table: "Employees",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Employees_ReportingManagerEmployeeId",
                schema: "hr",
                table: "Employees",
                column: "ReportingManagerEmployeeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Employees_Employees_ReportingManagerEmployeeId",
                schema: "hr",
                table: "Employees",
                column: "ReportingManagerEmployeeId",
                principalSchema: "hr",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Employees_Employees_ReportingManagerEmployeeId",
                schema: "hr",
                table: "Employees");

            migrationBuilder.DropIndex(
                name: "IX_Employees_ReportingManagerEmployeeId",
                schema: "hr",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "ReportingManagerEmployeeId",
                schema: "hr",
                table: "Employees");
        }
    }
}
