using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiuDri.Infrastructure.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class BebidasAgoraOuJunto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Bebida",
                table: "ItensComanda",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EntregarAgora",
                table: "ItensComanda",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Bebida",
                table: "Categorias",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            // O cupom de bebidas começa na mesma impressora do pedido da cozinha (já configurada pelo usuário).
            migrationBuilder.Sql(
                "INSERT INTO DestinosImpressao (Tipo, Copias, ImpressoraId) " +
                "SELECT 4, 1, ImpressoraId FROM DestinosImpressao WHERE Tipo = 0 " +
                "AND NOT EXISTS (SELECT 1 FROM DestinosImpressao WHERE Tipo = 4);");

            // A categoria "Bebidas" já cadastrada passa a ser de bebidas.
            migrationBuilder.Sql("UPDATE Categorias SET Bebida = 1 WHERE lower(Nome) LIKE 'bebida%';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "DestinosImpressao",
                keyColumn: "Tipo",
                keyValue: 4);

            migrationBuilder.DropColumn(
                name: "Bebida",
                table: "ItensComanda");

            migrationBuilder.DropColumn(
                name: "EntregarAgora",
                table: "ItensComanda");

            migrationBuilder.DropColumn(
                name: "Bebida",
                table: "Categorias");
        }
    }
}
