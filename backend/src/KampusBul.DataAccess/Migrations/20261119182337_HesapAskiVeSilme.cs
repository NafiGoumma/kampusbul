using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampusBul.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class HesapAskiVeSilme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AskiyaAlindi",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AskiyaAlmaNedeni",
                table: "Kullanicilar",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AskiyaAlmaTarihi",
                table: "Kullanicilar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SilinmeTarihi",
                table: "Kullanicilar",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AskiyaAlindi",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "AskiyaAlmaNedeni",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "AskiyaAlmaTarihi",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "SilinmeTarihi",
                table: "Kullanicilar");
        }
    }
}
