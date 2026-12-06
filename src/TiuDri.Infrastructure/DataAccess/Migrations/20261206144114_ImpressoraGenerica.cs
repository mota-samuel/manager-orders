using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiuDri.Infrastructure.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class ImpressoraGenerica : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ModoGenerico",
                table: "Impressoras",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "Impressoras",
                keyColumn: "Id",
                keyValue: 1,
                column: "ModoGenerico",
                value: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ModoGenerico",
                table: "Impressoras");
        }
    }
}
