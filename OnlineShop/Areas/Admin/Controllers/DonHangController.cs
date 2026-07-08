using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Models;

namespace OnlineShop.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DonHangController : Controller
    {

        private readonly ShopDBContext _context;

        public DonHangController(ShopDBContext context)
        {
            _context = context;
        }

        // GET: DonHang
        public async Task<IActionResult> Index()
        {
            var shopDBContext = _context.DonHang.Include(d => d.NguoiDung).Include(d => d.TrangThai).Include(d => d.DonHang_ChiTiet)!.ThenInclude(c => c.SanPham);
            return View(await shopDBContext.ToListAsync());
        }
        [HttpPost]
        public IActionResult Index_LoadData()
        {
            // DataTables inputs
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = int.Parse(Request.Form["start"].FirstOrDefault() ?? "0");
            var length = int.Parse(Request.Form["length"].FirstOrDefault() ?? "10");

            var orderColIdx = Request.Form["order[0][column]"].FirstOrDefault();
            var sortColumn = Request.Form[$"columns[{orderColIdx}][name]"].FirstOrDefault();
            var sortDir = Request.Form["order[0][dir]"].FirstOrDefault();  
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            // Nguồn dữ liệu: chỉ chọn các trường cần thiết
            var q = _context.DonHang
                .AsNoTracking()
                .Select(d => new
                {
                    d.ID,
                    MaDonHang = d.ID,
                    MaKhachHang = d.NguoiDungID,
                    TenKhachHang = d.NguoiDung!.HoVaTen,
                    DienThoai = d.DienThoaiGiaoHang,
                    d.NgayDatHang,
                    TrangThai = d.TrangThai!.MoTa,
                    PTTTValue = (int)d.PhuongThucThanhToan,
                    TongTien = d.DonHang_ChiTiet!.Sum(ct => (decimal)ct.SoLuong * ct.DonGia),

                    ChiTiet = d.DonHang_ChiTiet!
                .Select(ct => new {
                    TenSanPham = ct.SanPham!.TenSanPham,
                    HinhAnh = ct.SanPham.HinhAnh,
                    SoLuong = ct.SoLuong,
                    DonGia = ct.DonGia,
                    ThanhTien = (decimal)ct.SoLuong * ct.DonGia
                })
                .ToList()
                });
                
            var recordsTotal = q.Count();

            // Tìm kiếm
            if (!string.IsNullOrWhiteSpace(searchValue))
            {
                q = q.Where(x =>
                    x.ID.ToString().Contains(searchValue) ||
                    x.MaKhachHang.ToString().Contains(searchValue) ||
                    x.TenKhachHang.Contains(searchValue) ||
                    x.DienThoai.Contains(searchValue) ||
                    x.TrangThai.Contains(searchValue)
                );
            }

            var recordsFiltered = q.Count();

            // Sắp xếp (map theo "name" client gửi)
            if (!string.IsNullOrEmpty(sortColumn) && !string.IsNullOrEmpty(sortDir))
            {
                bool asc = sortDir.Equals("asc", StringComparison.OrdinalIgnoreCase);
                q = sortColumn switch
                {
                    "MaDonHang" => (asc ? q.OrderBy(x => x.ID) : q.OrderByDescending(x => x.ID)),
                    "MaKhachHang" => (asc ? q.OrderBy(x => x.MaKhachHang) : q.OrderByDescending(x => x.MaKhachHang)),
                    "TenKhachHang" => (asc ? q.OrderBy(x => x.TenKhachHang) : q.OrderByDescending(x => x.TenKhachHang)),
                    "DienThoai" => (asc ? q.OrderBy(x => x.DienThoai) : q.OrderByDescending(x => x.DienThoai)),
                    "NgayDatHang" => (asc ? q.OrderBy(x => x.NgayDatHang) : q.OrderByDescending(x => x.NgayDatHang)),
                    "PTTT" => (asc ? q.OrderBy(x => x.PTTTValue) : q.OrderByDescending(x => x.PTTTValue)),
                    "TrangThai" => (asc ? q.OrderBy(x => x.TrangThai) : q.OrderByDescending(x => x.TrangThai)),
                    "TongTien" => (asc ? q.OrderBy(x => x.TongTien) : q.OrderByDescending(x => x.TongTien)),
                    _ => q.OrderByDescending(x => x.NgayDatHang).ThenByDescending(x => x.ID)
                };
            }
            else
            {
                // Mặc định: đơn mới lên đầu
                q = q.OrderByDescending(x => x.NgayDatHang).ThenByDescending(x => x.ID);
            }

            // Trang
            var page = q.Skip(start).Take(length)
                .AsEnumerable() // format server-side
                .Select(x => new
                {
                    x.ID,
                    MaDonHang = x.MaDonHang.ToString("D8"),
                    x.MaKhachHang,
                    x.TenKhachHang,
                    x.DienThoai,
                    NgayDatHang = x.NgayDatHang.ToString("dd/MM/yyyy HH:mm"),
                    PTTT = x.PTTTValue == 2 ? "Chuyển khoản" : "COD",
                    x.TrangThai,
                    x.TongTien,
                    x.ChiTiet
                })
                .ToList();

            return Json(new
            {
                draw,
                recordsTotal,
                recordsFiltered,
                data = page
            }, new System.Text.Json.JsonSerializerOptions
            {
                PropertyNamingPolicy = null
            });
        }

        // GET: DonHang/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var donHang = await _context.DonHang
                .Include(d => d.NguoiDung)
                .Include(d => d.TrangThai)
                .Include(d => d.DonHang_ChiTiet)!.ThenInclude(c => c.SanPham)
                .FirstOrDefaultAsync(m => m.ID == id);
            if (donHang == null)
            {
                return NotFound();
            }

            return View(donHang);
        }
        // GET: DonHang/Create
        public IActionResult Create()
        {
            ViewData["NguoiDungID"] = new SelectList(_context.NguoiDung, "ID", "HoVaTen");
            ViewData["TrangThaiID"] = new SelectList(_context.TrangThai, "ID", "MoTa");
            return View();
        }

        // POST: DonHang/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ID,NguoiDungID,TrangThaiID,DienThoaiGiaoHang,DiaChiGiaoHang,NgayDatHang")] DonHang donHang)
        {
            if (ModelState.IsValid)
            {
                _context.Add(donHang);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["NguoiDungID"] = new SelectList(_context.NguoiDung, "ID", "HoVaTen", donHang.NguoiDungID);
            ViewData["TrangThaiID"] = new SelectList(_context.TrangThai, "ID", "MoTa", donHang.TrangThaiID);
            return View(donHang);
        }
        static string GetDisplayName(Enum e)
        {
            var mem = e.GetType().GetMember(e.ToString()).First();
            var disp = mem.GetCustomAttribute<DisplayAttribute>();
            return disp?.Name ?? e.ToString();
        }
        // GET: DonHang/Edit/5
        private static List<SelectListItem> BuildPtttList(PhuongThucThanhToan? selected = null)
        {
            var list = Enum.GetValues(typeof(PhuongThucThanhToan))
                .Cast<PhuongThucThanhToan>()
                .Select(v => new SelectListItem
                {
                    Value = ((int)v).ToString(),
                    Text = GetDisplayName(v),
                    Selected = (selected.HasValue && selected.Value == v)
                })
                .ToList();

            return list;
        }
        public async Task<IActionResult> Edit(int id)
        {
            var dh = await _context.DonHang
                .Include(x => x.NguoiDung)
                .Include(x => x.TrangThai)
                .FirstOrDefaultAsync(x => x.ID == id);

            if (dh == null) return NotFound();

            ViewData["NguoiDungID"] = new SelectList(_context.NguoiDung, "ID", "HoVaTen", dh.NguoiDungID);
            ViewData["TrangThaiID"] = new SelectList(_context.TrangThai, "ID", "MoTa", dh.TrangThaiID);
            ViewBag.PhuongThucThanhToan = BuildPtttList(dh.PhuongThucThanhToan);

            return View(dh);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,

            DonHang input)
        {
            if (id != input.ID) return NotFound();

            var dh = await _context.DonHang.FirstOrDefaultAsync(x => x.ID == id);
            if (dh == null) return NotFound();

            if (!ModelState.IsValid)
            {
                ViewData["NguoiDungID"] = new SelectList(_context.NguoiDung, "ID", "HoVaTen", input.NguoiDungID);
                ViewData["TrangThaiID"] = new SelectList(_context.TrangThai, "ID", "MoTa", input.TrangThaiID);
                ViewBag.PhuongThucThanhToan = BuildPtttList(input.PhuongThucThanhToan);
                return View(input);
            }

            // Gán field cho phép sửa (trong đó có PTTT)
            dh.NguoiDungID = input.NguoiDungID;
            dh.TrangThaiID = input.TrangThaiID;
            dh.DienThoaiGiaoHang = input.DienThoaiGiaoHang?.Trim()!;
            dh.DiaChiGiaoHang = input.DiaChiGiaoHang?.Trim()!;
            dh.NgayDatHang = input.NgayDatHang;
            dh.PhuongThucThanhToan = input.PhuongThucThanhToan;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: DonHang/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var donHang = await _context.DonHang
                .Include(d => d.NguoiDung)
                .FirstOrDefaultAsync(m => m.ID == id);
            if (donHang == null)
            {
                return NotFound();
            }

            return View(donHang);
        }

        // POST: DonHang/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var donHang = await _context.DonHang.FindAsync(id);
            if (donHang != null)
            {
                _context.DonHang.Remove(donHang);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool DonHangExists(int id)
        {
            return _context.DonHang.Any(e => e.ID == id);
        }
    }
}
