using System.Diagnostics;
using CommunityLibraryDesk.MVC.Models;
using FoodInspectionTracker.MVC.Models;
using Microsoft.AspNetCore.Mvc;

namespace FoodInspectionTracker.MVC.Controllers;

public class ErrorController : Controller {
    [Route("Error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}