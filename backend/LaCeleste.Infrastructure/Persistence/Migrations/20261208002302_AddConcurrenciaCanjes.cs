using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaCeleste.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddConcurrenciaCanjes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Canjes_FechaCanjeUtc",
                table: "Canjes");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Canjes",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "IX_Canjes_ClienteId_FechaCanjeUtc",
                table: "Canjes",
                columns: new[] { "ClienteId", "FechaCanjeUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Canjes_Estado_FechaCanjeUtc",
                table: "Canjes",
                columns: new[] { "Estado", "FechaCanjeUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Canjes_ClienteId_FechaCanjeUtc",
                table: "Canjes");

            migrationBuilder.DropIndex(
                name: "IX_Canjes_Estado_FechaCanjeUtc",
                table: "Canjes");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Canjes");

            migrationBuilder.CreateIndex(
                name: "IX_Canjes_FechaCanjeUtc",
                table: "Canjes",
                column: "FechaCanjeUtc");
        }
    }
}
