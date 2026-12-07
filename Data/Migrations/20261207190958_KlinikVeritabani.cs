using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigi.Data.Migrations
{
    /// <inheritdoc />
    public partial class KlinikVeritabani : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EvcilHayvanlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SahipKullaniciId = table.Column<string>(type: "TEXT", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Tur = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Irk = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    DogumTarihi = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    AgirlikGram = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvcilHayvanlar", x => x.Id);
                    table.CheckConstraint("CK_EvcilHayvanlar_Ad", "length(trim(Ad)) BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_EvcilHayvanlar_Agirlik", "AgirlikGram > 0");
                    table.CheckConstraint("CK_EvcilHayvanlar_Irk", "length(trim(Irk)) BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_EvcilHayvanlar_Tur", "length(trim(Tur)) BETWEEN 1 AND 100");
                    table.ForeignKey(
                        name: "FK_EvcilHayvanlar_AspNetUsers_SahipKullaniciId",
                        column: x => x.SahipKullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Klinikler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Klinikler", x => x.Id);
                    table.CheckConstraint("CK_Klinikler_Ad", "length(trim(Ad)) BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_Klinikler_TekKlinik", "Id = 1");
                });

            migrationBuilder.CreateTable(
                name: "Uzmanliklar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Uzmanliklar", x => x.Id);
                    table.CheckConstraint("CK_Uzmanliklar_Ad", "length(trim(Ad)) BETWEEN 1 AND 100");
                });

            migrationBuilder.CreateTable(
                name: "AsiKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EvcilHayvanId = table.Column<int>(type: "INTEGER", nullable: false),
                    AsiAdi = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    UygulamaTarihi = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    SonrakiDozTarihi = table.Column<DateOnly>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsiKayitlari", x => x.Id);
                    table.CheckConstraint("CK_AsiKayitlari_Ad", "length(trim(AsiAdi)) BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_AsiKayitlari_DozTarihi", "SonrakiDozTarihi > UygulamaTarihi");
                    table.ForeignKey(
                        name: "FK_AsiKayitlari_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Hizmetler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KlinikId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    SureDakika = table.Column<int>(type: "INTEGER", nullable: false),
                    UcretKurus = table.Column<long>(type: "INTEGER", nullable: false),
                    AktifMi = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hizmetler", x => x.Id);
                    table.CheckConstraint("CK_Hizmetler_Ad", "length(trim(Ad)) BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_Hizmetler_Sure", "SureDakika BETWEEN 1 AND 1440");
                    table.CheckConstraint("CK_Hizmetler_Ucret", "UcretKurus >= 0");
                    table.ForeignKey(
                        name: "FK_Hizmetler_Klinikler_KlinikId",
                        column: x => x.KlinikId,
                        principalTable: "Klinikler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KlinikCalismaSaatleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KlinikId = table.Column<int>(type: "INTEGER", nullable: false),
                    Gun = table.Column<int>(type: "INTEGER", nullable: false),
                    BaslangicDakika = table.Column<int>(type: "INTEGER", nullable: false),
                    BitisDakika = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KlinikCalismaSaatleri", x => x.Id);
                    table.CheckConstraint("CK_KlinikCalismaSaatleri_Aralik", "BaslangicDakika >= 0 AND BaslangicDakika < BitisDakika AND BitisDakika <= 1440");
                    table.CheckConstraint("CK_KlinikCalismaSaatleri_Gun", "Gun BETWEEN 0 AND 6");
                    table.ForeignKey(
                        name: "FK_KlinikCalismaSaatleri_Klinikler_KlinikId",
                        column: x => x.KlinikId,
                        principalTable: "Klinikler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Veterinerler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KlinikId = table.Column<int>(type: "INTEGER", nullable: false),
                    KullaniciId = table.Column<string>(type: "TEXT", nullable: false),
                    AdSoyad = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    AktifMi = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Veterinerler", x => x.Id);
                    table.CheckConstraint("CK_Veterinerler_AdSoyad", "length(trim(AdSoyad)) BETWEEN 1 AND 120");
                    table.ForeignKey(
                        name: "FK_Veterinerler_AspNetUsers_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Veterinerler_Klinikler_KlinikId",
                        column: x => x.KlinikId,
                        principalTable: "Klinikler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Randevular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EvcilHayvanId = table.Column<int>(type: "INTEGER", nullable: false),
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    HizmetId = table.Column<int>(type: "INTEGER", nullable: false),
                    BaslangicUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    BitisUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    SureDakika = table.Column<int>(type: "INTEGER", nullable: false),
                    UcretKurus = table.Column<long>(type: "INTEGER", nullable: false),
                    Durum = table.Column<int>(type: "INTEGER", nullable: false),
                    MuayeneNotu = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Randevular", x => x.Id);
                    table.CheckConstraint("CK_Randevular_Durum", "Durum BETWEEN 0 AND 3");
                    table.CheckConstraint("CK_Randevular_MuayeneNotu", "MuayeneNotu IS NULL OR (Durum = 3 AND length(trim(MuayeneNotu)) BETWEEN 1 AND 2000)");
                    table.CheckConstraint("CK_Randevular_Sure", "SureDakika BETWEEN 1 AND 1440");
                    table.CheckConstraint("CK_Randevular_Ucret", "UcretKurus >= 0");
                    table.CheckConstraint("CK_Randevular_ZamanAraligi", "BaslangicUtc >= 0 AND BitisUtc <= 3155378975999999999 AND BitisUtc = BaslangicUtc + SureDakika * 600000000");
                    table.ForeignKey(
                        name: "FK_Randevular_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_Hizmetler_HizmetId",
                        column: x => x.HizmetId,
                        principalTable: "Hizmetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VeterinerHizmetleri",
                columns: table => new
                {
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    HizmetId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerHizmetleri", x => new { x.VeterinerId, x.HizmetId });
                    table.ForeignKey(
                        name: "FK_VeterinerHizmetleri_Hizmetler_HizmetId",
                        column: x => x.HizmetId,
                        principalTable: "Hizmetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VeterinerHizmetleri_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VeterinerMusaitlikleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Tarih = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    BaslangicDakika = table.Column<int>(type: "INTEGER", nullable: false),
                    BitisDakika = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerMusaitlikleri", x => x.Id);
                    table.CheckConstraint("CK_VeterinerMusaitlikleri_Aralik", "BaslangicDakika >= 0 AND BaslangicDakika < BitisDakika AND BitisDakika <= 1440");
                    table.ForeignKey(
                        name: "FK_VeterinerMusaitlikleri_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VeterinerUzmanliklari",
                columns: table => new
                {
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    UzmanlikId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerUzmanliklari", x => new { x.VeterinerId, x.UzmanlikId });
                    table.ForeignKey(
                        name: "FK_VeterinerUzmanliklari_Uzmanliklar_UzmanlikId",
                        column: x => x.UzmanlikId,
                        principalTable: "Uzmanliklar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VeterinerUzmanliklari_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Klinikler",
                columns: new[] { "Id", "Ad" },
                values: new object[] { 1, "Veteriner Kliniği" });

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_EvcilHayvanId_SonrakiDozTarihi",
                table: "AsiKayitlari",
                columns: new[] { "EvcilHayvanId", "SonrakiDozTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_EvcilHayvanId_UygulamaTarihi",
                table: "AsiKayitlari",
                columns: new[] { "EvcilHayvanId", "UygulamaTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_EvcilHayvanlar_SahipKullaniciId",
                table: "EvcilHayvanlar",
                column: "SahipKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Hizmetler_KlinikId_Ad",
                table: "Hizmetler",
                columns: new[] { "KlinikId", "Ad" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KlinikCalismaSaatleri_KlinikId_Gun_BaslangicDakika",
                table: "KlinikCalismaSaatleri",
                columns: new[] { "KlinikId", "Gun", "BaslangicDakika" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_EvcilHayvanId_Durum_BaslangicUtc",
                table: "Randevular",
                columns: new[] { "EvcilHayvanId", "Durum", "BaslangicUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_HizmetId",
                table: "Randevular",
                column: "HizmetId");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_VeterinerId_Durum_BaslangicUtc",
                table: "Randevular",
                columns: new[] { "VeterinerId", "Durum", "BaslangicUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Uzmanliklar_Ad",
                table: "Uzmanliklar",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerHizmetleri_HizmetId_VeterinerId",
                table: "VeterinerHizmetleri",
                columns: new[] { "HizmetId", "VeterinerId" });

            migrationBuilder.CreateIndex(
                name: "IX_Veterinerler_KlinikId",
                table: "Veterinerler",
                column: "KlinikId");

            migrationBuilder.CreateIndex(
                name: "IX_Veterinerler_KullaniciId",
                table: "Veterinerler",
                column: "KullaniciId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerMusaitlikleri_VeterinerId_Tarih_BaslangicDakika",
                table: "VeterinerMusaitlikleri",
                columns: new[] { "VeterinerId", "Tarih", "BaslangicDakika" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerUzmanliklari_UzmanlikId",
                table: "VeterinerUzmanliklari",
                column: "UzmanlikId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AsiKayitlari");

            migrationBuilder.DropTable(
                name: "KlinikCalismaSaatleri");

            migrationBuilder.DropTable(
                name: "Randevular");

            migrationBuilder.DropTable(
                name: "VeterinerHizmetleri");

            migrationBuilder.DropTable(
                name: "VeterinerMusaitlikleri");

            migrationBuilder.DropTable(
                name: "VeterinerUzmanliklari");

            migrationBuilder.DropTable(
                name: "EvcilHayvanlar");

            migrationBuilder.DropTable(
                name: "Hizmetler");

            migrationBuilder.DropTable(
                name: "Uzmanliklar");

            migrationBuilder.DropTable(
                name: "Veterinerler");

            migrationBuilder.DropTable(
                name: "Klinikler");
        }
    }
}
