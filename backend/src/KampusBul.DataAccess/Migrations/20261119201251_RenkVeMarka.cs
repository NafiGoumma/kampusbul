using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampusBul.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class RenkVeMarka : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Marka",
                table: "Esyalar",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Renk",
                table: "Esyalar",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Marka",
                table: "Esyalar");

            migrationBuilder.DropColumn(
                name: "Renk",
                table: "Esyalar");
        }
    }
}
