using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Domain.Tests.Cashflow;

[TestClass]
public sealed class MoneyAndIdentityTests
{
    [TestMethod]
    public void MoneyRejectsNegativeAndRoundsToConfiguredScale()
    {
        // Scenario: imported monetary data must be absolute and fixed to four decimal places; negatives fail while excess precision uses banker rounding.
        Assert.ThrowsExactly<DomainRuleException>(() => new Money(-0.01m));
        Assert.AreEqual(12.3456m, new Money(12.34564m).Amount);
    }

    [TestMethod]
    public void IbanNormalizesWhitespaceAndCasing()
    {
        // Scenario: a valid ABN AMRO IBAN arrives with spaces and lowercase letters; normalization produces one stable account identity.
        var iban = new Iban("nl91 abna 0417 1643 00");

        Assert.AreEqual("NL91ABNA0417164300", iban.Value);
    }

    [TestMethod]
    public void IbanRejectsInvalidChecksum()
    {
        // Scenario: an account IBAN has a mistyped checksum; constructing the value rejects it before persistence or import matching.
        Assert.ThrowsExactly<DomainRuleException>(() => new Iban("NL00ABNA0417164300"));
    }

    [TestMethod]
    public void DuplicateFingerprintIsStableAcrossMatchingTextFormatting()
    {
        // Scenario: equivalent provider text differs only by casing and whitespace; the deterministic fingerprint remains identical for deduplication.
        var accountId = Guid.NewGuid();
        var first = DuplicateFingerprint.Create(accountId, new DateOnly(2026, 8, 14), new Money(10), Currency.Eur, "Corner  Shop", " Ref  1 ");
        var second = DuplicateFingerprint.Create(accountId, new DateOnly(2026, 8, 14), new Money(10), Currency.Eur, "corner shop", "ref 1");

        Assert.AreEqual(first, second);
        Assert.AreEqual(64, first.Length);
    }
}
