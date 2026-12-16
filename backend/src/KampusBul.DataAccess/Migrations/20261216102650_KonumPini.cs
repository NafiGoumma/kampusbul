using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampusBul.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class KonumPini : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Boylam",
                table: "Esyalar",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Enlem",
                table: "Esyalar",
                type: "float",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Boylam",
                table: "Esyalar");

            migrationBuilder.DropColumn(
                name: "Enlem",
                table: "Esyalar");
        }
    }
}
