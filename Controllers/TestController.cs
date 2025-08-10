using Microsoft.AspNetCore.Mvc;

namespace LeaveRequestPortal.Controllers
{
    public class TestController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
