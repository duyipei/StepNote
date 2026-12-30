using System.Net;
using System.Net.Http;
using System.Text.Json;
using Xunit;

namespace StepNote.Tests;
public sealed class AiTests
{
    static readonly AiProfile Profile = new(Guid.NewGuid().ToString("N"), "sample", AiProfile.Custom, "https://example.invalid/v1", "demo");

    [Theory]
    [InlineData("https://example.invalid","https://example.invalid/v1/chat/completions")]
    [InlineData("https://example.invalid/compatible-mode/v1/", "https://example.invalid/compatible-mode/v1/chat/completions")]
    [InlineData("https://example.invalid/v1/chat/completions","https://example.invalid/v1/chat/completions")]
    [InlineData("http://localhost:8888/v1","http://localhost:8888/v1/chat/completions")]
    public void Endpoint_formats(string url, string expected)
        => Assert.Equal(expected, (Profile with { Address = url }).Endpoint().AbsoluteUri);

    [Theory]
    [InlineData("http://example.invalid")]
    [InlineData("https://user:pass@example.invalid")]
    [InlineData("https://example.invalid/v1?key=x")]
    [InlineData("https://example.invalid/#invalid")]
    [InlineData("file:///C:/test")]
    public void Rejects_untrusted_url_shapes(string url)
        => Assert.Throws<AiException>(() => (Profile with { Address = url }).Endpoint());

    [Fact]
    public void Credentials_are_isolated_by_profile_and_address()
    {
        Assert.NotEqual(AiCredentials.Target(Profile), AiCredentials.Target(Profile with { Id = Guid.NewGuid().ToString("N") }));
        Assert.NotEqual(AiCredentials.Target(Profile), AiCredentials.Target(Profile with { Address = "https://other.invalid" }));
        Assert.Equal(AiCredentials.Target(Profile), AiCredentials.Target(Profile with { Name = "renamed" }));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"steps\":[]}")]
    [InlineData("{\"steps\":[{\"text\":\"A\"}]}")]
    [InlineData("{\"steps\":[{\"text\":\"A\",\"children\":[{}]}]}")]
    [InlineData("{\"steps\":[{\"text\":\" \",\"children\":[]}]}")]
    [InlineData("{\"steps\":[{\"text\":\"A\",\"children\":[\"\"]}]}")]
    public void Malformed_results_are_rejected_as_a_whole(string text)
        => Assert.Throws<AiException>(() => AiSteps.Parse(text, false));

    [Fact]
    public void Auto_requires_an_opt_in_and_empty_step_body()
    {
        var ai = new AiOptions { Enabled = true, ActiveId = Profile.Id, Profiles = [Profile] };
        var n = new Note { Rows = [new("", "step")] };
        bool Eligible(bool body = true) => AiSteps.AutoEligible(ai, n, body, "A");
        Assert.False(Eligible());
        ai.AutoPaste = true;
        Assert.True(Eligible());
        Assert.False(Eligible(false));
        n.Paragraph = true;
        Assert.False(Eligible());
        n.Paragraph = false;
        n.Title = "old";
        Assert.False(Eligible());
        n.Title = "";
        n.Type = "备忘录";
        Assert.False(Eligible());
    }

    sealed class Mock(Func<HttpRequestMessage, Task<HttpResponseMessage>> run) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) => run(request);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task Limits_payload_and_accepts_both_protocols(bool messages, bool include)
    {
        var parent = new Part("prepare", "step") { Raw = "hidden-raw" };
        var n = new Note { Title = "private-title", AiOriginal = "private-original", Rows =
            [parent, new("sibling", "step"), new("image-id", "image"), new("hidden-code", "code")] };
        var input = AiInput.ForStep(n, parent, "extra", false, include);
        int calls = 0;
        using var http = new HttpClient(new Mock(async request =>
        {
            calls++;
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal(messages ? "/v1/messages" : "/v1/chat/completions", request.RequestUri?.AbsolutePath);
            var body = await request.Content!.ReadAsStringAsync();
            Assert.Equal(include, body.Contains("sibling"));
            Assert.Contains("extra", body);
            Assert.Contains("prepare", body);
            foreach (var value in new[] { "hidden-raw", "image-id", "private-original", "private-title", "hidden-code", "fake-test-key" })
                Assert.DoesNotContain(value, body);
            string result = """{"children":["check","send"]}""";
            var response = messages
                ? JsonSerializer.Serialize(new { stop_reason = "end_turn", content = new[] { new { type = "text", text = result } } })
                : JsonSerializer.Serialize(new { choices = new[] { new { finish_reason = "stop", message = new { content = result } } } });
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(response) };
        }));
        var p = Profile with { Provider = messages ? AiProfile.Messages : AiProfile.Custom };
        var parts = await new AiClient(http).Analyze(p, "fake-test-key", input, default);
        Assert.Equal(2, parts.Count);
        Assert.All(parts, x => Assert.True(x.ChildStep && !x.Done));
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData(302)]
    [InlineData(401)]
    [InlineData(402)]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(200)]
    public async Task Errors_not_retried_or_echoed(int status)
    {
        int calls = 0;
        using var http = new HttpClient(new Mock(_ =>
        {
            calls++;
            return Task.FromResult(new HttpResponseMessage((HttpStatusCode)status)
            {
                Content = new StringContent("""{"choices":[{"finish_reason":"length","message":{"content":"private-content"}}]}""")
            });
        }));
        var error = await Assert.ThrowsAsync<AiException>(() => new AiClient(http).Analyze(Profile, "test-only", AiInput.Sample, default));
        Assert.DoesNotContain("private-content", error.Message);
        Assert.Equal(1, calls);
    }
}
