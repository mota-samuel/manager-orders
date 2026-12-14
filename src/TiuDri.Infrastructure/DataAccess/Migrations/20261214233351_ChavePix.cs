using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiuDri.Infrastructure.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class ChavePix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PixChave",
                table: "Configuracoes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PixCidade",
                table: "Configuracoes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PixNome",
                table: "Configuracoes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PixTipo",
                table: "Configuracoes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Configuracoes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "PixChave", "PixCidade", "PixNome", "PixTipo" },
                values: new object[] { null, null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PixChave",
                table: "Configuracoes");

            migrationBuilder.DropColumn(
                name: "PixCidade",
                table: "Configuracoes");

            migrationBuilder.DropColumn(
                name: "PixNome",
                table: "Configuracoes");

            migrationBuilder.DropColumn(
                name: "PixTipo",
                table: "Configuracoes");
        }
    }
}
