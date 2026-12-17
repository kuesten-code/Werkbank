using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kuestencode.Rapport.Migrations
{
    /// <inheritdoc />
    public partial class AddEnglishPdfTexts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER TABLE rapport.""Settings""
                    ADD COLUMN IF NOT EXISTS ""PdfHeaderTextEn"" character varying(500),
                    ADD COLUMN IF NOT EXISTS ""PdfFooterTextEn"" character varying(1000);
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER TABLE rapport.""Settings""
                    DROP COLUMN IF EXISTS ""PdfHeaderTextEn"",
                    DROP COLUMN IF EXISTS ""PdfFooterTextEn"";
            ");
        }
    }
}
