using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace PersonalFinance.Infrastructure.Persistence.Migrations;

[DbContext(typeof(CashflowDbContext))]
[Migration("20260822190000_AllowIncompleteReviewTransactions")]
public partial class AllowIncompleteReviewTransactions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(name: "CK_Transactions_PositiveAmount", schema: "cashflow", table: "Transactions");
        migrationBuilder.AddCheckConstraint(
            name: "CK_Transactions_ValidRequiredFields",
            schema: "cashflow",
            table: "Transactions",
            sql: "[Status] = 'NeedsReview' OR ([Status] = 'Valid' AND [EffectiveDate] IS NOT NULL AND [ChargedAmount] > 0 AND [ChargedCurrency] IS NOT NULL AND [Direction] IS NOT NULL AND [Type] IS NOT NULL)");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(name: "CK_Transactions_ValidRequiredFields", schema: "cashflow", table: "Transactions");
        migrationBuilder.AddCheckConstraint(name: "CK_Transactions_PositiveAmount", schema: "cashflow", table: "Transactions", sql: "[ChargedAmount] IS NULL OR [ChargedAmount] > 0");
    }
}
