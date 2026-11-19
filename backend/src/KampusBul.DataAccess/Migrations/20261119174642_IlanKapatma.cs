using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampusBul.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class IlanKapatma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "KapatmaNedeni",
                table: "Esyalar",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "KapatmaNedeni",
                table: "Esyalar");
        }
    }
}
