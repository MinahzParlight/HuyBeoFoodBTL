using System.Diagnostics;
using HuyBeo.Order.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace HuyBeo.Order.Web.Controllers;

public class HomeController : Controller
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
