using System.Diagnostics;
using FoodInspectionTracker.MVC.Models;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FoodInspectionTracker.MVC.Controllers;

public class ErrorController : Controller {
    private readonly ILogger<ErrorController> _logger;

    public ErrorController(ILogger<ErrorController> logger)
    {
        _logger = logger;
    }

    [Route("Error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        // Weird shit to get the trace/message because otherwise it doesnt always work idk why
        IExceptionHandlerFeature? feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (feature == null) {
            feature = HttpContext.Features.Get<IExceptionHandlerFeature>();
        }

        _logger.LogInformation("ErrorController reached. Feature found: {FeatureFound}", feature != null);
        
        var model = new ErrorViewModel 
        { 
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            ExceptionMessage = feature?.Error?.Message ?? "No message captured.",
            StackTrace = feature?.Error?.StackTrace
        };

        return View(model);
    }
}