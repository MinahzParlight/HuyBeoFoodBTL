using Microsoft.AspNetCore.Mvc;

namespace HuyBeo.Order.Web.Controllers.Mvc;

/// <summary>
/// MVC Controller trả về Razor App Shell nhẹ cho luồng Khách hàng (SUC-01).
/// Toàn bộ dữ liệu thực đơn, gửi đơn và theo dõi trạng thái được tải bất đồng bộ qua REST API & SignalR.
/// </summary>
public class CustomerController : Controller
{
    [HttpGet("/")]
    [HttpGet("/order")]
    [HttpGet("/Customer/Menu")]
    public IActionResult Menu()
    {
        return View();
    }

    [HttpGet("/order/tracking/{id:long}")]
    [HttpGet("/Customer/Tracking/{id:long}")]
    [HttpGet("/Customer/Tracking")]
    public IActionResult Tracking(long? id)
    {
        ViewData["OrderId"] = id;
        return View();
    }
}
