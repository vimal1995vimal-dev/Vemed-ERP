using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using VemedERP.Api.Data;

#nullable disable

namespace VemedERP.Api.Migrations;

[DbContext(typeof(VemedDbContext))]
[Migration("20270101150000_AddPayrollApprovalStages")]
public sealed class AddPayrollApprovalStages : Migration
{
 protected override void Up(MigrationBuilder migrationBuilder)
 {
  migrationBuilder.AddColumn<string>(name: "ManagementApprovedByUserId", schema: "hr", table: "PayrollEntries", type: "character varying(450)", maxLength: 450, nullable: true);
  migrationBuilder.AddColumn<DateTime>(name: "ManagementApprovedUtc", schema: "hr", table: "PayrollEntries", type: "timestamp with time zone", nullable: true);
  migrationBuilder.CreateIndex(name: "IX_PayrollEntries_ManagementApprovedByUserId", schema: "hr", table: "PayrollEntries", column: "ManagementApprovedByUserId");
  migrationBuilder.AddForeignKey(name: "FK_PayrollEntries_AspNetUsers_ManagementApprovedByUserId", schema: "hr", table: "PayrollEntries", column: "ManagementApprovedByUserId", principalSchema: "hr", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
 }
 protected override void Down(MigrationBuilder migrationBuilder)
 {
  migrationBuilder.DropForeignKey(name: "FK_PayrollEntries_AspNetUsers_ManagementApprovedByUserId", schema: "hr", table: "PayrollEntries");
  migrationBuilder.DropIndex(name: "IX_PayrollEntries_ManagementApprovedByUserId", schema: "hr", table: "PayrollEntries");
  migrationBuilder.DropColumn(name: "ManagementApprovedByUserId", schema: "hr", table: "PayrollEntries");
  migrationBuilder.DropColumn(name: "ManagementApprovedUtc", schema: "hr", table: "PayrollEntries");
 }
}