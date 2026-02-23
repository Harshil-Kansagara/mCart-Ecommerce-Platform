using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MCart.Services.User.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_IsPersistentColumn_UserSessionTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_persistent",
                table: "user_sessions",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_persistent",
                table: "user_sessions");
        }
    }
}
