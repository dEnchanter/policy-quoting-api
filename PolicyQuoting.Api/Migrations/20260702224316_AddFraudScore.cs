using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PolicyQuoting.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddFraudScore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FraudRisk",
                table: "Claims",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "FraudScore",
                table: "Claims",
                type: "REAL",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FraudRisk",
                table: "Claims");

            migrationBuilder.DropColumn(
                name: "FraudScore",
                table: "Claims");
        }
    }
}
