using Sartlan.Application.Modules.Updates;
using Xunit;

namespace Sartlan.Tests.Updates;

public class UpdateHostTests
{
    [Fact]
    public void A_bind_reads_as_source_destination_and_ignores_the_mode()
    {
        Assert.Equal(("/host/data", "/app/data"), UpdateHost.ParseBind("/host/data:/app/data:rw"));
        Assert.Equal(("/host/data", "/app/data"), UpdateHost.ParseBind("/host/data:/app/data"));
        Assert.Null(UpdateHost.ParseBind(null));
        Assert.Null(UpdateHost.ParseBind(""));
    }

    [Fact]
    public void The_parent_of_the_data_mount_is_the_checkout_compose_was_run_from()
    {
        Assert.Equal("/home/user/sartlan", UpdateHost.HostDirectoryOf("/home/user/sartlan/data"));
        Assert.Equal("/home/user/sartlan", UpdateHost.HostDirectoryOf("/home/user/sartlan/data/"));
        Assert.Equal("/", UpdateHost.HostDirectoryOf("/data"));
    }

    [Fact]
    public void A_token_wearing_https_url_never_survives_the_log_redactor()
    {
        var line = "fatal: unable to access 'https://oauth2:super-secret@gitverse.ru/psinion/sartlan.git/'";

        var redacted = UpdateHost.RedactCredentials(line);

        Assert.DoesNotContain("super-secret", redacted);
        Assert.Contains("https://***@gitverse.ru/psinion/sartlan.git/", redacted);
    }
}
