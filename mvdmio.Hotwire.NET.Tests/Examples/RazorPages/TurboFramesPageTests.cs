using System.Net;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace mvdmio.Hotwire.NET.Tests.Examples.RazorPages;

public sealed class TurboFramesPageTests : IClassFixture<WebApplicationFactory<Program>>
{
   private readonly HttpClient _client;

   public TurboFramesPageTests(WebApplicationFactory<Program> factory)
   {
      _client = factory.CreateClient();
   }

   [Fact]
   public async Task Button_ShouldLeadToTheFrameWithoutTheRestOfThePage()
   {
      var page = await _client.GetStringAsync("/example/turbo-frames");
      var button = Regex.Match(page, """<a\b[^>]*data-turbo-frame="content"[^>]*>""").Value;
      var address = Regex.Match(button, "href=\"([^\"]+)\"").Groups[1].Value;

      using var response = await _client.GetAsync(address);
      var content = await response.Content.ReadAsStringAsync();

      response.StatusCode.Should().Be(HttpStatusCode.OK);
      content.Should().Contain("""<turbo-frame id="content">""");
      content.Should().NotContain("<html");
   }
}
