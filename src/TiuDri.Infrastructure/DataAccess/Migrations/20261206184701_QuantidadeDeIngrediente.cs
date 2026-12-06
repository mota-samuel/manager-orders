using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiuDri.Infrastructure.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class QuantidadeDeIngrediente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Quantidade",
                table: "ProdutoIngredientes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "Retirados",
                table: "ItensComanda",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DescontoAoTirar",
                table: "Ingredientes",
                type: "TEXT",
                nullable: true);

            // Itens antigos: lista vazia (o texto "SEM: ..." continua em SemIngredientes).
            migrationBuilder.Sql("UPDATE ItensComanda SET Retirados = '[]' WHERE Retirados IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Quantidade",
                table: "ProdutoIngredientes");

            migrationBuilder.DropColumn(
                name: "Retirados",
                table: "ItensComanda");

            migrationBuilder.DropColumn(
                name: "DescontoAoTirar",
                table: "Ingredientes");
        }
    }
}
