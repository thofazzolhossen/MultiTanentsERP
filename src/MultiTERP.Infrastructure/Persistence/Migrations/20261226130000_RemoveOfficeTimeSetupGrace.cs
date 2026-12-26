using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveOfficeTimeSetupGrace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EarlyGraceMinutes",
                table: "HrmOfficeTimeSetups");

            migrationBuilder.DropColumn(
                name: "LateGraceMinutes",
                table: "HrmOfficeTimeSetups");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EarlyGraceMinutes",
                table: "HrmOfficeTimeSetups",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "LateGraceMinutes",
                table: "HrmOfficeTimeSetups",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
