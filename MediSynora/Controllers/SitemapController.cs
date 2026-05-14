using Microsoft.AspNetCore.Mvc;

namespace MediSynora.Controllers;

public class SitemapController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}