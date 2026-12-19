using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace api.Data.Migrations
{
    /// <inheritdoc />
    public partial class HaveCostumeChosen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_TradeListing_HaveCostumeChosen",
                table: "TradeListings",
                sql: "\"Kind\" <> 'Have' OR \"HasCostume\" IS NOT TRUE OR \"CostumeId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_TradeListing_HaveCostumeChosen",
                table: "TradeListings");
        }
    }
}
