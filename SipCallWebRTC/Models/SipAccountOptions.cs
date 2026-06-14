namespace SipCallWebRTC.Models;

/// <summary>
/// SIP account details supplied by the third party / call-center provider.
/// Bound from the "SipAccount" section of appsettings.json.
/// </summary>
public class SipAccountOptions
{
    public const string SectionName = "SipAccount";

    /// <summary>Full secure web socket URL, e.g. wss://sip.provider.com:7443/ws</summary>
    public string WebSocketUri { get; set; } = string.Empty;

    /// <summary>
    /// SIP registrar address SIPSorcery sends REGISTER to. For a web socket
    /// transport use a SIP URI form, e.g. sips:sip.provider.com:7443;transport=wss
    /// </summary>
    public string Server { get; set; } = string.Empty;

    /// <summary>SIP realm / auth domain.</summary>
    public string Realm { get; set; } = string.Empty;

    /// <summary>The extension = SIP username.</summary>
    public string Extension { get; set; } = string.Empty;

    /// <summary>Password for the extension.</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>Registration expiry in seconds.</summary>
    public int Expiry { get; set; } = 120;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Extension);
}
