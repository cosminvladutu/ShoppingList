var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddDotnetProject("api", "../ShoppingList.Api/ShoppingList.Api.csproj")
    .WithExternalHttpEndpoints();

builder.AddDotnetProject("web", "../ShoppingList.Web/ShoppingList.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
