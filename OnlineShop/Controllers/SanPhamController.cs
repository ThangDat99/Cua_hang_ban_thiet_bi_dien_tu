using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Models;
using static OnlineShop.Models.SanPham;

namespace OnlineShop.Controllers
{
    public class SanPhamController : Controller
    {
        private readonly ShopDBContext _context;
        public SanPhamController(ShopDBContext context)
        {
            _context = context;
        }
        // GET: Index
        public IActionResult Index(int? trang)
        {
            var danhSach = LayDanhSachSanPham(trang ?? 1);
            if (danhSach.SanPham.Count == 0)
                return NotFound();
            else
                return View(danhSach);
        }
        private PhanTrangSanPham LayDanhSachSanPham(int trangHienTai)
        {
            int maxRows = 20;
            PhanTrangSanPham phanTrang = new PhanTrangSanPham();
            phanTrang.SanPham = _context.SanPham
            .AsNoTracking()
            .Include(s => s.HangSanXuat)
            .Include(s => s.LoaiSanPham)
            .OrderBy(r => r.LoaiSanPhamID)
            .Skip((trangHienTai - 1) * maxRows)
            .Take(maxRows).ToList();
            decimal tongSoTrang = Convert.ToDecimal(_context.SanPham.Count()) / Convert.ToDecimal(maxRows);
            phanTrang.TongSoTrang = (int)Math.Ceiling(tongSoTrang);
            phanTrang.TrangHienTai = trangHienTai;
            return phanTrang;
        }
        // GET: PhanLoai
        public IActionResult PhanLoai(int? trang, string tenLoai)
        {
            var danhSachPhanLoai = LayDanhSachSanPhamTheoPhanLoai(trang ?? 1, tenLoai);
            if (danhSachPhanLoai.SanPham.Count == 0)
                return NotFound();
            else
                return View(danhSachPhanLoai);
        }
        private PhanTrangSanPham LayDanhSachSanPhamTheoPhanLoai(int trangHienTai, string tenLoai)
        {
            int maxRows = 20;
            var sanPhamPhanLoai = _context.SanPham
            .AsNoTracking()
            .Include(s => s.HangSanXuat)
            .Include(s => s.LoaiSanPham)
            .Where(r => r.LoaiSanPham!.TenLoaiKhongDau == tenLoai);
            PhanTrangSanPham phanTrang = new PhanTrangSanPham();
            phanTrang.SanPham = sanPhamPhanLoai.OrderBy(r => r.LoaiSanPhamID)
            .Skip((trangHienTai - 1) * maxRows)
            .Take(maxRows).ToList();
            decimal tongSoTrang = Convert.ToDecimal(sanPhamPhanLoai.Count()) / Convert.ToDecimal(maxRows);
            phanTrang.TongSoTrang = (int)Math.Ceiling(tongSoTrang);
            phanTrang.TrangHienTai = trangHienTai;
            return phanTrang;
        }

        public IActionResult Detail(string tenSanPham)
        {
            var sanPham = _context.SanPham
            .Include(s => s.HangSanXuat)
            .Include(s => s.LoaiSanPham)
            .Where(r => r.TenSanPhamKhongDau == tenSanPham).SingleOrDefault();
            if (sanPham == null)
                return NotFound();
            else
                return View(sanPham);
        }
        [HttpGet]
        public async Task<IActionResult> Tim(string? q, int page = 1, int pageSize = 12)
        {
            q = (q ?? "").Trim();

            var baseQuery = _context.SanPham
                .AsNoTracking()
                .Include(x => x.LoaiSanPham)
                .Include(x => x.HangSanXuat)
                .Where(x => string.IsNullOrEmpty(q)
                    || x.TenSanPham.Contains(q)
                    || x.HangSanXuat!.TenHangSanXuat.Contains(q)
                    || x.LoaiSanPham!.TenLoai.Contains(q));

            var total = await baseQuery.CountAsync();

            var items = await baseQuery
                .OrderByDescending(x => x.ID)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.TuKhoa = q;
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.Total = total;

            return View(items);
        }

        [HttpGet]
        public async Task<IActionResult> Suggest(string? term)
        {
            term = (term ?? "").Trim();
            if (term.Length < 2) return Json(Array.Empty<object>());

            var data = await _context.SanPham.AsNoTracking()
                .Where(x => x.TenSanPham.Contains(term))
                .OrderBy(x => x.TenSanPham)
                .Take(8)
                .Select(x => new
                {
                    id = x.ID,
                    text = x.TenSanPham,
                    image = x.HinhAnh,
                    price = x.DonGia
                })
                .ToListAsync();

            return Json(data);
        }
    }
}
