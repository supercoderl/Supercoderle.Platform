using Serilog;
using Serilog.Extensions.Logging;
using SipCallWebRTC.Models;
using SipCallWebRTC.Services;

namespace SipCallWebRTC
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Route SIPSorcery's internal logging through Serilog -> console.
            var seriLogger = new LoggerConfiguration()
                .Enrich.FromLogContext()
                .MinimumLevel.Is(Serilog.Events.LogEventLevel.Debug)
                .WriteTo.Console()
                .CreateLogger();
            SIPSorcery.LogFactory.Set(new SerilogLoggerFactory(seriLogger));

            // Add services to the container.
            builder.Services.AddRazorPages();

            // Start the WebRTC signaling websocket once, for the app's lifetime.
            builder.Services.AddHostedService<WebRTCSignalingService>();

            // SIP provider account + registration over the provider's WSS.
            builder.Services.Configure<SipAccountOptions>(
                builder.Configuration.GetSection(SipAccountOptions.SectionName));
            builder.Services.AddHostedService<SipRegistrationService>();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
                // HTTPS redirect only in production: in dev we serve over http://localhost
                // so the browser can open the insecure ws:// signaling socket.
                app.UseHttpsRedirection();
            }

            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            app.MapRazorPages();

            app.Run();
        }
    }
}
