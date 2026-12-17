using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kuestencode.Werkbank.Locatio.Data.Migrations
{
    /// <inheritdoc />
    public partial class LocatioFremdeigentumNebenkosten : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER TABLE locatio.""Mieteinheiten""
                ADD COLUMN IF NOT EXISTS ""Eigentuemer"" character varying(200);

                ALTER TABLE locatio.""Mieteingaenge""
                ADD COLUMN IF NOT EXISTS ""IstDurchlaufend"" boolean NOT NULL DEFAULT false;

                ALTER TABLE locatio.""Nebenkostenabrechnungen""
                ADD COLUMN IF NOT EXISTS ""IstDurchlaufend"" boolean NOT NULL DEFAULT false;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER TABLE locatio.""Nebenkostenabrechnungen"" DROP COLUMN IF EXISTS ""IstDurchlaufend"";
                ALTER TABLE locatio.""Mieteingaenge"" DROP COLUMN IF EXISTS ""IstDurchlaufend"";
                ALTER TABLE locatio.""Mieteinheiten"" DROP COLUMN IF EXISTS ""Eigentuemer"";
            ");
        }
    }
}
