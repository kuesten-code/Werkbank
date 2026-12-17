using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kuestencode.Werkbank.Offerte.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEnglishPdfTexts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER TABLE offerte.""Settings""
                    ADD COLUMN IF NOT EXISTS ""PdfHeaderTextEn"" character varying(500),
                    ADD COLUMN IF NOT EXISTS ""PdfFooterTextEn"" character varying(1000),
                    ADD COLUMN IF NOT EXISTS ""PdfValidityNoticeEn"" character varying(500);
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER TABLE offerte.""Settings""
                    DROP COLUMN IF EXISTS ""PdfHeaderTextEn"",
                    DROP COLUMN IF EXISTS ""PdfFooterTextEn"",
                    DROP COLUMN IF EXISTS ""PdfValidityNoticeEn"";
            ");
        }
    }
}
