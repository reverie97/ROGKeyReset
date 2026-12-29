using System.Xml.Linq;

namespace ROGKeyReset;

// the shortcuts a profile can turn off
readonly record struct KeyBlocks(bool AltTab, bool AltF4, bool FanKeys)
{
    public bool Any() => AltTab || AltF4 || FanKeys;

    public static KeyBlocks Parse(string xml)
    {
        var mode = XDocument.Parse(xml).Root?.Element("gaming_mode");
        return new(IsOn("disable_alt_tab"), IsOn("disable_alt_f4"), IsOn("disable_fan"));

        bool IsOn(string name) => mode?.Element(name)?.Value.Trim() == "1";
    }

    // same layout the agent writes itself
    public string ToXml() =>
        $"""
        <?xml version="1.0" encoding="UTF-8" standalone="no" ?>
        <root>
            <gaming_mode>
                <disable_alt_tab>{(AltTab ? 1 : 0)}</disable_alt_tab>
                <disable_alt_f4>{(AltF4 ? 1 : 0)}</disable_alt_f4>
                <disable_fan>{(FanKeys ? 1 : 0)}</disable_fan>
            </gaming_mode>
        </root>

        """;

    public override string ToString()
    {
        var names = new List<string>();
        if (AltTab)
            names.Add("Alt+Tab");
        if (AltF4)
            names.Add("Alt+F4");
        if (FanKeys)
            names.Add("fan keys");

        return names.Count == 0 ? "none" : string.Join(", ", names);
    }
}
