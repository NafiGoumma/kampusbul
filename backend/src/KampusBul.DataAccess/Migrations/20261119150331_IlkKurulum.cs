using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KampusBul.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class IlkKurulum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Kategoriler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Sira = table.Column<int>(type: "int", nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kategoriler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Konumlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Sira = table.Column<int>(type: "int", nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Konumlar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OgrenciNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Ad = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Soyad = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KvkkOnayTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KvkkMetinSurumu = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Roller",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roller", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Esyalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tur = table.Column<byte>(type: "tinyint", nullable: false),
                    Baslik = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    KategoriId = table.Column<int>(type: "int", nullable: false),
                    KonumId = table.Column<int>(type: "int", nullable: false),
                    OlayTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    Durum = table.Column<byte>(type: "tinyint", nullable: false),
                    GizliAyrinti = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    KullaniciId = table.Column<int>(type: "int", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    KapanisTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SikayetSayisi = table.Column<int>(type: "int", nullable: false),
                    IncelemeBekliyor = table.Column<bool>(type: "bit", nullable: false),
                    YayindanKaldirildi = table.Column<bool>(type: "bit", nullable: false),
                    KaldirmaNedeni = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Esyalar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Esyalar_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Esyalar_Konumlar_KonumId",
                        column: x => x.KonumId,
                        principalTable: "Konumlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Esyalar_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KullaniciGirisleri",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KullaniciGirisleri", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_KullaniciGirisleri_Kullanicilar_UserId",
                        column: x => x.UserId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KullaniciTalepleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KullaniciTalepleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KullaniciTalepleri_Kullanicilar_UserId",
                        column: x => x.UserId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KullaniciTokenlari",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KullaniciTokenlari", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_KullaniciTokenlari_Kullanicilar_UserId",
                        column: x => x.UserId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KullaniciRolleri",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KullaniciRolleri", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_KullaniciRolleri_Kullanicilar_UserId",
                        column: x => x.UserId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KullaniciRolleri_Roller_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RolTalepleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolTalepleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RolTalepleri_Roller_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Eslesmeler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BulunanEsyaId = table.Column<int>(type: "int", nullable: false),
                    KayipEsyaId = table.Column<int>(type: "int", nullable: true),
                    KaybedenKullaniciId = table.Column<int>(type: "int", nullable: false),
                    Kaynak = table.Column<byte>(type: "tinyint", nullable: false),
                    Durum = table.Column<byte>(type: "tinyint", nullable: false),
                    TalepAciklamasi = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RedNedeni = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TalepTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    KararTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    KapanisTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Eslesmeler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Eslesmeler_Esyalar_BulunanEsyaId",
                        column: x => x.BulunanEsyaId,
                        principalTable: "Esyalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Eslesmeler_Esyalar_KayipEsyaId",
                        column: x => x.KayipEsyaId,
                        principalTable: "Esyalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Eslesmeler_Kullanicilar_KaybedenKullaniciId",
                        column: x => x.KaybedenKullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EsyaFotograflari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EsyaId = table.Column<int>(type: "int", nullable: false),
                    DosyaAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IcerikTuru = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    BoyutBayt = table.Column<long>(type: "bigint", nullable: false),
                    Genislik = table.Column<int>(type: "int", nullable: false),
                    Yukseklik = table.Column<int>(type: "int", nullable: false),
                    Sira = table.Column<int>(type: "int", nullable: false),
                    YuklemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EsyaFotograflari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EsyaFotograflari_Esyalar_EsyaId",
                        column: x => x.EsyaId,
                        principalTable: "Esyalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Bildirimler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciId = table.Column<int>(type: "int", nullable: false),
                    Tur = table.Column<byte>(type: "tinyint", nullable: false),
                    Baslik = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Icerik = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IlgiliEsyaId = table.Column<int>(type: "int", nullable: true),
                    IlgiliEslesmeId = table.Column<int>(type: "int", nullable: true),
                    GonderenKullaniciId = table.Column<int>(type: "int", nullable: true),
                    Okundu = table.Column<bool>(type: "bit", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EpostaDurumu = table.Column<byte>(type: "tinyint", nullable: false),
                    EpostaDenemeSayisi = table.Column<int>(type: "int", nullable: false),
                    EpostaGonderimTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bildirimler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Bildirimler_Eslesmeler_IlgiliEslesmeId",
                        column: x => x.IlgiliEslesmeId,
                        principalTable: "Eslesmeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Bildirimler_Esyalar_IlgiliEsyaId",
                        column: x => x.IlgiliEsyaId,
                        principalTable: "Esyalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Bildirimler_Kullanicilar_GonderenKullaniciId",
                        column: x => x.GonderenKullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Bildirimler_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Mesajlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EslesmeId = table.Column<int>(type: "int", nullable: false),
                    GonderenKullaniciId = table.Column<int>(type: "int", nullable: false),
                    AliciKullaniciId = table.Column<int>(type: "int", nullable: false),
                    Icerik = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    GonderimTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OkunmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mesajlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Mesajlar_Eslesmeler_EslesmeId",
                        column: x => x.EslesmeId,
                        principalTable: "Eslesmeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Mesajlar_Kullanicilar_AliciKullaniciId",
                        column: x => x.AliciKullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Mesajlar_Kullanicilar_GonderenKullaniciId",
                        column: x => x.GonderenKullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeslimKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EslesmeId = table.Column<int>(type: "int", nullable: false),
                    TeslimEdenKullaniciId = table.Column<int>(type: "int", nullable: false),
                    TeslimAlanKullaniciId = table.Column<int>(type: "int", nullable: false),
                    KodOzeti = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    KodOlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    KodGecerlilikBitis = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HataliDenemeSayisi = table.Column<int>(type: "int", nullable: false),
                    KodKullanildi = table.Column<bool>(type: "bit", nullable: false),
                    AdKontroluYapildi = table.Column<bool>(type: "bit", nullable: false),
                    TeslimTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeslimKayitlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeslimKayitlari_Eslesmeler_EslesmeId",
                        column: x => x.EslesmeId,
                        principalTable: "Eslesmeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TeslimKayitlari_Kullanicilar_TeslimAlanKullaniciId",
                        column: x => x.TeslimAlanKullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeslimKayitlari_Kullanicilar_TeslimEdenKullaniciId",
                        column: x => x.TeslimEdenKullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Kategoriler",
                columns: new[] { "Id", "Ad", "Aktif", "Sira" },
                values: new object[,]
                {
                    { 1, "Telefon", true, 1 },
                    { 2, "Cüzdan", true, 2 },
                    { 3, "Öğrenci Kartı", true, 3 },
                    { 4, "Kimlik / Ehliyet", true, 4 },
                    { 5, "Anahtar", true, 5 },
                    { 6, "Şemsiye", true, 6 },
                    { 7, "Kulaklık", true, 7 },
                    { 8, "Çanta", true, 8 },
                    { 9, "Bilgisayar / Tablet", true, 9 },
                    { 10, "Şarj Aleti / Kablo", true, 10 },
                    { 11, "Gözlük", true, 11 },
                    { 12, "Saat / Takı", true, 12 },
                    { 13, "Kitap / Defter", true, 13 },
                    { 14, "Giyim", true, 14 },
                    { 15, "Matara / Termos", true, 15 },
                    { 16, "Diğer", true, 16 }
                });

            migrationBuilder.InsertData(
                table: "Konumlar",
                columns: new[] { "Id", "Ad", "Aktif", "Sira" },
                values: new object[,]
                {
                    { 1, "Teknoloji Fakültesi – Giriş ve Fuaye", true, 1 },
                    { 2, "Teknoloji Fakültesi – Derslikler", true, 2 },
                    { 3, "Teknoloji Fakültesi – Amfiler", true, 3 },
                    { 4, "Teknoloji Fakültesi – Laboratuvarlar", true, 4 },
                    { 5, "Teknoloji Fakültesi – Kantin", true, 5 },
                    { 6, "Teknoloji Fakültesi – Çalışma Salonu", true, 6 },
                    { 7, "Teknoloji Fakültesi – Koridor ve Merdivenler", true, 7 },
                    { 8, "Teknoloji Fakültesi – Bahçe ve Otopark", true, 8 },
                    { 9, "Merkez Kütüphane", true, 9 },
                    { 10, "Merkez Yemekhane", true, 10 },
                    { 11, "Kampüs Ulaşım Durakları", true, 11 },
                    { 12, "Kampüs İçi – Diğer", true, 12 }
                });

            migrationBuilder.InsertData(
                table: "Roller",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { 1, "8f3d8b1e-2b51-4d5c-9b31-6c0b4f3c0a01", "Ogrenci", "OGRENCI" },
                    { 2, "1d4b7a2c-7e93-4a8f-8c55-0f2e9d6b5a02", "Yonetici", "YONETICI" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_EpostaDurumu",
                table: "Bildirimler",
                column: "EpostaDurumu");

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_GonderenKullaniciId",
                table: "Bildirimler",
                column: "GonderenKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_IlgiliEslesmeId",
                table: "Bildirimler",
                column: "IlgiliEslesmeId");

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_IlgiliEsyaId",
                table: "Bildirimler",
                column: "IlgiliEsyaId");

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_KullaniciId_Okundu_OlusturmaTarihi",
                table: "Bildirimler",
                columns: new[] { "KullaniciId", "Okundu", "OlusturmaTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_Tur_IlgiliEsyaId_GonderenKullaniciId",
                table: "Bildirimler",
                columns: new[] { "Tur", "IlgiliEsyaId", "GonderenKullaniciId" });

            migrationBuilder.CreateIndex(
                name: "IX_Eslesmeler_BulunanEsyaId_Durum",
                table: "Eslesmeler",
                columns: new[] { "BulunanEsyaId", "Durum" });

            migrationBuilder.CreateIndex(
                name: "IX_Eslesmeler_KaybedenKullaniciId",
                table: "Eslesmeler",
                column: "KaybedenKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Eslesmeler_KayipEsyaId_Durum",
                table: "Eslesmeler",
                columns: new[] { "KayipEsyaId", "Durum" });

            migrationBuilder.CreateIndex(
                name: "IX_EsyaFotograflari_DosyaAdi",
                table: "EsyaFotograflari",
                column: "DosyaAdi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EsyaFotograflari_EsyaId",
                table: "EsyaFotograflari",
                column: "EsyaId");

            migrationBuilder.CreateIndex(
                name: "IX_Esyalar_Durum_OlusturmaTarihi",
                table: "Esyalar",
                columns: new[] { "Durum", "OlusturmaTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_Esyalar_KategoriId",
                table: "Esyalar",
                column: "KategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_Esyalar_KonumId",
                table: "Esyalar",
                column: "KonumId");

            migrationBuilder.CreateIndex(
                name: "IX_Esyalar_KullaniciId",
                table: "Esyalar",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Esyalar_Tur_KategoriId_KonumId_OlayTarihi",
                table: "Esyalar",
                columns: new[] { "Tur", "KategoriId", "KonumId", "OlayTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_Kategoriler_Ad",
                table: "Kategoriler",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Konumlar_Ad",
                table: "Konumlar",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KullaniciGirisleri_UserId",
                table: "KullaniciGirisleri",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "Kullanicilar",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_OgrenciNo",
                table: "Kullanicilar",
                column: "OgrenciNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "Kullanicilar",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_KullaniciRolleri_RoleId",
                table: "KullaniciRolleri",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_KullaniciTalepleri_UserId",
                table: "KullaniciTalepleri",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Mesajlar_AliciKullaniciId_OkunmaTarihi",
                table: "Mesajlar",
                columns: new[] { "AliciKullaniciId", "OkunmaTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_Mesajlar_EslesmeId_GonderimTarihi",
                table: "Mesajlar",
                columns: new[] { "EslesmeId", "GonderimTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_Mesajlar_GonderenKullaniciId",
                table: "Mesajlar",
                column: "GonderenKullaniciId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "Roller",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RolTalepleri_RoleId",
                table: "RolTalepleri",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_TeslimKayitlari_EslesmeId",
                table: "TeslimKayitlari",
                column: "EslesmeId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeslimKayitlari_TeslimAlanKullaniciId",
                table: "TeslimKayitlari",
                column: "TeslimAlanKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_TeslimKayitlari_TeslimEdenKullaniciId",
                table: "TeslimKayitlari",
                column: "TeslimEdenKullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Bildirimler");

            migrationBuilder.DropTable(
                name: "EsyaFotograflari");

            migrationBuilder.DropTable(
                name: "KullaniciGirisleri");

            migrationBuilder.DropTable(
                name: "KullaniciRolleri");

            migrationBuilder.DropTable(
                name: "KullaniciTalepleri");

            migrationBuilder.DropTable(
                name: "KullaniciTokenlari");

            migrationBuilder.DropTable(
                name: "Mesajlar");

            migrationBuilder.DropTable(
                name: "RolTalepleri");

            migrationBuilder.DropTable(
                name: "TeslimKayitlari");

            migrationBuilder.DropTable(
                name: "Roller");

            migrationBuilder.DropTable(
                name: "Eslesmeler");

            migrationBuilder.DropTable(
                name: "Esyalar");

            migrationBuilder.DropTable(
                name: "Kategoriler");

            migrationBuilder.DropTable(
                name: "Konumlar");

            migrationBuilder.DropTable(
                name: "Kullanicilar");
        }
    }
}
