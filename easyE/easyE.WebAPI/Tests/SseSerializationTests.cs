using easyE.WebAPI.Api;

namespace easyE.WebAPI.Tests;

public class SseSerializationTests
{
    [Test]
    public async Task NullEventDataSerializesAsJsonNull()
    {
        await WebApiEndpoints.SerializeEventData(null).Should().BeEqualTo("null");
    }
}
