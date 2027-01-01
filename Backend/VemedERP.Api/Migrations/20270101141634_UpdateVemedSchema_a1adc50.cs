using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VemedERP.Api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateVemedSchema_a1adc50 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ManagerReviewedByUserId",
                schema: "hr",
                table: "LeaveRequests",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ManagerReviewedUtc",
                schema: "hr",
                table: "LeaveRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ManagerReviewerComment",
                schema: "hr",
                table: "LeaveRequests",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_ManagerReviewedByUserId",
                schema: "hr",
                table: "LeaveRequests",
                column: "ManagerReviewedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_LeaveRequests_AspNetUsers_ManagerReviewedByUserId",
                schema: "hr",
                table: "LeaveRequests",
                column: "ManagerReviewedByUserId",
                principalSchema: "hr",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LeaveRequests_AspNetUsers_ManagerReviewedByUserId",
                schema: "hr",
                table: "LeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_LeaveRequests_ManagerReviewedByUserId",
                schema: "hr",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "ManagerReviewedByUserId",
                schema: "hr",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "ManagerReviewedUtc",
                schema: "hr",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "ManagerReviewerComment",
                schema: "hr",
                table: "LeaveRequests");
        }
    }
}
