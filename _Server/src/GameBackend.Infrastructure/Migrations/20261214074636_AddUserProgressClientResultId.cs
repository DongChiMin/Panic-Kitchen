using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameBackend.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserProgressClientResultId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ClientResultId",
                table: "UserProgresses",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserProgresses_UserId_ClientResultId",
                table: "UserProgresses",
                columns: new[] { "UserId", "ClientResultId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserProgresses_UserId_ClientResultId",
                table: "UserProgresses");

            migrationBuilder.DropColumn(
                name: "ClientResultId",
                table: "UserProgresses");
        }
    }
}
