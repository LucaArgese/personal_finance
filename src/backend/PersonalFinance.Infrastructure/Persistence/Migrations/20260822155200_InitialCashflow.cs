using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PersonalFinance.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCashflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "imports");

            migrationBuilder.EnsureSchema(
                name: "cashflow");

            migrationBuilder.CreateTable(
                name: "BankAccounts",
                schema: "cashflow",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Bank = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Iban = table.Column<string>(type: "nvarchar(34)", maxLength: 34, nullable: false),
                    BalanceCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                schema: "cashflow",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ParentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsSystem = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                    table.CheckConstraint("CK_Categories_NotSelfParent", "[ParentId] IS NULL OR [ParentId] <> [Id]");
                    table.ForeignKey(
                        name: "FK_Categories_Categories_ParentId",
                        column: x => x.ParentId,
                        principalSchema: "cashflow",
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FamilyMembers",
                schema: "cashflow",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FamilyMembers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImportBatches",
                schema: "imports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Bank = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OriginalFilename = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StorageReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    QueuedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TotalRows = table.Column<int>(type: "int", nullable: false),
                    ValidRows = table.Column<int>(type: "int", nullable: false),
                    NeedsReviewRows = table.Column<int>(type: "int", nullable: false),
                    DuplicateRows = table.Column<int>(type: "int", nullable: false),
                    ConflictRows = table.Column<int>(type: "int", nullable: false),
                    StatementStartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    StatementEndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ReconciliationStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportBatches_BankAccounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "cashflow",
                        principalTable: "BankAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BankAccountOwners",
                schema: "cashflow",
                columns: table => new
                {
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankAccountOwners", x => new { x.AccountId, x.MemberId });
                    table.ForeignKey(
                        name: "FK_BankAccountOwners_BankAccounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "cashflow",
                        principalTable: "BankAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BankAccountOwners_FamilyMembers_MemberId",
                        column: x => x.MemberId,
                        principalSchema: "cashflow",
                        principalTable: "FamilyMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BalanceCheckpoints",
                schema: "imports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ImportBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Balance = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    IsOpening = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BalanceCheckpoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BalanceCheckpoints_BankAccounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "cashflow",
                        principalTable: "BankAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BalanceCheckpoints_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalSchema: "imports",
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ImportAttempts",
                schema: "imports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ImportBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Succeeded = table.Column<bool>(type: "bit", nullable: false),
                    ErrorSummary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportAttempts_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalSchema: "imports",
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ImportJobOutbox",
                schema: "imports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ImportBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DispatchedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DispatchAttempts = table.Column<int>(type: "int", nullable: false),
                    LastError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportJobOutbox", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportJobOutbox_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalSchema: "imports",
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Transactions",
                schema: "cashflow",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ImportBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceRowNumber = table.Column<int>(type: "int", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ChargedAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    ChargedCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    Direction = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Type = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    OriginalAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    OriginalCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    Counterparty = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    BankReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BankTransactionId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DuplicateFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    FingerprintVersion = table.Column<int>(type: "int", nullable: false),
                    RawCsvRow = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    InternalTransferId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Transactions", x => x.Id);
                    table.CheckConstraint("CK_Transactions_OriginalAmountPositive", "[OriginalAmount] IS NULL OR [OriginalAmount] > 0");
                    table.CheckConstraint("CK_Transactions_PositiveAmount", "[ChargedAmount] IS NULL OR [ChargedAmount] > 0");
                    table.ForeignKey(
                        name: "FK_Transactions_BankAccounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "cashflow",
                        principalTable: "BankAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Transactions_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalSchema: "cashflow",
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Transactions_ImportBatches_ImportBatchId",
                        column: x => x.ImportBatchId,
                        principalSchema: "imports",
                        principalTable: "ImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InternalTransfers",
                schema: "cashflow",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OutgoingTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IncomingTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousOutgoingType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PreviousIncomingType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InternalTransfers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InternalTransfers_Transactions_IncomingTransactionId",
                        column: x => x.IncomingTransactionId,
                        principalSchema: "cashflow",
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InternalTransfers_Transactions_OutgoingTransactionId",
                        column: x => x.OutgoingTransactionId,
                        principalSchema: "cashflow",
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransactionValidationErrors",
                schema: "cashflow",
                columns: table => new
                {
                    TransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransactionValidationErrors", x => new { x.TransactionId, x.Sequence });
                    table.ForeignKey(
                        name: "FK_TransactionValidationErrors_Transactions_TransactionId",
                        column: x => x.TransactionId,
                        principalSchema: "cashflow",
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "cashflow",
                table: "Categories",
                columns: new[] { "Id", "IsActive", "IsSystem", "Name", "NormalizedName", "ParentId" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000000001"), true, true, "Not Categorized", "NOT CATEGORIZED", null },
                    { new Guid("10000000-0000-0000-0000-000000000002"), true, false, "Income", "INCOME", null },
                    { new Guid("10000000-0000-0000-0000-000000000007"), true, false, "Housing", "HOUSING", null },
                    { new Guid("10000000-0000-0000-0000-000000000011"), true, false, "Groceries and Household", "GROCERIES AND HOUSEHOLD", null },
                    { new Guid("10000000-0000-0000-0000-000000000014"), true, false, "Transport", "TRANSPORT", null },
                    { new Guid("10000000-0000-0000-0000-000000000018"), true, false, "Health", "HEALTH", null },
                    { new Guid("10000000-0000-0000-0000-000000000021"), true, false, "Family", "FAMILY", null },
                    { new Guid("10000000-0000-0000-0000-000000000024"), true, false, "Lifestyle", "LIFESTYLE", null },
                    { new Guid("10000000-0000-0000-0000-000000000029"), true, false, "Financial", "FINANCIAL", null },
                    { new Guid("10000000-0000-0000-0000-000000000032"), true, false, "Gifts and Donations", "GIFTS AND DONATIONS", null },
                    { new Guid("10000000-0000-0000-0000-000000000033"), true, false, "Other", "OTHER", null },
                    { new Guid("10000000-0000-0000-0000-000000000003"), true, false, "Salary", "SALARY", new Guid("10000000-0000-0000-0000-000000000002") },
                    { new Guid("10000000-0000-0000-0000-000000000004"), true, false, "Benefits", "BENEFITS", new Guid("10000000-0000-0000-0000-000000000002") },
                    { new Guid("10000000-0000-0000-0000-000000000005"), true, false, "Interest", "INTEREST", new Guid("10000000-0000-0000-0000-000000000002") },
                    { new Guid("10000000-0000-0000-0000-000000000006"), true, false, "Other Income", "OTHER INCOME", new Guid("10000000-0000-0000-0000-000000000002") },
                    { new Guid("10000000-0000-0000-0000-000000000008"), true, false, "Mortgage or Rent", "MORTGAGE OR RENT", new Guid("10000000-0000-0000-0000-000000000007") },
                    { new Guid("10000000-0000-0000-0000-000000000009"), true, false, "Utilities", "UTILITIES", new Guid("10000000-0000-0000-0000-000000000007") },
                    { new Guid("10000000-0000-0000-0000-000000000010"), true, false, "Home Maintenance", "HOME MAINTENANCE", new Guid("10000000-0000-0000-0000-000000000007") },
                    { new Guid("10000000-0000-0000-0000-000000000012"), true, false, "Groceries", "GROCERIES", new Guid("10000000-0000-0000-0000-000000000011") },
                    { new Guid("10000000-0000-0000-0000-000000000013"), true, false, "Household Supplies", "HOUSEHOLD SUPPLIES", new Guid("10000000-0000-0000-0000-000000000011") },
                    { new Guid("10000000-0000-0000-0000-000000000015"), true, false, "Public Transport", "PUBLIC TRANSPORT", new Guid("10000000-0000-0000-0000-000000000014") },
                    { new Guid("10000000-0000-0000-0000-000000000016"), true, false, "Fuel", "FUEL", new Guid("10000000-0000-0000-0000-000000000014") },
                    { new Guid("10000000-0000-0000-0000-000000000017"), true, false, "Vehicle Costs", "VEHICLE COSTS", new Guid("10000000-0000-0000-0000-000000000014") },
                    { new Guid("10000000-0000-0000-0000-000000000019"), true, false, "Healthcare", "HEALTHCARE", new Guid("10000000-0000-0000-0000-000000000018") },
                    { new Guid("10000000-0000-0000-0000-000000000020"), true, false, "Insurance", "INSURANCE", new Guid("10000000-0000-0000-0000-000000000018") },
                    { new Guid("10000000-0000-0000-0000-000000000022"), true, false, "Childcare", "CHILDCARE", new Guid("10000000-0000-0000-0000-000000000021") },
                    { new Guid("10000000-0000-0000-0000-000000000023"), true, false, "Education", "EDUCATION", new Guid("10000000-0000-0000-0000-000000000021") },
                    { new Guid("10000000-0000-0000-0000-000000000025"), true, false, "Dining Out", "DINING OUT", new Guid("10000000-0000-0000-0000-000000000024") },
                    { new Guid("10000000-0000-0000-0000-000000000026"), true, false, "Entertainment", "ENTERTAINMENT", new Guid("10000000-0000-0000-0000-000000000024") },
                    { new Guid("10000000-0000-0000-0000-000000000027"), true, false, "Shopping", "SHOPPING", new Guid("10000000-0000-0000-0000-000000000024") },
                    { new Guid("10000000-0000-0000-0000-000000000028"), true, false, "Holidays and Travel", "HOLIDAYS AND TRAVEL", new Guid("10000000-0000-0000-0000-000000000024") },
                    { new Guid("10000000-0000-0000-0000-000000000030"), true, false, "Bank Fees", "BANK FEES", new Guid("10000000-0000-0000-0000-000000000029") },
                    { new Guid("10000000-0000-0000-0000-000000000031"), true, false, "Taxes", "TAXES", new Guid("10000000-0000-0000-0000-000000000029") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_BalanceCheckpoints_AccountId_Date",
                schema: "imports",
                table: "BalanceCheckpoints",
                columns: new[] { "AccountId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_BalanceCheckpoints_ImportBatchId",
                schema: "imports",
                table: "BalanceCheckpoints",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_BankAccountOwners_MemberId",
                schema: "cashflow",
                table: "BankAccountOwners",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_BankAccounts_Bank_Iban",
                schema: "cashflow",
                table: "BankAccounts",
                columns: new[] { "Bank", "Iban" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Categories_ParentId_NormalizedName",
                schema: "cashflow",
                table: "Categories",
                columns: new[] { "ParentId", "NormalizedName" },
                unique: true,
                filter: "[ParentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ImportAttempts_ImportBatchId_AttemptNumber",
                schema: "imports",
                table: "ImportAttempts",
                columns: new[] { "ImportBatchId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_AccountId",
                schema: "imports",
                table: "ImportBatches",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportJobOutbox_DispatchedAtUtc_CreatedAtUtc",
                schema: "imports",
                table: "ImportJobOutbox",
                columns: new[] { "DispatchedAtUtc", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportJobOutbox_ImportBatchId",
                schema: "imports",
                table: "ImportJobOutbox",
                column: "ImportBatchId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InternalTransfers_IncomingTransactionId",
                schema: "cashflow",
                table: "InternalTransfers",
                column: "IncomingTransactionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InternalTransfers_OutgoingTransactionId",
                schema: "cashflow",
                table: "InternalTransfers",
                column: "OutgoingTransactionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_AccountId_BankTransactionId",
                schema: "cashflow",
                table: "Transactions",
                columns: new[] { "AccountId", "BankTransactionId" },
                unique: true,
                filter: "[BankTransactionId] IS NOT NULL AND [Status] = 'Valid'");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_AccountId_EffectiveDate_Id",
                schema: "cashflow",
                table: "Transactions",
                columns: new[] { "AccountId", "EffectiveDate", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_AccountId_FingerprintVersion_DuplicateFingerprint",
                schema: "cashflow",
                table: "Transactions",
                columns: new[] { "AccountId", "FingerprintVersion", "DuplicateFingerprint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_CategoryId",
                schema: "cashflow",
                table: "Transactions",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_ImportBatchId",
                schema: "cashflow",
                table: "Transactions",
                column: "ImportBatchId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BalanceCheckpoints",
                schema: "imports");

            migrationBuilder.DropTable(
                name: "BankAccountOwners",
                schema: "cashflow");

            migrationBuilder.DropTable(
                name: "ImportAttempts",
                schema: "imports");

            migrationBuilder.DropTable(
                name: "ImportJobOutbox",
                schema: "imports");

            migrationBuilder.DropTable(
                name: "InternalTransfers",
                schema: "cashflow");

            migrationBuilder.DropTable(
                name: "TransactionValidationErrors",
                schema: "cashflow");

            migrationBuilder.DropTable(
                name: "FamilyMembers",
                schema: "cashflow");

            migrationBuilder.DropTable(
                name: "Transactions",
                schema: "cashflow");

            migrationBuilder.DropTable(
                name: "Categories",
                schema: "cashflow");

            migrationBuilder.DropTable(
                name: "ImportBatches",
                schema: "imports");

            migrationBuilder.DropTable(
                name: "BankAccounts",
                schema: "cashflow");
        }
    }
}
