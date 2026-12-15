using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiuDri.Infrastructure.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class PessoasEAprovacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AprovadoEm",
                table: "Dispositivos",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AprovadoPor",
                table: "Dispositivos",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PedidoEm",
                table: "Dispositivos",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PessoaId",
                table: "Dispositivos",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Situacao",
                table: "Dispositivos",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "UltimoAcesso",
                table: "Dispositivos",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Pessoas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nome = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Telefone = table.Column<string>(type: "TEXT", maxLength: 11, nullable: true),
                    Nivel = table.Column<int>(type: "INTEGER", nullable: false),
                    PinHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    PinSalt = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    Ativa = table.Column<bool>(type: "INTEGER", nullable: false),
                    CriadaEm = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TentativasErradas = table.Column<int>(type: "INTEGER", nullable: false),
                    BloqueadaAte = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pessoas", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Dispositivos_PessoaId",
                table: "Dispositivos",
                column: "PessoaId");

            migrationBuilder.AddForeignKey(
                name: "FK_Dispositivos_Pessoas_PessoaId",
                table: "Dispositivos",
                column: "PessoaId",
                principalTable: "Pessoas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Dispositivos_Pessoas_PessoaId",
                table: "Dispositivos");

            migrationBuilder.DropTable(
                name: "Pessoas");

            migrationBuilder.DropIndex(
                name: "IX_Dispositivos_PessoaId",
                table: "Dispositivos");

            migrationBuilder.DropColumn(
                name: "AprovadoEm",
                table: "Dispositivos");

            migrationBuilder.DropColumn(
                name: "AprovadoPor",
                table: "Dispositivos");

            migrationBuilder.DropColumn(
                name: "PedidoEm",
                table: "Dispositivos");

            migrationBuilder.DropColumn(
                name: "PessoaId",
                table: "Dispositivos");

            migrationBuilder.DropColumn(
                name: "Situacao",
                table: "Dispositivos");

            migrationBuilder.DropColumn(
                name: "UltimoAcesso",
                table: "Dispositivos");
        }
    }
}
