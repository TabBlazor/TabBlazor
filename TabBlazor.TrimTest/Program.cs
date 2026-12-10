using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TabBlazor;
using TabBlazor.TrimTest;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.Services.AddTabBlazor(options => options.FlagSources.Add(typeof(TrimTestFlags)));
await builder.Build().RunAsync();
