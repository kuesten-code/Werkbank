using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kuestencode.Werkbank.Locatio.Data.Migrations
{
    /// <inheritdoc />
    public partial class LocatioEinheitsbilder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                CREATE TABLE IF NOT EXISTS locatio.""Einheitsbilder"" (
                    ""Id"" uuid NOT NULL,
                    ""MieteinheitId"" uuid NOT NULL,
                    ""DokumentId"" uuid NOT NULL,
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    CONSTRAINT ""PK_Einheitsbilder"" PRIMARY KEY (""Id""),
                    CONSTRAINT ""FK_Einheitsbilder_Mieteinheiten_MieteinheitId"" FOREIGN KEY (""MieteinheitId"")
                        REFERENCES locatio.""Mieteinheiten"" (""Id"") ON DELETE RESTRICT,
                    CONSTRAINT ""FK_Einheitsbilder_Dokumente_DokumentId"" FOREIGN KEY (""DokumentId"")
                        REFERENCES locatio.""Dokumente"" (""Id"") ON DELETE RESTRICT
                );

                CREATE INDEX IF NOT EXISTS ""IX_Einheitsbilder_MieteinheitId"" ON locatio.""Einheitsbilder"" (""MieteinheitId"");
                CREATE INDEX IF NOT EXISTS ""IX_Einheitsbilder_DokumentId"" ON locatio.""Einheitsbilder"" (""DokumentId"");
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP TABLE IF EXISTS locatio.""Einheitsbilder"";");
        }
    }
}
