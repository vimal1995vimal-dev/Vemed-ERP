using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VemedERP.Api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateVemedSchema_e754066 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddForeignKey(
                name: "FK_Employees_AspNetUsers_UserId",
                schema: "hr",
                table: "Employees",
                column: "UserId",
                principalSchema: "hr",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Employees_AspNetUsers_UserId",
                schema: "hr",
                table: "Employees");
        }
    }
}
