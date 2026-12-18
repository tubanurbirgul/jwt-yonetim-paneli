using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YonetimPaneli.Migrations
{
    /// <summary>
    /// Refresh token tablosu, hesap kilitleme ve güvenlik damgası alanları.
    /// </summary>
    public partial class GuvenlikKatmani : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BasarisizGirisSayisi",
                table: "Kullanicilar",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "GuvenlikDamgasi",
                table: "Kullanicilar",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "KilitBitisTarihiUtc",
                table: "Kullanicilar",
                type: "datetime2",
                nullable: true);

            // Mevcut kullanıcılara benzersiz güvenlik damgası ver
            migrationBuilder.Sql(
                "UPDATE Kullanicilar SET GuvenlikDamgasi = LOWER(REPLACE(CONVERT(nvarchar(36), NEWID()), '-', ''))");

            migrationBuilder.CreateTable(
                name: "YenilemeTokenleri",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciId = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    AileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OlusturmaTarihiUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BitisTarihiUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IptalTarihiUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IptalNedeni = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    YerineGelenTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    OlusturanIp = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    CihazBilgisi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YenilemeTokenleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YenilemeTokenleri_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_YenilemeTokenleri_AileId",
                table: "YenilemeTokenleri",
                column: "AileId");

            migrationBuilder.CreateIndex(
                name: "IX_YenilemeTokenleri_KullaniciId",
                table: "YenilemeTokenleri",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_YenilemeTokenleri_TokenHash",
                table: "YenilemeTokenleri",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "YenilemeTokenleri");

            migrationBuilder.DropColumn(
                name: "BasarisizGirisSayisi",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "GuvenlikDamgasi",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "KilitBitisTarihiUtc",
                table: "Kullanicilar");
        }
    }
}
