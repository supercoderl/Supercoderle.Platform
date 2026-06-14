using System.Net;
using SIPSorcery.Media;
using SIPSorcery.Net;
using SIPSorceryMedia.Abstractions;
using WebSocketSharp.Server;

namespace SipCallWebRTC.Services;

/// <summary>
/// Runs the WebRTC signaling WebSocket server for the lifetime of the app.
/// A browser connects to ws://&lt;host&gt;:8089/ , the server creates an
/// RTCPeerConnection, sends the SDP offer and exchanges ICE candidates.
///
/// Milestone 1: the server plays a test audio source (music) to the browser
/// so we can confirm the media path works. Milestone 2 will swap this audio
/// source for a real SIP call leg.
/// </summary>
public class WebRTCSignalingService : IHostedService
{
    private const string STUN_URL = "stun:stun.l.google.com:19302";
    private const int WEBSOCKET_PORT = 8089;

    private readonly ILogger<WebRTCSignalingService> _logger;
    private WebSocketServer? _webSocketServer;

    public WebRTCSignalingService(ILogger<WebRTCSignalingService> logger)
    {
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        // Dev: bind to loopback. On the VPS bind to IPAddress.Any (or the public IP).
        _webSocketServer = new WebSocketServer(IPAddress.Loopback, WEBSOCKET_PORT);
        _webSocketServer.AddWebSocketService<WebRTCWebSocketPeer>(
            "/",
            peer => peer.CreatePeerConnection = CreatePeerConnection);
        _webSocketServer.Start();

        _logger.LogInformation(
            "WebRTC signaling listening on ws://{Address}:{Port}/",
            _webSocketServer.Address, _webSocketServer.Port);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _webSocketServer?.Stop();
        _logger.LogInformation("WebRTC signaling stopped.");
        return Task.CompletedTask;
    }

    private Task<RTCPeerConnection> CreatePeerConnection()
    {
        var config = new RTCConfiguration
        {
            iceServers = new List<RTCIceServer> { new RTCIceServer { urls = STUN_URL } }
        };
        var pc = new RTCPeerConnection(config);

        // Test audio source: the server streams music to the browser.
        var audioSource = new AudioExtrasSource(
            new AudioEncoder(),
            new AudioSourceOptions { AudioSource = AudioSourcesEnum.Music });
        audioSource.OnAudioSourceEncodedSample += pc.SendAudio;

        var audioTrack = new MediaStreamTrack(
            audioSource.GetAudioSourceFormats(), MediaStreamStatusEnum.SendRecv);
        pc.addTrack(audioTrack);

        pc.OnAudioFormatsNegotiated += formats =>
            audioSource.SetAudioSourceFormat(formats.First());

        pc.onconnectionstatechange += async state =>
        {
            _logger.LogInformation("Peer connection state -> {State}", state);

            switch (state)
            {
                case RTCPeerConnectionState.connected:
                    await audioSource.StartAudio();
                    break;
                case RTCPeerConnectionState.failed:
                    pc.Close("ice failure");
                    break;
                case RTCPeerConnectionState.closed:
                    await audioSource.CloseAudio();
                    break;
            }
        };

        pc.oniceconnectionstatechange += s => _logger.LogDebug("ICE state -> {State}", s);

        return Task.FromResult(pc);
    }
}
