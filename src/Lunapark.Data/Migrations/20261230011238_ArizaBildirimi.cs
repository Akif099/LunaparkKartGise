using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lunapark.Data.Migrations
{
    /// <inheritdoc />
    public partial class ArizaBildirimi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Arizalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OyuncakId = table.Column<int>(type: "INTEGER", nullable: false),
                    BildirenId = table.Column<int>(type: "INTEGER", nullable: false),
                    Baslangic = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Bitis = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Arizalar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Arizalar_Oyuncaklar_OyuncakId",
                        column: x => x.OyuncakId,
                        principalTable: "Oyuncaklar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Arizalar_Personeller_BildirenId",
                        column: x => x.BildirenId,
                        principalTable: "Personeller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ArizaOnaylari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ArizaId = table.Column<int>(type: "INTEGER", nullable: false),
                    VardiyaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Zaman = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArizaOnaylari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ArizaOnaylari_Arizalar_ArizaId",
                        column: x => x.ArizaId,
                        principalTable: "Arizalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ArizaOnaylari_Vardiyalar_VardiyaId",
                        column: x => x.VardiyaId,
                        principalTable: "Vardiyalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Arizalar_BildirenId",
                table: "Arizalar",
                column: "BildirenId");

            migrationBuilder.CreateIndex(
                name: "IX_Arizalar_OyuncakId",
                table: "Arizalar",
                column: "OyuncakId",
                unique: true,
                filter: "Bitis IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ArizaOnaylari_ArizaId_VardiyaId",
                table: "ArizaOnaylari",
                columns: new[] { "ArizaId", "VardiyaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ArizaOnaylari_VardiyaId",
                table: "ArizaOnaylari",
                column: "VardiyaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ArizaOnaylari");

            migrationBuilder.DropTable(
                name: "Arizalar");
        }
    }
}
