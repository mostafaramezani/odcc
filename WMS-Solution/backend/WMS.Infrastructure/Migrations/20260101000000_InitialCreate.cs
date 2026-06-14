using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WMS.Infrastructure.Persistence;

#nullable disable

namespace WMS.Infrastructure.Migrations;

/// <summary>
/// Initial schema. Authored as explicit T-SQL so the full relational model (tables, keys,
/// indexes, the no-negative-stock check constraint) is created deterministically on
/// <c>Database.Migrate()</c> or <c>dotnet ef database update</c>.
/// </summary>
[DbContext(typeof(WmsDbContext))]
[Migration("20260101000000_InitialCreate")]
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(SchemaSql.Up);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(SchemaSql.Down);
    }
}
