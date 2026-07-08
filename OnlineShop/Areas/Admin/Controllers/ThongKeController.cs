using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Models;
using static OnlineShop.Models.DonHang;

namespace OnlineShop.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles ="Admin")]
    public class ThongKeController : Controller
    {
        private readonly ShopDBContext _context;
        public ThongKeController(ShopDBContext context) => _context = context;

        private const int TRANG_THAI_DA_GIAO = 8;

        [HttpGet]
        public async Task<IActionResult> DoanhThu(DateTime? tuNgay, DateTime? denNgay, string mode = "day", int? loaiId = null)
        {
            var to = denNgay?.Date.AddDays(1).AddTicks(-1) ?? DateTime.Today.AddDays(1).AddTicks(-1);
            var from = tuNgay?.Date ?? DateTime.Today.AddDays(-29);

            // Load danh mục cho dropdown
            var loaiList = await _context.LoaiSanPham
                .OrderBy(x => x.TenLoai)
                .Select(x => new SelectListItem { Value = x.ID.ToString(), Text = x.TenLoai })
                .ToListAsync();

            // Lấy đơn đã giao trong khoảng, kèm chi tiết + sản phẩm + loại
            var don = await _context.DonHang
                .Where(d => d.NgayDatHang >= from && d.NgayDatHang <= to)
                .Where(d => d.TrangThaiID == TRANG_THAI_DA_GIAO)
                .Include(d => d.DonHang_ChiTiet)!.ThenInclude(ct => ct.SanPham)!.ThenInclude(sp => sp!.LoaiSanPham)
                .AsNoTracking()
                .ToListAsync();

            // Trải phẳng về dòng chi tiết để lọc chính xác theo loại
            var lines = don.SelectMany(d => d.DonHang_ChiTiet!.Select(ct => new
            {
                d.ID,
                d.NgayDatHang,
                LoaiId = ct.SanPham?.LoaiSanPhamID,
                SoLuong = ct.SoLuong,
                DonGia = ct.DonGia
            }));

            if (loaiId.HasValue)
                lines = lines.Where(x => x.LoaiId == loaiId.Value);

            // Tổng doanh thu & số đơn (distinct theo đơn)
            var tongDoanhThu = lines.Sum(x => (decimal)x.SoLuong * x.DonGia);
            var tongSoDon = lines.Select(x => x.ID).Distinct().Count();

            // Gộp theo ngày/tháng dựa trên dòng đã lọc
            List<DoanhThuPoint> chuoi;
            if (mode == "month")
            {
                chuoi = lines
                    .GroupBy(x => new { x.NgayDatHang.Year, x.NgayDatHang.Month })
                    .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                    .Select(g => new DoanhThuPoint
                    {
                        Nhan = $"{g.Key.Year}-{g.Key.Month:00}",
                        DoanhThu = g.Sum(z => (decimal)z.SoLuong * z.DonGia),
                        SoDon = g.Select(z => z.ID).Distinct().Count()
                    })
                    .ToList();
            }
            else
            {
                chuoi = lines
                    .GroupBy(x => x.NgayDatHang.Date)
                    .OrderBy(g => g.Key)
                    .Select(g => new DoanhThuPoint
                    {
                        Nhan = g.Key.ToString("yyyy-MM-dd"),
                        DoanhThu = g.Sum(z => (decimal)z.SoLuong * z.DonGia),
                        SoDon = g.Select(z => z.ID).Distinct().Count()
                    })
                    .ToList();
            }

            var vm = new ThongKeDoanhThuVM
            {
                TuNgay = from,
                DenNgay = to,
                CheDoGop = mode,
                SelectedLoaiId = loaiId,
                LoaiOptions = new List<SelectListItem> {
                    new SelectListItem { Value = "", Text = "— Tất cả loại —", Selected = !loaiId.HasValue }
                }.Concat(loaiList.Select(x => {
                    x.Selected = loaiId.HasValue && x.Value == loaiId.Value.ToString();
                    return x;
                })).ToList(),
                TongSoDon = tongSoDon,
                TongDoanhThu = tongDoanhThu,
                DoanhThuTB_MoiDon = tongSoDon == 0 ? 0 : tongDoanhThu / tongSoDon,
                Chuoi = chuoi
            };

            return View(vm);
        }

        // (Optional) API data cũng hỗ trợ loaiId nếu bạn dùng ajax
        [HttpGet]
        public async Task<IActionResult> DoanhThuData(DateTime? tuNgay, DateTime? denNgay, string mode = "day", int? loaiId = null)
        {
            var to = denNgay?.Date.AddDays(1).AddTicks(-1) ?? DateTime.Today.AddDays(1).AddTicks(-1);
            var from = tuNgay?.Date ?? DateTime.Today.AddDays(-29);

            var don = await _context.DonHang
                .Where(d => d.NgayDatHang >= from && d.NgayDatHang <= to)
                .Where(d => d.TrangThaiID == TRANG_THAI_DA_GIAO)
                .Include(d => d.DonHang_ChiTiet)!.ThenInclude(ct => ct.SanPham)
                .AsNoTracking()
                .ToListAsync();

            var lines = don.SelectMany(d => d.DonHang_ChiTiet!.Select(ct => new
            {
                d.ID,
                d.NgayDatHang,
                LoaiId = ct.SanPham?.LoaiSanPhamID,
                ct.SoLuong,
                ct.DonGia
            }));

            if (loaiId.HasValue) lines = lines.Where(x => x.LoaiId == loaiId.Value);

            var data = (mode == "month")
                ? lines.GroupBy(x => new { x.NgayDatHang.Year, x.NgayDatHang.Month })
                       .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                       .Select(g => new {
                           label = $"{g.Key.Year}-{g.Key.Month:00}",
                           revenue = g.Sum(z => (decimal)z.SoLuong * z.DonGia),
                           orders = g.Select(z => z.ID).Distinct().Count()
                       }).ToList()
                : lines.GroupBy(x => x.NgayDatHang.Date)
                       .OrderBy(g => g.Key)
                       .Select(g => new {
                           label = g.Key.ToString("yyyy-MM-dd"),
                           revenue = g.Sum(z => (decimal)z.SoLuong * z.DonGia),
                           orders = g.Select(z => z.ID).Distinct().Count()
                       }).ToList();

            return Json(data);
        }
    }
}
