using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Models;
using OnlineShop.Process;

namespace OnlineShop.Controllers
{
    public class GioHangController : Controller
    {
        private readonly ShopDBContext _context;

        public GioHangController(ShopDBContext context)
        {
            _context = context;
        }

        // GET: Index
        public IActionResult Index()
        {
            GioHangLogic gioHangLogic = new GioHangLogic(_context);
            var gioHang = gioHangLogic.LayGioHang(); if (gioHang.Count == 0)
                return View("GioHangRong");
            else
            {
                decimal tongTien = gioHangLogic.LayTongTienSanPham();
                TempData["TongTien"] = tongTien;
                return View(gioHang);
            }
        }
        // GET: Them
        public IActionResult Them(int id, int soLuong = 1)
        {
            var sp = _context.SanPham
                .AsNoTracking()
                .FirstOrDefault(x => x.ID == id);
            if (sp == null) return NotFound();

            // Hết hàng -> không cho thêm
            if (sp.SoLuong == 0)
            {
                TempData["ThongBaoLoi"] = "Sản phẩm đã hết hàng.";
                return RedirectToAction("Index", "SanPham");
            }

            var gio = new GioHangLogic(_context);
            var hienCo = gio.LayGioHang()
                            .FirstOrDefault(x => x.SanPhamID == id)?.SoLuongTrongGio ?? 0;
            if (hienCo + soLuong > sp.SoLuong)
            {
                TempData["ThongBaoLoi"] = $"Chỉ còn {sp.SoLuong} sản phẩm trong kho.";
                return RedirectToAction("Index", "GioHang");
            }

            gio.Them(id, soLuong);
            return RedirectToAction("Index", "GioHang");
        }

        // GET: Giam
        public IActionResult Giam(string? id)
        {
            if (id == null || _context.GioHang == null)
            {
                return NotFound();
            }
            GioHangLogic gioHangLogic = new GioHangLogic(_context);
            gioHangLogic.CapNhatSoLuong(id, true);
            return RedirectToAction("Index", "GioHang", new { Area = "" });
        }
        // GET: Tang
        public IActionResult Tang(string? id)
        {
            if (id == null || _context.GioHang == null)
            {
                return NotFound();
            }
            GioHangLogic gioHangLogic = new GioHangLogic(_context);
            gioHangLogic.CapNhatSoLuong(id, false);
            return RedirectToAction("Index", "GioHang", new { Area = "" });
        }// GET: Xoa
        public IActionResult Xoa(string? id)
        {
            if (id == null || _context.GioHang == null)
            {
                return NotFound();
            }
            GioHangLogic gioHangLogic = new GioHangLogic(_context);
            gioHangLogic.XoaSanPham(id);
            return RedirectToAction("Index", "GioHang", new { Area = "" });
        }
        // POST: CapNhat
        [HttpPost]
        public IActionResult CapNhat(IDictionary<string, string> SoLuongTrongGio)
        {
            foreach (KeyValuePair<string, string> entry in SoLuongTrongGio)
            {
                GioHangLogic gioHangLogic = new GioHangLogic(_context);
                gioHangLogic.CapNhatSoLuong(entry.Key, Convert.ToInt32(entry.Value));
            }
            return RedirectToAction("Index", "GioHang", new { Area = "" });
        }
    }
}
