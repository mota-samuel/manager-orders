using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiuDri.Infrastructure.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class RecebimentoParcial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Parcial",
                table: "Pagamentos",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Parcial",
                table: "ItensComanda",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RecebimentosParciais",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ComandaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Numero = table.Column<int>(type: "INTEGER", nullable: false),
                    RecebidoEm = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RecebidoPor = table.Column<string>(type: "TEXT", nullable: false),
                    Subtotal = table.Column<decimal>(type: "TEXT", nullable: false),
                    TaxaServico = table.Column<decimal>(type: "TEXT", nullable: false),
                    Desconto = table.Column<decimal>(type: "TEXT", nullable: false),
                    Troco = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecebimentosParciais", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecebimentosParciais_Comandas_ComandaId",
                        column: x => x.ComandaId,
                        principalTable: "Comandas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecebimentosParciais_ComandaId_Numero",
                table: "RecebimentosParciais",
                columns: new[] { "ComandaId", "Numero" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecebimentosParciais");

            migrationBuilder.DropColumn(
                name: "Parcial",
                table: "Pagamentos");

            migrationBuilder.DropColumn(
                name: "Parcial",
                table: "ItensComanda");
        }
    }
}
