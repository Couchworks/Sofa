using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Sofa.Code.Diagnostics;

namespace Sofa.Code;

public static class CodeProgram
{
    public static void Map(IEndpointRouteBuilder app, IHostEnvironment environment)
    {
        if (environment.IsDevelopment())
        {
            app.MapDiagnostics();
        }
    }
}
