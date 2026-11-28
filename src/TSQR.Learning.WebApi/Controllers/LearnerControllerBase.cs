using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TSQR.Learning.WebApi.Controllers.Dtos;

namespace TSQR.Learning.WebApi.Controllers;

/// <summary>
/// Supplies the tenant and the learner from the authenticated token. The
/// authorization policy guarantees both claims are valid before an action runs.
/// </summary>
public abstract class LearnerControllerBase : ControllerBase
{
    protected int CommunityId
    {
        get
        {
            var value = User.FindFirst("community_id")?.Value
                ?? User.FindFirst("communityId")?.Value;

            return int.Parse(value!, CultureInfo.InvariantCulture);
        }
    }

    protected Guid LearnerSub
    {
        get
        {
            var value = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return Guid.Parse(value!);
        }
    }

    protected IActionResult Failure(Error error)
    {
        var body = new ErrorResponse(error.Code, error.Message);
        return error is NotFoundError ? NotFound(body) : BadRequest(body);
    }
}
