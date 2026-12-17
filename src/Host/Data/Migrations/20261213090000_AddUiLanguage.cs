using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kuestencode.Werkbank.Host.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUiLanguage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER TABLE host.""WerkbankSettings""
                    ADD COLUMN IF NOT EXISTS ""UiLanguage"" character varying(10) NOT NULL DEFAULT 'de-DE';

                ALTER TABLE host.""TeamMembers""
                    ADD COLUMN IF NOT EXISTS ""UiLanguage"" character varying(10);
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER TABLE host.""WerkbankSettings""
                    DROP COLUMN IF EXISTS ""UiLanguage"";

                ALTER TABLE host.""TeamMembers""
                    DROP COLUMN IF EXISTS ""UiLanguage"";
            ");
        }
    }
}
