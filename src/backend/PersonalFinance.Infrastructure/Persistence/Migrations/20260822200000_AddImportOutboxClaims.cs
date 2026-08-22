using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonalFinance.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CashflowDbContext))]
[Migration("20260822200000_AddImportOutboxClaims")]
public sealed class AddImportOutboxClaims : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "BackgroundJobId", schema: "imports", table: "ImportJobOutbox", type: "nvarchar(100)", maxLength: 100, nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>(name: "ClaimedAtUtc", schema: "imports", table: "ImportJobOutbox", type: "datetimeoffset", nullable: true);
        migrationBuilder.AddColumn<Guid>(name: "ClaimToken", schema: "imports", table: "ImportJobOutbox", type: "uniqueidentifier", nullable: true);
        migrationBuilder.CreateIndex(name: "IX_ImportJobOutbox_DispatchedAtUtc_ClaimedAtUtc_CreatedAtUtc", schema: "imports", table: "ImportJobOutbox", columns: ["DispatchedAtUtc", "ClaimedAtUtc", "CreatedAtUtc"]);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_ImportJobOutbox_DispatchedAtUtc_ClaimedAtUtc_CreatedAtUtc", schema: "imports", table: "ImportJobOutbox");
        migrationBuilder.DropColumn(name: "BackgroundJobId", schema: "imports", table: "ImportJobOutbox");
        migrationBuilder.DropColumn(name: "ClaimedAtUtc", schema: "imports", table: "ImportJobOutbox");
        migrationBuilder.DropColumn(name: "ClaimToken", schema: "imports", table: "ImportJobOutbox");
    }
}
