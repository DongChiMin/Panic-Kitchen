using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using GameBackend.Infrastructure.Persistence;

#nullable disable

namespace GameBackend.Infrastructure.Migrations
{
    [DbContext(typeof(GameDbContext))]
    [Migration("20261019000000_AddLobbyInvitesAndReadyState")]
    public partial class AddLobbyInvitesAndReadyState : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE \"Lobbies\" SET \"MaxPlayers\" = 4 WHERE \"MaxPlayers\" <> 4;");
            migrationBuilder.Sql("DELETE FROM \"LobbyMembers\" WHERE \"Id\" IN (SELECT \"Id\" FROM (SELECT \"Id\", ROW_NUMBER() OVER (PARTITION BY \"UserId\" ORDER BY \"JoinedAt\" DESC) AS row_num FROM \"LobbyMembers\") ranked WHERE row_num > 1);");
            migrationBuilder.AddCheckConstraint(
                name: "CK_Lobbies_MaxPlayers_Four", table: "Lobbies", sql: "\"MaxPlayers\" = 4");
            migrationBuilder.DropIndex("IX_LobbyMembers_UserId", "LobbyMembers");
            migrationBuilder.AddColumn<bool>(
                name: "IsReady", table: "LobbyMembers", type: "boolean", nullable: false, defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_LobbyMembers_LobbyId_UserId", table: "LobbyMembers",
                columns: new[] { "LobbyId", "UserId" }, unique: true);
            migrationBuilder.CreateIndex(
                name: "IX_LobbyMembers_UserId_Unique", table: "LobbyMembers", column: "UserId", unique: true);

            migrationBuilder.CreateTable(
                name: "LobbyInvites",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SenderId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LobbyId = table.Column<string>(type: "character varying(6)", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LobbyInvites", x => x.Id);
                    table.ForeignKey("FK_LobbyInvites_Users_SenderId", x => x.SenderId, "Users", "Id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_LobbyInvites_Users_TargetUserId", x => x.TargetUserId, "Users", "Id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_LobbyInvites_Lobbies_LobbyId", x => x.LobbyId, "Lobbies", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex("IX_LobbyInvites_LobbyId", "LobbyInvites", "LobbyId");
            migrationBuilder.CreateIndex("IX_LobbyInvites_SenderId", "LobbyInvites", "SenderId");
            migrationBuilder.CreateIndex("IX_LobbyInvites_TargetUserId_Status_ExpiresAt", "LobbyInvites",
                new[] { "TargetUserId", "Status", "ExpiresAt" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable("LobbyInvites");
            migrationBuilder.DropCheckConstraint("CK_Lobbies_MaxPlayers_Four", "Lobbies");
            migrationBuilder.DropIndex("IX_LobbyMembers_UserId_Unique", "LobbyMembers");
            migrationBuilder.DropIndex("IX_LobbyMembers_LobbyId_UserId", "LobbyMembers");
            migrationBuilder.CreateIndex("IX_LobbyMembers_UserId", "LobbyMembers", "UserId");
            migrationBuilder.DropColumn("IsReady", "LobbyMembers");
        }
    }
}
