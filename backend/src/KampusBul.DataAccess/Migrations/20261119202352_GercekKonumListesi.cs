using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KampusBul.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class GercekKonumListesi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 1,
                column: "Ad",
                value: "Teknoloji Fakültesi – Giriş ve Fuaye (A ve B Blok)");

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 3,
                column: "Ad",
                value: "Teknoloji Fakültesi – Seminer ve Toplantı Salonları");

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 4,
                column: "Ad",
                value: "Teknoloji Fakültesi – Bilgisayar Laboratuvarları");

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Ad", "Sira" },
                values: new object[] { "Teknoloji Fakültesi – Kantinler", 6 });

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Ad", "Sira" },
                values: new object[] { "Teknoloji Fakültesi – Diğer Laboratuvarlar", 5 });

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 9,
                column: "Sira",
                value: 10);

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "Ad", "Sira" },
                values: new object[] { "Merkezi Kafeterya (Yemekhane)", 11 });

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "Ad", "Sira" },
                values: new object[] { "Kampüs İçi Tramvay Durakları", 13 });

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 12,
                column: "Sira",
                value: 15);

            migrationBuilder.InsertData(
                table: "Konumlar",
                columns: new[] { "Id", "Ad", "Aktif", "Sira" },
                values: new object[,]
                {
                    { 13, "Spor Tesisleri", true, 12 },
                    { 14, "Diğer Fakülte Binaları", true, 9 },
                    { 15, "Kampüs İçi – Yollar ve Yeşil Alanlar", true, 14 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 1,
                column: "Ad",
                value: "Teknoloji Fakültesi – Giriş ve Fuaye");

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 3,
                column: "Ad",
                value: "Teknoloji Fakültesi – Amfiler");

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 4,
                column: "Ad",
                value: "Teknoloji Fakültesi – Laboratuvarlar");

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Ad", "Sira" },
                values: new object[] { "Teknoloji Fakültesi – Kantin", 5 });

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Ad", "Sira" },
                values: new object[] { "Teknoloji Fakültesi – Çalışma Salonu", 6 });

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 9,
                column: "Sira",
                value: 9);

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "Ad", "Sira" },
                values: new object[] { "Merkez Yemekhane", 10 });

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "Ad", "Sira" },
                values: new object[] { "Kampüs Ulaşım Durakları", 11 });

            migrationBuilder.UpdateData(
                table: "Konumlar",
                keyColumn: "Id",
                keyValue: 12,
                column: "Sira",
                value: 12);
        }
    }
}
