using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Capstone.Api;
public static class ApiKey
{
    public static async ValueTask<object?> Require(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var config = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        string? configured = config["Capstone:ApiKey"];
        string? presented = context.HttpContext.Request.Headers["X-Api-Key"].FirstOrDefault();

        if (string.IsNullOrEmpty(configured) || string.IsNullOrEmpty(presented))
        {
            return TypedResults.Unauthorized();
        }

        byte[] expectedBytes = Encoding.UTF8.GetBytes(configured);
        byte[] actualBytes = Encoding.UTF8.GetBytes(presented);

        if (!CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
        {
            return TypedResults.Unauthorized();
        }

        return await next(context);
    }
}
