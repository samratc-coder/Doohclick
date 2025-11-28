using DoohClick.Jobs;
using Microsoft.AspNetCore.Mvc;

namespace DoohClick.Controllers;

[Route("api/[controller]")]
[ApiController]
public class PopSummaryController() : ControllerBase
{

    [HttpPost]
    public IActionResult RunMigration()
    {
        try
        {
            PopSummaryJobModule.ConfigureJobs();
            return Ok(new { Success = true, Message = "Migration job scheduled." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Success = false, Message = "Migration failed.", Details = ex.Message });
        }
    }
}

