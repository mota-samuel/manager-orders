using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiuDri.Infrastructure.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class PedidoPeloCelular : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PeloCliente",
                table: "ItensComanda",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ChaveQrCode",
                table: "Configuracoes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodigoEquipe",
                table: "Configuracoes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EnderecoCardapio",
                table: "Configuracoes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PedidoPeloCelular",
                table: "Configuracoes",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "WifiNome",
                table: "Configuracoes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WifiSenha",
                table: "Configuracoes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Chamados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Mesa = table.Column<int>(type: "INTEGER", nullable: false),
                    Tipo = table.Column<int>(type: "INTEGER", nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "TEXT", nullable: false),
                    AtendidoEm = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AtendidoPor = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chamados", x => x.Id);
                });

            migrationBuilder.UpdateData(
                table: "Configuracoes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ChaveQrCode", "CodigoEquipe", "EnderecoCardapio", "PedidoPeloCelular", "WifiNome", "WifiSenha" },
                values: new object[] { null, null, null, false, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Chamados_AtendidoEm",
                table: "Chamados",
                column: "AtendidoEm");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Chamados");

            migrationBuilder.DropColumn(
                name: "PeloCliente",
                table: "ItensComanda");

            migrationBuilder.DropColumn(
                name: "ChaveQrCode",
                table: "Configuracoes");

            migrationBuilder.DropColumn(
                name: "CodigoEquipe",
                table: "Configuracoes");

            migrationBuilder.DropColumn(
                name: "EnderecoCardapio",
                table: "Configuracoes");

            migrationBuilder.DropColumn(
                name: "PedidoPeloCelular",
                table: "Configuracoes");

            migrationBuilder.DropColumn(
                name: "WifiNome",
                table: "Configuracoes");

            migrationBuilder.DropColumn(
                name: "WifiSenha",
                table: "Configuracoes");
        }
    }
}
