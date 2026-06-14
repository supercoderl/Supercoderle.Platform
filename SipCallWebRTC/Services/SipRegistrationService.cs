using Microsoft.Extensions.Options;
using SipCallWebRTC.Models;
using SIPSorcery.SIP;
using SIPSorcery.SIP.App;

namespace SipCallWebRTC.Services;

/// <summary>
/// Milestone 2a: register the provider extension over the provider's WSS for the
/// lifetime of the app. When this logs "registration SUCCESSFUL" we know the
/// credentials + web socket transport work, and we can move on to placing calls.
/// </summary>
public class SipRegistrationService : IHostedService
{
    private readonly ILogger<SipRegistrationService> _logger;
    private readonly SipAccountOptions _opts;

    private SIPTransport? _sipTransport;
    private SIPRegistrationUserAgent? _regUserAgent;

    public SipRegistrationService(ILogger<SipRegistrationService> logger, IOptions<SipAccountOptions> opts)
    {
        _logger = logger;
        _opts = opts.Value;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_opts.IsConfigured)
        {
            _logger.LogWarning("SipAccount is not configured (Extension empty) - skipping SIP registration.");
            return Task.CompletedTask;
        }

        _sipTransport = new SIPTransport();
        // Outbound SIP over (secure) web socket, per RFC 7118.
        _sipTransport.AddSIPChannel(new SIPClientWebSocketChannel());

        _regUserAgent = new SIPRegistrationUserAgent(
            _sipTransport,
            _opts.Extension,                 // username
            _opts.Password,                  // password
            _opts.Server,                    // registrar, e.g. sips:host:port;transport=wss
            _opts.Expiry,                    // expiry seconds
            maxRegistrationAttemptTimeout: 60,
            registerFailureRetryInterval: 300,
            maxRegisterAttempts: 3,
            exitOnUnequivocalFailure: true,
            sendUsernameInContactHeader: false);

        _regUserAgent.RegistrationSuccessful += (uri, resp) =>
            _logger.LogInformation("SIP registration SUCCESSFUL for {Uri}.", uri);
        _regUserAgent.RegistrationFailed += (uri, resp, err) =>
            _logger.LogError("SIP registration FAILED for {Uri}: {Error}", uri, err);
        _regUserAgent.RegistrationTemporaryFailure += (uri, resp, err) =>
            _logger.LogWarning("SIP registration temporary failure for {Uri}: {Error}", uri, err);
        _regUserAgent.RegistrationRemoved += (uri, resp) =>
            _logger.LogWarning("SIP registration removed for {Uri}.", uri);

        _regUserAgent.Start();
        _logger.LogInformation(
            "SIP registration agent started for extension {Ext} via {Server}.",
            _opts.Extension, _opts.Server);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _regUserAgent?.Stop();
        _sipTransport?.Shutdown();
        _logger.LogInformation("SIP registration agent stopped.");
        return Task.CompletedTask;
    }
}
