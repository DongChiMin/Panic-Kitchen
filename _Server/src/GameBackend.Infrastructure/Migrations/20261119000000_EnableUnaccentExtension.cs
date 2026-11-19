using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameBackend.Infrastructure.Migrations
{
    /// <summary>Bật extension unaccent để tìm kiếm người chơi không phân biệt dấu (vd "an" khớp "Ân").</summary>
    [DbContext(typeof(GameDbContext))]
    [Migration("20261119000000_EnableUnaccentExtension")]
    public partial class EnableUnaccentExtension : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS unaccent;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP EXTENSION IF EXISTS unaccent;");
        }
    }
}
