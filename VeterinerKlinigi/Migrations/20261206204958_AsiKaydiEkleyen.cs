using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigi.Migrations
{
    /// <inheritdoc />
    public partial class AsiKaydiEkleyen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EkleyenKullaniciId",
                table: "AsiKayitlari",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_EkleyenKullaniciId",
                table: "AsiKayitlari",
                column: "EkleyenKullaniciId");

            migrationBuilder.AddForeignKey(
                name: "FK_AsiKayitlari_AspNetUsers_EkleyenKullaniciId",
                table: "AsiKayitlari",
                column: "EkleyenKullaniciId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AsiKayitlari_AspNetUsers_EkleyenKullaniciId",
                table: "AsiKayitlari");

            migrationBuilder.DropIndex(
                name: "IX_AsiKayitlari_EkleyenKullaniciId",
                table: "AsiKayitlari");

            migrationBuilder.DropColumn(
                name: "EkleyenKullaniciId",
                table: "AsiKayitlari");
        }
    }
}
