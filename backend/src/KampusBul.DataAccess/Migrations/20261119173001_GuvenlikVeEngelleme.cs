using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampusBul.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class GuvenlikVeEngelleme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "GuvenlikBirimindenAlindi",
                table: "TeslimKayitlari",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "GuvenligeBirakildi",
                table: "Esyalar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "GuvenligeBirakmaTarihi",
                table: "Esyalar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EngelleyenKullaniciId",
                table: "Eslesmeler",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Eslesmeler_EngelleyenKullaniciId",
                table: "Eslesmeler",
                column: "EngelleyenKullaniciId");

            migrationBuilder.AddForeignKey(
                name: "FK_Eslesmeler_Kullanicilar_EngelleyenKullaniciId",
                table: "Eslesmeler",
                column: "EngelleyenKullaniciId",
                principalTable: "Kullanicilar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Eslesmeler_Kullanicilar_EngelleyenKullaniciId",
                table: "Eslesmeler");

            migrationBuilder.DropIndex(
                name: "IX_Eslesmeler_EngelleyenKullaniciId",
                table: "Eslesmeler");

            migrationBuilder.DropColumn(
                name: "GuvenlikBirimindenAlindi",
                table: "TeslimKayitlari");

            migrationBuilder.DropColumn(
                name: "GuvenligeBirakildi",
                table: "Esyalar");

            migrationBuilder.DropColumn(
                name: "GuvenligeBirakmaTarihi",
                table: "Esyalar");

            migrationBuilder.DropColumn(
                name: "EngelleyenKullaniciId",
                table: "Eslesmeler");
        }
    }
}
