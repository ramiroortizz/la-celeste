using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaCeleste.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRolCliente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Rol",
                table: "Clientes",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Rol",
                table: "Clientes");
        }
    }
}
