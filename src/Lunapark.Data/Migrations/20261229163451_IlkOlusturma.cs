using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lunapark.Data.Migrations
{
    /// <inheritdoc />
    public partial class IlkOlusturma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Giseler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", nullable: false),
                    Kilitli = table.Column<bool>(type: "INTEGER", nullable: false),
                    KilitNedeni = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Giseler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kartlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KartNo = table.Column<string>(type: "TEXT", nullable: false),
                    Bakiye = table.Column<decimal>(type: "TEXT", nullable: false),
                    Durum = table.Column<string>(type: "TEXT", nullable: false),
                    KullanimNo = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kartlar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Oyuncaklar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Fiyat = table.Column<decimal>(type: "TEXT", nullable: false),
                    MinBoyCm = table.Column<int>(type: "INTEGER", nullable: false),
                    Durum = table.Column<string>(type: "TEXT", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", nullable: false),
                    Kilitli = table.Column<bool>(type: "INTEGER", nullable: false),
                    KilitNedeni = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Oyuncaklar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Personeller",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AdSoyad = table.Column<string>(type: "TEXT", nullable: false),
                    KullaniciAdi = table.Column<string>(type: "TEXT", nullable: false),
                    Rol = table.Column<string>(type: "TEXT", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    SifreOzeti = table.Column<string>(type: "TEXT", nullable: false),
                    SifreTuzu = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Personeller", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KilitKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Yer = table.Column<string>(type: "TEXT", nullable: false),
                    Kilitlendi = table.Column<bool>(type: "INTEGER", nullable: false),
                    Neden = table.Column<string>(type: "TEXT", nullable: true),
                    Tarih = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PersonelId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KilitKayitlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KilitKayitlari_Personeller_PersonelId",
                        column: x => x.PersonelId,
                        principalTable: "Personeller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Vardiyalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PersonelId = table.Column<int>(type: "INTEGER", nullable: false),
                    GiseId = table.Column<int>(type: "INTEGER", nullable: false),
                    AcilisZamani = table.Column<DateTime>(type: "TEXT", nullable: false),
                    KapanisZamani = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AcilisKasasi = table.Column<decimal>(type: "TEXT", nullable: false),
                    BeklenenKasa = table.Column<decimal>(type: "TEXT", nullable: true),
                    SayilanKasa = table.Column<decimal>(type: "TEXT", nullable: true),
                    BankaToplami = table.Column<decimal>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vardiyalar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Vardiyalar_Giseler_GiseId",
                        column: x => x.GiseId,
                        principalTable: "Giseler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Vardiyalar_Personeller_PersonelId",
                        column: x => x.PersonelId,
                        principalTable: "Personeller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Islemler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Tur = table.Column<string>(type: "TEXT", nullable: false),
                    Tutar = table.Column<decimal>(type: "TEXT", nullable: false),
                    SonrakiBakiye = table.Column<decimal>(type: "TEXT", nullable: false),
                    Tarih = table.Column<DateTime>(type: "TEXT", nullable: false),
                    KasaEtkisi = table.Column<decimal>(type: "TEXT", nullable: false),
                    KartId = table.Column<int>(type: "INTEGER", nullable: false),
                    KullanimNo = table.Column<int>(type: "INTEGER", nullable: false),
                    VardiyaId = table.Column<int>(type: "INTEGER", nullable: true),
                    OdemeTuru = table.Column<string>(type: "TEXT", nullable: true),
                    OyuncakId = table.Column<int>(type: "INTEGER", nullable: true),
                    OnaylayanId = table.Column<int>(type: "INTEGER", nullable: true),
                    Aciklama = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Islemler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Islemler_Kartlar_KartId",
                        column: x => x.KartId,
                        principalTable: "Kartlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Islemler_Oyuncaklar_OyuncakId",
                        column: x => x.OyuncakId,
                        principalTable: "Oyuncaklar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Islemler_Personeller_OnaylayanId",
                        column: x => x.OnaylayanId,
                        principalTable: "Personeller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Islemler_Vardiyalar_VardiyaId",
                        column: x => x.VardiyaId,
                        principalTable: "Vardiyalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Giseler_Ad",
                table: "Giseler",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Islemler_KartId",
                table: "Islemler",
                column: "KartId");

            migrationBuilder.CreateIndex(
                name: "IX_Islemler_OnaylayanId",
                table: "Islemler",
                column: "OnaylayanId");

            migrationBuilder.CreateIndex(
                name: "IX_Islemler_OyuncakId",
                table: "Islemler",
                column: "OyuncakId");

            migrationBuilder.CreateIndex(
                name: "IX_Islemler_Tarih",
                table: "Islemler",
                column: "Tarih");

            migrationBuilder.CreateIndex(
                name: "IX_Islemler_VardiyaId",
                table: "Islemler",
                column: "VardiyaId");

            migrationBuilder.CreateIndex(
                name: "IX_Kartlar_KartNo",
                table: "Kartlar",
                column: "KartNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KilitKayitlari_PersonelId",
                table: "KilitKayitlari",
                column: "PersonelId");

            migrationBuilder.CreateIndex(
                name: "IX_Oyuncaklar_Ad",
                table: "Oyuncaklar",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Personeller_KullaniciAdi",
                table: "Personeller",
                column: "KullaniciAdi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vardiyalar_GiseId",
                table: "Vardiyalar",
                column: "GiseId",
                unique: true,
                filter: "KapanisZamani IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Vardiyalar_PersonelId",
                table: "Vardiyalar",
                column: "PersonelId",
                unique: true,
                filter: "KapanisZamani IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Islemler");

            migrationBuilder.DropTable(
                name: "KilitKayitlari");

            migrationBuilder.DropTable(
                name: "Kartlar");

            migrationBuilder.DropTable(
                name: "Oyuncaklar");

            migrationBuilder.DropTable(
                name: "Vardiyalar");

            migrationBuilder.DropTable(
                name: "Giseler");

            migrationBuilder.DropTable(
                name: "Personeller");
        }
    }
}
