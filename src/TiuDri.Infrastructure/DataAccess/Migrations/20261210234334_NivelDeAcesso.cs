using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiuDri.Infrastructure.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class NivelDeAcesso : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Gerente",
                table: "Dispositivos",
                newName: "Nivel");

            // Quem era gerente (1 = verdadeiro) passa a ser o nível Gerente (2); os demais ficam Equipe (0).
            migrationBuilder.Sql("UPDATE Dispositivos SET Nivel = 2 WHERE Nivel = 1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Dispositivos SET Nivel = CASE WHEN Nivel = 2 THEN 1 ELSE 0 END;");

            migrationBuilder.RenameColumn(
                name: "Nivel",
                table: "Dispositivos",
                newName: "Gerente");
        }
    }
}
