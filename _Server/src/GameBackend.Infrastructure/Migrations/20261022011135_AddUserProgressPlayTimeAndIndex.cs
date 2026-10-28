using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameBackend.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserProgressPlayTimeAndIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserProgresses_UserId",
                table: "UserProgresses");

            migrationBuilder.DropColumn(
                name: "UpdateAt",
                table: "UserProgresses");

            migrationBuilder.AlterColumn<int>(
                name: "Score",
                table: "UserProgresses",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<int>(
                name: "PlayTime",
                table: "UserProgresses",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "PlayedAt",
                table: "UserProgresses",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<int>(
                name: "StarCollected",
                table: "UserProgresses",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Image",
                table: "Stages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Star1Req",
                table: "Stages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Star2Req",
                table: "Stages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Star3Req",
                table: "Stages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_UserProgresses_UserId_StageId",
                table: "UserProgresses",
                columns: new[] { "UserId", "StageId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserProgresses_UserId_StageId",
                table: "UserProgresses");

            migrationBuilder.DropColumn(
                name: "PlayTime",
                table: "UserProgresses");

            migrationBuilder.DropColumn(
                name: "PlayedAt",
                table: "UserProgresses");

            migrationBuilder.DropColumn(
                name: "StarCollected",
                table: "UserProgresses");

            migrationBuilder.DropColumn(
                name: "Image",
                table: "Stages");

            migrationBuilder.DropColumn(
                name: "Star1Req",
                table: "Stages");

            migrationBuilder.DropColumn(
                name: "Star2Req",
                table: "Stages");

            migrationBuilder.DropColumn(
                name: "Star3Req",
                table: "Stages");

            migrationBuilder.AlterColumn<int>(
                name: "Score",
                table: "UserProgresses",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdateAt",
                table: "UserProgresses",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateIndex(
                name: "IX_UserProgresses_UserId",
                table: "UserProgresses",
                column: "UserId");
        }
    }
}
