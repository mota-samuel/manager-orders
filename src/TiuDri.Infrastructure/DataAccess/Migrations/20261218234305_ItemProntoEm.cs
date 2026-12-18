using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiuDri.Infrastructure.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class ItemProntoEm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ProntoEm",
                table: "ItensComanda",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProntoEm",
                table: "ItensComanda");
        }
    }
}
