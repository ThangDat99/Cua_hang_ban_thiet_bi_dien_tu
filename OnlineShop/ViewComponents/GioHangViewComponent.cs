using Microsoft.AspNetCore.Mvc;
using OnlineShop.Models;
using OnlineShop.Process;

namespace OnlineShop.ViewComponents
{
    public class GioHangViewComponent : ViewComponent
    {
        private readonly ShopDBContext _context;
        public GioHangViewComponent(ShopDBContext context)
        {
            _context = context;
        }
        public async Task<IViewComponentResult> InvokeAsync()
        {
            GioHangLogic gioHangLogic = new GioHangLogic(_context);
            decimal tongTien = gioHangLogic.LayTongTienSanPham();
            decimal tongSoLuong = gioHangLogic.LayTongSoLuong();
            TempData["TopMenu_TongTien"] = tongTien;
            TempData["TopMenu_TongSoLuong"] = tongSoLuong;
            return View("Default");
        }
    }
}
