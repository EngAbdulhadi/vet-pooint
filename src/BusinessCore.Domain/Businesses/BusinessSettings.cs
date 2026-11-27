namespace BusinessCore.Domain.Businesses;

public sealed class BusinessSettings
{
    // ISO 4217 Maintenance Agency, List One (2026-09-17). Includes fund codes.
    // https://www.six-group.com/dam/download/financial-information/data-center/iso-currrency/lists/list-one.xml
    private static readonly HashSet<string> CurrencyCodes = new("""
        AED AFN ALL AMD AOA ARS AUD AWG AZN BAM BBD BDT BHD BIF BMD BND BOB BOV BRL BSD BTN BWP BYN BZD
        CAD CDF CHE CHF CHW CLF CLP CNY COP COU CRC CUP CVE CZK DJF DKK DOP DZD EGP ERN ETB EUR FJD FKP
        GBP GEL GHS GIP GMD GNF GTQ GYD HKD HNL HTG HUF IDR ILS INR IQD IRR ISK JMD JOD JPY KES KGS KHR
        KMF KPW KRW KWD KYD KZT LAK LBP LKR LRD LSL LYD MAD MDL MGA MKD MMK MNT MOP MRU MUR MVR MWK MXN
        MXV MYR MZN NAD NGN NIO NOK NPR NZD OMR PAB PEN PGK PHP PKR PLN PYG QAR RON RSD RUB RWF SAR SBD
        SCR SDG SEK SGD SHP SLE SOS SRD SSP STN SVC SYP SZL THB TJS TMT TND TOP TRY TTD TWD TZS UAH UGX
        USD USN UYI UYU UYW UZS VED VES VND VUV WST XAD XAF XAG XAU XBA XBB XBC XBD XCD XCG XDR XOF
        XPD XPF XPT XSU XTS XUA XXX YER ZAR ZMW ZWG
        """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);

    private BusinessSettings() { }

    internal BusinessSettings(Guid businessId, string timeZone, string currency)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZone);
        // Unix zoneinfo can also contain system aliases and alternate rule directories.
        if (timeZone is "localtime" or "posixrules" ||
            timeZone.StartsWith("posix/", StringComparison.Ordinal) ||
            timeZone.StartsWith("right/", StringComparison.Ordinal) ||
            !TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var zone) || !zone.HasIanaId)
        {
            throw new ArgumentException("A recognized IANA time zone is required.", nameof(timeZone));
        }

        if (!CurrencyCodes.Contains(currency))
        {
            throw new ArgumentException("An uppercase ISO 4217 currency code is required.", nameof(currency));
        }

        BusinessId = businessId;
        TimeZone = zone.Id;
        Currency = currency;
    }

    public Guid BusinessId { get; private set; }
    public string TimeZone { get; private set; } = null!;
    public string Currency { get; private set; } = null!;

    public bool SupportsPricePrecision(decimal price)
    {
        if (!CurrencyCodes.Contains(Currency)) return false;
        // Minor units from the same ISO list as CurrencyCodes. For N.A., use the catalog column scale.
        var digits = Currency switch
        {
            "BIF" or "CLP" or "DJF" or "GNF" or "ISK" or "JPY" or "KMF" or "KRW" or "PYG" or "RWF"
                or "UGX" or "UYI" or "VND" or "VUV" or "XAF" or "XOF" or "XPF" => 0,
            "BHD" or "IQD" or "JOD" or "KWD" or "LYD" or "OMR" or "TND" => 3,
            "CLF" or "UYW" or "XAG" or "XAU" or "XBA" or "XBB" or "XBC" or "XBD" or "XDR"
                or "XPD" or "XPT" or "XSU" or "XTS" or "XUA" or "XXX" => 4,
            _ => 2
        };
        return decimal.Round(price, digits) == price;
    }
}
