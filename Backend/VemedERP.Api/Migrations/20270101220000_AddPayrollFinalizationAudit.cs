using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using VemedERP.Api.Data;

#nullable disable

namespace VemedERP.Api.Migrations;

[DbContext(typeof(VemedDbContext))]
[Migration("20270101160000_AddPayrollFinalizationAudit")]
public partial class AddPayrollFinalizationAudit : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "FinalizedByUserId",
            schema: "hr",
            table: "PayrollEntries",
            type: "character varying(450)",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "FinalizedUtc",
            schema: "hr",
            table: "PayrollEntries",
            type: "timestamp with time zone",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "FinalizedByUserId", schema: "hr", table: "PayrollEntries");
        migrationBuilder.DropColumn(name: "FinalizedUtc", schema: "hr", table: "PayrollEntries");
    }
}
