# mvdmio.Hotwire.NET

This package makes it possible to use [Hotwire Turbo](https://turbo.hotwire.dev)
and [Hotwire Stimulus](https://stimulus.hotwire.dev) in your .NET project without any external dependency.

## Usage

After installation the NuGet package will automatically add the Turbo and Stimulus JS files to your project in
`wwwroot/js/lib`. See 'Configuration' below to change the default directory.

### Supported frameworks

Version 2.x targets `net10.0` and `net11.0` and requires the .NET 10 SDK or newer.
Projects on `net8.0` or `net9.0` should stay on version 1.10.0.

### Included Turbo and Stimulus versions

Version 2.1.0 includes Turbo 8.0.23 and Stimulus 3.2.2.

Turbo 8.0.21 and newer cancel a Turbo Frame request that is still loading when its frame leaves the page.
Earlier versions of this package include an older Turbo, in which such a late response can put back a session cookie
after the user signed out ([GHSA-qppm-g56g-fpvp](https://github.com/advisories/GHSA-qppm-g56g-fpvp)).
This affects apps that keep the session in a cookie, which ASP.NET Core cookie authentication does by default.

Turbo 8.0.21 also removed two things it had deprecated. Replace them when you upgrade:
- `Turbo.clearCache()` is now `Turbo.cache.clear()`.
- `data-turbo-cache="false"` is now `data-turbo-temporary`.

### Install the NuGet package

```
dotnet add package mvdmio.Hotwire.NET
```

### Add the Turbo and Stimulus scripts to your HTML

```
<script type="module" src="~/js/lib/turbo.js" asp-append-version="true"></script>
<script type="module "src="~/js/lib/stimulus.js" asp-append-version="true"></script>
```

Do not forget `type="module"` here, or you will get an error similar to
`Uncaught SyntaxError: export declarations may only appear at top level of a module`.

### Configuration

You can override the following properties in your project file (.csproj):

```
<PropertyGroup>
  /* True if the turbo.js file and stimulus.js files should be copied to your project on build. False otherwise. */
  <HotwireCopyDefaultFiles>true</HotwireCopyDefaultFiles>

  /* The base path that the build will copy the turbo.js and stimulus.js files to. */
  <HotwireCopyBaseDirectory>$(MSBuildProjectDirectory)\wwwroot\js\lib</HotwireCopyBaseDirectory>
</PropertyGroup>
```

## Turbo Streams
Turbo streams are supported for ASP.NET Core MVC and ASP.NET Core Razor Pages.

You can return the `TurboStreamActionResult` by using the `TurboStream(...)` extension methods on your `Controller` or `PageModel`.
The following actions are supported:
- Append and AppendMultiple
- Prepend and PrependMultiple
- Replace and ReplaceMultiple
- Update and UpdateMultiple
- Remove and RemoveMultiple
- Before and BeforeMultiple
- After and AfterMultiple
- Refresh

### Example
#### Using 'ExtendedController'
```csharp
public class MyController : ExtendedController
{
    public async Task<IActionResult> Index()
    {
        if (Request.IsTurboRequest())
        {
            var renderedPartial = await RenderView("_Content", DateTime.Now);
            return TurboStream(new ReplaceTurboAction("content", renderedPartial));
        }
        
        return Page();
    }
}
```

#### Using Controller extension methods
```csharp
public class MyController : Controller
{
    public async Task<IActionResult> Index()
    {
        if (Request.IsTurboRequest())
        {
            // 'this' keyword required here; otherwise the compiler can't call extension methods.
            var renderedPartial = await this.RenderView("_Content", DateTime.Now);
            return this.TurboStream(new ReplaceTurboAction("content", renderedPartial));
        }

        return Page();
    }
}
```

### Documentation
How to use: https://turbo.hotwired.dev/handbook/streams

Reference: https://turbo.hotwired.dev/reference/streams

## Turbo Broadcasting
Turbo broadcasting lets you send Turbo Streams to clients from the server. This is useful when you want to update clients
when a certain event occurs.

To start using broadcasting, make sure the following is added to your Program.cs:

```csharp
builder.Services.AddTurboStreamsBroadcasting();

app.UseTurboStreamsBroadcasting();
```

And make sure you have included the mvdmio.Hotwire.NET tag helpers if you're using Razor Pages or MVC:
```csharp
@addTagHelper *, mvdmio.Hotwire.NET
```

This makes the ``ITurboBroadcaster`` interface available in your application. You can inject this interface in your services or controllers.
The ``ITurboBroadcaster`` can be used to send Turbo Streams to channels.

To create a broadcasting channel, you can use the following code in your HTML:
```html
<turbo-broadcast-channel name="channel-name" />
OR
@Html.TurboBroadcastChannel("channel-name")
```

A channel follows the path base of your app (``app.UsePathBase("/base")``), so no extra setup is needed when the app is served under a path.

### Testing and decorating the broadcaster
``ITurboBroadcaster`` only contains the operations you broadcast with, so you can implement it in your own code.
For example, a recorder that wraps the registered ``InMemoryTurboBroadcaster`` and forwards every broadcast to it:

```csharp
public sealed class RecordingBroadcaster(ITurboBroadcaster inner) : ITurboBroadcaster
{
   public List<(string Channel, ITurboAction Action)> Broadcasts { get; } = [];

   public Task BroadcastAsync(string channel, ITurboAction turboAction, CancellationToken ct = default)
   {
      Broadcasts.Add((channel, turboAction));
      return inner.BroadcastAsync(channel, turboAction, ct);
   }
}
```

Register it after calling ``AddTurboStreamsBroadcasting()``. The last ``ITurboBroadcaster`` registration wins:

```csharp
builder.Services.AddTurboStreamsBroadcasting();
builder.Services.AddSingleton<ITurboBroadcaster>(sp => new RecordingBroadcaster(sp.GetRequiredService<InMemoryTurboBroadcaster>()));
```

Websocket connections are managed by ``InMemoryTurboBroadcaster`` regardless of the ``ITurboBroadcaster`` registration.
Browsers keep connecting to ``/turbo/ws/...``, and a broadcast sent through the wrapped ``InMemoryTurboBroadcaster`` still reaches them.
A recorder that forwards nothing works the same way and needs no websocket. Mocking libraries such as NSubstitute can substitute ``ITurboBroadcaster`` too.

### Channel signatures and Data Protection
Channel names are signed with [ASP.NET Core Data Protection](https://learn.microsoft.com/aspnet/core/security/data-protection/introduction),
using your application's Data Protection key ring. The signed name is placed in the websocket URL of each broadcast channel.

- Signatures survive an application restart only when the app keeps its Data Protection keys between restarts.
  By default ASP.NET Core stores keys in the user profile folder when one is available, so many hosts already keep them.
  Hosts without a persistent user profile, such as most containers, keep keys in memory only; configure a key store there,
  for example with `PersistKeysToFileSystem`. When keys are lost on restart, pages rendered before the restart can no longer connect.
- When running more than one instance, all instances need a shared key ring and the same application name:

```csharp
builder.Services.AddDataProtection()
   .PersistKeysToFileSystem(new DirectoryInfo("/shared/keys"))
   .SetApplicationName("my-app");
```

To use a different signer, register your own `IChannelEncryption` after calling `AddTurboStreamsBroadcasting()`.
For example, `RsaChannelEncryption` restores the previous in-memory behaviour, where signatures are lost on every restart:

```csharp
builder.Services.AddTurboStreamsBroadcasting();
builder.Services.AddSingleton<IChannelEncryption, RsaChannelEncryption>();
```

# Contact

For issues with the package, please create a new issue on GitHub. Pull requests are also welcome.

For anything else, please contact me at [michiel@mvdm.io](mailto:michiel@mvdm.io).
