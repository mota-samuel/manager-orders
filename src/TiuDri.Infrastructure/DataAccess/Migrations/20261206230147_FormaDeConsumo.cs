using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiuDri.Infrastructure.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class FormaDeConsumo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Consumo",
                table: "ItensComanda",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Consumo",
                table: "Comandas",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Consumo",
                table: "ItensComanda");

            migrationBuilder.DropColumn(
                name: "Consumo",
                table: "Comandas");
        }
    }
}
