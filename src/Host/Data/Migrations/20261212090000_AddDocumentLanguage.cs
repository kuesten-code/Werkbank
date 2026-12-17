using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kuestencode.Werkbank.Host.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentLanguage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER TABLE host.""Customers""
                    ADD COLUMN IF NOT EXISTS ""DocumentLanguage"" integer NOT NULL DEFAULT 0;

                ALTER TABLE host.""Companies""
                    ADD COLUMN IF NOT EXISTS ""EmailGreetingEn"" character varying(500),
                    ADD COLUMN IF NOT EXISTS ""EmailClosingEn"" character varying(500),
                    ADD COLUMN IF NOT EXISTS ""PdfHeaderTextEn"" character varying(500),
                    ADD COLUMN IF NOT EXISTS ""PdfFooterTextEn"" character varying(1000),
                    ADD COLUMN IF NOT EXISTS ""PdfPaymentNoticeEn"" character varying(500),
                    ADD COLUMN IF NOT EXISTS ""PdfCreditNoteHeaderTextEn"" character varying(500),
                    ADD COLUMN IF NOT EXISTS ""PdfCreditNoteFooterTextEn"" character varying(1000),
                    ADD COLUMN IF NOT EXISTS ""PdfCreditNotePaymentNoticeEn"" character varying(500);
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER TABLE host.""Customers""
                    DROP COLUMN IF EXISTS ""DocumentLanguage"";

                ALTER TABLE host.""Companies""
                    DROP COLUMN IF EXISTS ""EmailGreetingEn"",
                    DROP COLUMN IF EXISTS ""EmailClosingEn"",
                    DROP COLUMN IF EXISTS ""PdfHeaderTextEn"",
                    DROP COLUMN IF EXISTS ""PdfFooterTextEn"",
                    DROP COLUMN IF EXISTS ""PdfPaymentNoticeEn"",
                    DROP COLUMN IF EXISTS ""PdfCreditNoteHeaderTextEn"",
                    DROP COLUMN IF EXISTS ""PdfCreditNoteFooterTextEn"",
                    DROP COLUMN IF EXISTS ""PdfCreditNotePaymentNoticeEn"";
            ");
        }
    }
}
