using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiuDri.Infrastructure.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AvisoTrocaDeMesa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // O aviso do balcão começa na mesma impressora da pré-conta (a do caixa/balcão, já configurada).
            migrationBuilder.Sql(
                "INSERT INTO DestinosImpressao (Tipo, Copias, ImpressoraId) " +
                "SELECT 5, 1, ImpressoraId FROM DestinosImpressao WHERE Tipo = 2 " +
                "AND NOT EXISTS (SELECT 1 FROM DestinosImpressao WHERE Tipo = 5);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "DestinosImpressao",
                keyColumn: "Tipo",
                keyValue: 5);
        }
    }
}
