using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedConnect.API.Migrations
{
    /// <inheritdoc />
    public partial class AddProviderCodeField : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ProviderCode",
                table: "providers",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProviderCode",
                table: "providers");
        }
    }
}
