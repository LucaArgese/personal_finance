using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Infrastructure.Imports;

namespace PersonalFinance.Infrastructure.IntegrationTests;

[TestClass]
public sealed class BankStatementParserTests
{
    [TestMethod]
    [DataRow(BankProvider.AbnAmro, "abn-amro.csv")]
    [DataRow(BankProvider.Bunq, "bunq.csv")]
    [DataRow(BankProvider.Revolut, "revolut.csv")]
    public async Task SanitizedProviderFixtureMapsIdentityBalancesAndSignedRows(BankProvider bank, string fixture)
    {
        // Scenario: a sanitized representative export for the selected provider is parsed; IBAN, balances, IDs, dates, signs, currencies, quoting, and optional foreign amounts normalize without domain construction.
        var parser = create(bank);
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));

        var statement = await parser.ParseAsync(stream, CancellationToken.None);

        Assert.AreEqual("NL91ABNA0417164300", statement.Iban);
        Assert.HasCount(2, statement.Rows);
        Assert.IsTrue(statement.Rows.All(row => row.Errors.Count == 0));
        Assert.AreEqual(TransactionDirection.Outgoing, statement.Rows[0].Details.Direction);
        Assert.AreEqual(TransactionDirection.Incoming, statement.Rows[1].Details.Direction);
        Assert.IsNotNull(statement.OpeningBalance);
        Assert.IsNotNull(statement.ClosingBalance);
        Assert.AreEqual(Currency.Eur, statement.BalanceCurrency);
        if (bank == BankProvider.Revolut)
        {
            Assert.AreEqual(10m, statement.Rows[0].Details.OriginalAmount!.Value.Amount);
            Assert.AreEqual(Currency.Usd, statement.Rows[0].Details.OriginalCurrency);
        }
    }

    [TestMethod]
    public async Task MalformedAndZeroRowsRemainRowLocalWhileUnknownStructureFailsBatch()
    {
        // Scenario: Bunq data contains a zero row and malformed fields plus a structurally unrelated file; row problems remain importable review results while the unknown layout gets one readable batch error.
        const string csv = "Date,Amount,Currency,Account,Description\n2026-08-01,0,EUR,NL91ABNA0417164300,Zero\nnot-a-date,bad,GBP,NL91ABNA0417164300,Broken";
        await using var content = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var statement = await new BunqCsvStatementParser().ParseAsync(content, CancellationToken.None);

        Assert.HasCount(2, statement.Rows);
        Assert.AreEqual(0m, statement.Rows[0].Details.ChargedAmount!.Value.Amount);
        Assert.IsTrue(statement.Rows[1].Errors.Count >= 3);
        await using var unknown = new MemoryStream("foo,bar\n1,2"u8.ToArray());
        var exception = await Assert.ThrowsExactlyAsync<InvalidDataException>(() => new BunqCsvStatementParser().ParseAsync(unknown, CancellationToken.None));
        StringAssert.Contains(exception.Message, "not recognized");
    }

    [TestMethod]
    public void ResolverSelectsOnlyConfiguredProviderAdapters()
    {
        // Scenario: all three built-in strategies are configured; each stable bank enum resolves deterministically to its owning parser.
        IBankStatementParser[] parsers = [new AbnAmroCsvStatementParser(), new BunqCsvStatementParser(), new RevolutCsvStatementParser()];
        var resolver = new BankStatementParserResolver(parsers);

        Assert.IsInstanceOfType<AbnAmroCsvStatementParser>(resolver.Resolve(BankProvider.AbnAmro));
        Assert.IsInstanceOfType<BunqCsvStatementParser>(resolver.Resolve(BankProvider.Bunq));
        Assert.IsInstanceOfType<RevolutCsvStatementParser>(resolver.Resolve(BankProvider.Revolut));
    }

    private static IBankStatementParser create(BankProvider bank) => bank switch
    {
        BankProvider.AbnAmro => new AbnAmroCsvStatementParser(),
        BankProvider.Bunq => new BunqCsvStatementParser(),
        BankProvider.Revolut => new RevolutCsvStatementParser(),
        _ => throw new ArgumentOutOfRangeException(nameof(bank))
    };
}
