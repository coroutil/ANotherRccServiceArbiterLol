using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace Arbiter.Controllers;

[ApiController]
[Route("[controller]")]
public class RenewLeaseController : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> PostAsync([FromBody] RenewLeaseRequest request)
    {
        try
        {
            bool success = await RenewLease(request.gameId, request.expirationInSeconds);

            if (!success)
                return Error.Create(500, "InternalServerError");

            return Ok();
        }
        catch (Exception ex)
        {
            Logger.Error($"RenewLeaseController: {ex}");
            return Error.Create(500, "InternalServerError");
        }
    }

    private static async Task<bool> RenewLease(string gameId, int expirationInSeconds)
    {
        /* validation check start */
        if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
            return Error.Create(401, "Unauthorized");

        var AccessKey = Configuration.GetStringFlag("DFStringAccessKey");
        var token = authHeader.ToString();

        if (!token.StartsWith("Bearer ") || token.Substring("Bearer ".Length).Trim() != AccessKey)
        {
            return Error.Create(401, "Unauthorized");
        }
        /* validation check end */
    
        using var client = new HttpClient();

        try
        {
            ServicePointManager.Expect100Continue = false;
            ServicePointManager.UseNagleAlgorithm = false;

            var job = GameMonitorService.Get(gameId);

            if (job == null)
                throw new Exception($"{gameId} wasn't found in GMS");

            var response = await SOAP.Send(
                port: job.SOAP,
                script: string.Empty,
                action: "RenewLease",
                jobId: gameId,
                expirationInSeconds: expirationInSeconds
            );

            return true;
        }
        catch (Exception ex)
        {
            throw new Exception($"An unexpected error occurred:\n{ex}");
        }
    }
}

public class RenewLeaseRequest
{
    public string gameId { get; set; } = null!;
    public int expirationInSeconds { get; set; }
}
