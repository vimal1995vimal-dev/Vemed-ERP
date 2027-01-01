using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using VemedERP.Api.Data;

#nullable disable

namespace VemedERP.Api.Migrations
{
    [DbContext(typeof(VemedDbContext))]
    [Migration("20270101090000_AddReportingManager")]
    public partial class AddReportingManager : Migration
    {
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