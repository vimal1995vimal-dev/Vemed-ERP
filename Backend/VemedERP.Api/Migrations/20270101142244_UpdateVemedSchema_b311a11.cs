using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VemedERP.Api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateVemedSchema_b311a11 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ManagementApprovedByUserId",
                schema: "hr",
                table: "PayrollEntries",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ManagementApprovedUtc",
                schema: "hr",
                table: "PayrollEntries",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ManagementApprovedByUserId",
                schema: "hr",
                table: "PayrollEntries");

            migrationBuilder.DropColumn(
                name: "ManagementApprovedUtc",
                schema: "hr",
                table: "PayrollEntries");
        }
    }
}
