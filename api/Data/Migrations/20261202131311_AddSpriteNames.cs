using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSpriteNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ShinyAvailable",
                table: "PokemonCostumes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SpriteName",
                table: "PokemonCostumes",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SpriteName",
                table: "Pokemon",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ShinyAvailable",
                table: "PokemonCostumes");

            migrationBuilder.DropColumn(
                name: "SpriteName",
                table: "PokemonCostumes");

            migrationBuilder.DropColumn(
                name: "SpriteName",
                table: "Pokemon");
        }
    }
}
