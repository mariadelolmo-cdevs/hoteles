using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace hoteles.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomAndReviewImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageFileName",
                table: "Rooms",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageFileName",
                table: "Reviews",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageFileName",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "ImageFileName",
                table: "Reviews");
        }
    }
}
