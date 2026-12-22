using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AkilliYemekTarifOneriSistemi.Controllers.Api
{
    [ApiController]
    [IgnoreAntiforgeryToken]
    [Authorize(AuthenticationSchemes = BearerOnly)]
    public abstract class ApiBase : ControllerBase
    {
        public const string BearerOnly = "Identity.Bearer";
        protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    }
}
