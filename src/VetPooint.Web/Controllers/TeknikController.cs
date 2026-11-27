using Microsoft.AspNetCore.Mvc;

namespace VetPooint.Web.Controllers;

// Static technical documentation pages (data model, REST API, MCP) shown to the course reviewer.
[Route("Teknik")]
public sealed class TeknikController : AppController
{
    [HttpGet("")] public IActionResult Index() => View();
    [HttpGet("API")] public IActionResult Api() => View();
    [HttpGet("MCP")] public IActionResult Mcp() => View();
}
