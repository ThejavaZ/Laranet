using System.Net;
using System.Net.Sockets;
using Laranet.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Laranet.Tests.Unit.Mail;

public class SmtpMailerTests
{
    [Fact]
    public async Task SendAsync_ShouldDeliverPlainAndHtmlBodyToSmtpServer()
    {
        await using var server = new SmtpStubServer();
        var options = Options.Create(new MailOptions
        {
            Host = "127.0.0.1",
            Port = server.Port,
            From = "no-reply@test.local",
        });

        await new SmtpMailer(options).SendAsync(new WelcomeMail(
            "user@example.com",
            "Javier",
            "https://example.com/welcome"));

        var message = await server.WaitForMessageAsync();

        Assert.Contains("Subject: Welcome", message, StringComparison.Ordinal);
        Assert.Contains("From: no-reply@test.local", message, StringComparison.Ordinal);
        Assert.Contains("To: user@example.com", message, StringComparison.Ordinal);
        Assert.Contains("multipart/alternative", message, StringComparison.Ordinal);
        Assert.Contains("Hello Javier", message, StringComparison.Ordinal);
        Assert.Contains("<p>Welcome, Javier</p>", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SendAsync_ShouldThrow_WhenHostIsMissing()
    {
        var mailer = new SmtpMailer(Options.Create(new MailOptions { Host = string.Empty }));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mailer.SendAsync(new WelcomeMail("user@example.com", "Javier", "link")));

        Assert.Contains("SMTP host is not configured", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SendAsync_ShouldThrow_WhenRecipientIsMissing()
    {
        var mailer = new SmtpMailer(Options.Create(new MailOptions { Host = "127.0.0.1" }));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => mailer.SendAsync(new EmptyRecipientMail()));
    }

    [Fact]
    public void AddLaranetMail_ShouldRegisterMailerAndBindSmtpOptions()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Smtp:Host"] = "mailpit",
                ["Smtp:Port"] = "1025",
                ["Smtp:From"] = "app@test.local",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLaranetMail(configuration);

        using var provider = services.BuildServiceProvider();
        var mailer = provider.GetRequiredService<IMailer>();
        var options = provider.GetRequiredService<IOptions<MailOptions>>().Value;

        Assert.IsType<SmtpMailer>(mailer);
        Assert.Equal("mailpit", options.Host);
        Assert.Equal(1025, options.Port);
        Assert.Equal("app@test.local", options.From);
    }

    [Fact]
    public async Task SendAsync_ShouldRenderHtmlFromViewName()
    {
        await using var server = new SmtpStubServer();
        var options = Options.Create(new MailOptions
        {
            Host = "127.0.0.1",
            Port = server.Port,
            From = "no-reply@test.local",
        });
        var renderer = new StubRenderer("<p>From Razor view</p>");
        var mailer = new SmtpMailer(options, renderer);

        await mailer.SendAsync(new ViewMail("user@example.com"));

        var message = await server.WaitForMessageAsync();

        Assert.Equal("Welcome", renderer.LastViewName);
        Assert.Contains("<p>From Razor view</p>", message, StringComparison.Ordinal);
        Assert.Contains("multipart/alternative", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SendAsync_ShouldThrow_WhenViewNameHasNoRenderer()
    {
        var mailer = new SmtpMailer(Options.Create(new MailOptions { Host = "127.0.0.1" }));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mailer.SendAsync(new ViewMail("user@example.com")));

        Assert.Contains("requires IMailViewRenderer", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddLaranetMail_ShouldResolveViewRendererEvenWhenMvcIsRegisteredAfterwards()
    {
        var services = new ServiceCollection();
        services.AddLaranetMail();
        services.AddControllersWithViews();

        using var provider = services.BuildServiceProvider();

        Assert.IsType<RazorMailViewRenderer>(provider.GetRequiredService<IMailViewRenderer>());
    }

    [Fact]
    public async Task AddLaranetMail_ShouldFailOnlyWhenRenderingAViewWithoutMvc()
    {
        var services = new ServiceCollection();
        services.AddLaranetMail();

        using var provider = services.BuildServiceProvider();

        Assert.IsType<SmtpMailer>(provider.GetRequiredService<IMailer>());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => provider.GetRequiredService<IMailViewRenderer>().RenderAsync("Welcome"));

        Assert.Contains("AddControllersWithViews()", exception.Message, StringComparison.Ordinal);
    }

    private sealed class ViewMail(string to) : IMailable
    {
        public string To => to;
        public string Subject => "Welcome";
        public string TextBody => "Plain text";
        public string? HtmlBody => null;
        public string? ViewName => "Welcome";
    }

    private sealed class StubRenderer(string html) : IMailViewRenderer
    {
        public string? LastViewName { get; private set; }

        public Task<string> RenderAsync(
            string viewName,
            object? model = null,
            CancellationToken cancellationToken = default)
        {
            LastViewName = viewName;
            return Task.FromResult(html);
        }
    }

    private sealed record WelcomeMail(string To, string Name, string Link) : IMailable
    {
        public string Subject => "Welcome";
        public string TextBody => $"Hello {Name}, visit {Link}";
        public string? HtmlBody => $"<p>Welcome, {Name}</p><a href=\"{Link}\">Open</a>";
    }

    private sealed class EmptyRecipientMail : IMailable
    {
        public string To => string.Empty;
        public string Subject => "Empty";
        public string TextBody => "Body";
        public string? HtmlBody => null;
    }

    private sealed class SmtpStubServer : IAsyncDisposable
    {
        private readonly TcpListener listener;
        private readonly TaskCompletionSource<string> message = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly CancellationTokenSource cts = new();
        private readonly Task acceptTask;

        public SmtpStubServer()
        {
            listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            acceptTask = AcceptAsync();
        }

        public int Port { get; }

        public Task<string> WaitForMessageAsync() => message.Task.WaitAsync(TimeSpan.FromSeconds(10));

        private async Task AcceptAsync()
        {
            try
            {
                using var client = await listener.AcceptTcpClientAsync(cts.Token);
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream);
                await using var writer = new StreamWriter(stream) { AutoFlush = true, NewLine = "\r\n" };

                await writer.WriteLineAsync("220 stub ESMTP");

                while (!cts.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync(cts.Token);

                    if (line is null)
                    {
                        break;
                    }

                    if (line.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase) ||
                        line.StartsWith("HELO", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("250-stub");
                        await writer.WriteLineAsync("250 OK");
                    }
                    else if (line.StartsWith("DATA", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");

                        var body = new List<string>();
                        string? dataLine;

                        while ((dataLine = await reader.ReadLineAsync(cts.Token)) is not null &&
                               dataLine != ".")
                        {
                            body.Add(dataLine);
                        }

                        message.TrySetResult(string.Join("\r\n", body));
                        await writer.WriteLineAsync("250 OK");
                    }
                    else if (line.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("221 Bye");
                        break;
                    }
                    else
                    {
                        await writer.WriteLineAsync("250 OK");
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (IOException)
            {
            }
        }

        public async ValueTask DisposeAsync()
        {
            cts.Cancel();
            listener.Stop();

            try
            {
                await acceptTask;
            }
            catch (OperationCanceledException)
            {
            }

            cts.Dispose();
        }
    }
}
