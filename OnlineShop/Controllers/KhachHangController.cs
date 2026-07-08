using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Net;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using OnlineShop.Models;
using OnlineShop.Process;
using OnlineShop.Services;
using BC = BCrypt.Net.BCrypt;

namespace OnlineShop.Controllers
{
        [Authorize(Roles = "Admin, User")]
        public class KhachHangController : Controller
        {
            private readonly ShopDBContext _context;
            private readonly IHttpContextAccessor _httpContextAccessor;
            private readonly IMail _mail;
            private readonly VietQRService _vietQr;
        public KhachHangController(ShopDBContext context, IHttpContextAccessor httpContextAccessor, IMail mail, VietQRService vietQR)
            {
                _context = context;
                _httpContextAccessor = httpContextAccessor;
                _mail = mail;
                _vietQr = vietQR;
        }
        private int GetCurrentUserId()
        {
            var idStr = User.FindFirstValue("ID");
            if (string.IsNullOrEmpty(idStr)) throw new UnauthorizedAccessException();
            return int.Parse(idStr);
        }
        // GET: DatHang
        [HttpGet]
        public async Task<IActionResult> DatHang()
        {
            var userIdStr = User.FindFirst("ID")?.Value;
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Login", "Home");
            int userId = int.Parse(userIdStr);

            var gioHangLogic = new GioHangLogic(_context);
            var gioHang = gioHangLogic.LayGioHang();
            if (gioHang == null || gioHang.Count == 0)
                return RedirectToAction("Index", "GioHang");

            // Tổng tiền
            TempData["TongTienGET"] = gioHangLogic.LayTongTienSanPham()+50000;
            TempData["TongTien"] = gioHangLogic.LayTongTienSanPham();

            // Lấy địa chỉ mặc định (nếu có), fallback NguoiDung
            var dc = await _context.NguoiDung_DiaChi
                .Where(x => x.NguoiDungID == userId)
                .OrderByDescending(x => x.MacDinh)
                .ThenByDescending(x => x.ID)
                .FirstOrDefaultAsync();

            string dienThoai = "";
            string diaChi = "";

            if (dc != null)
            {
                dienThoai = dc.DienThoai ?? "";
                diaChi = string.Join(", ",
                    new[] { dc.DiaChiChiTiet, dc.Phuong, dc.Quan, dc.Tinh }
                    .Where(s => !string.IsNullOrWhiteSpace(s)));
            }
            else
            {
                var nd = await _context.NguoiDung.FindAsync(userId);
                dienThoai = nd?.DienThoai ?? "";
                diaChi = nd?.DiaChi ?? "";
            }

            ViewBag.DienThoaiGiaoHang = dienThoai;
            ViewBag.DiaChiGiaoHang = diaChi;

            return View(gioHang);
        }
        // POST: DatHang
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DatHang(DonHang donHang, string phuongThuc = "cod", bool PayNow = false)
        {
            var userIdStr = User.FindFirst("ID")?.Value;
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Login", "Home");
            int userId = int.Parse(userIdStr);

            var gioHangLogic = new GioHangLogic(_context);
            var gioHang = gioHangLogic.LayGioHang();
            if (gioHang == null || gioHang.Count == 0)
            {
                TempData["ThongBaoLoi"] = "Giỏ hàng trống.";
                return RedirectToAction("Index", "GioHang");
            }

            if (string.IsNullOrWhiteSpace(donHang.DienThoaiGiaoHang) ||
                string.IsNullOrWhiteSpace(donHang.DiaChiGiaoHang))
            {
                TempData["TongTien"] = gioHangLogic.LayTongTienSanPham() + 50000;
                TempData["ThongBaoLoi"] = "Thông tin giao hàng không được bỏ trống.";
                return View(gioHang);
            }
            var dh = new DonHang
            {
                NguoiDungID = userId,
                TrangThaiID = 1,
                DienThoaiGiaoHang = donHang.DienThoaiGiaoHang,
                DiaChiGiaoHang = donHang.DiaChiGiaoHang,
                NgayDatHang = DateTime.Now,
                PhuongThucThanhToan = (phuongThuc == "bank")
                    ? PhuongThucThanhToan.ChuyenKhoan
                    : PhuongThucThanhToan.COD
            };

            await using var tx = await _context.Database.BeginTransactionAsync();

            try
            {
                _context.DonHang.Add(dh);
                await _context.SaveChangesAsync();

                foreach (var item in gioHang)
                {
                    // Lấy sản phẩm từ DB để kiểm tra tồn kho thực tế
                    var sp = await _context.SanPham.FirstOrDefaultAsync(x => x.ID == item.SanPhamID);
                    if (sp == null)
                    {
                        TempData["ThongBaoLoi"] = $"Không tìm thấy sản phẩm ID {item.SanPhamID}.";
                        await tx.RollbackAsync();
                        return RedirectToAction("Index", "GioHang");
                    }

                    if (sp.SoLuong < item.SoLuongTrongGio)
                    {
                        TempData["ThongBaoLoi"] = $"Sản phẩm “{sp.TenSanPham}” không đủ số lượng (còn {sp.SoLuong}).";
                        await tx.RollbackAsync();
                        return RedirectToAction("Index", "GioHang");
                    }

                    sp.SoLuong -= item.SoLuongTrongGio;
                    if (sp.SoLuong <= 0)
                    {
                        sp.SoLuong = 0;
                    }

                    // Thêm chi tiết đơn
                    var ct = new DonHang_ChiTiet
                    {
                        DonHangID = dh.ID,
                        SanPhamID = item.SanPhamID,
                        SoLuong = Convert.ToInt16(item.SoLuongTrongGio),
                        DonGia = sp.DonGia
                    };
                    _context.DonHang_ChiTiet.Add(ct);
                }

                await _context.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            HttpContext.Session.SetInt32("PAY_DH_ID", dh.ID);
            HttpContext.Session.SetInt32("CHECK_DH_ID", dh.ID);

            if (phuongThuc == "bank" && PayNow)
                return RedirectToAction("ChuyenKhoan");

            return RedirectToAction("DatHangThanhCong");
        }


        // GET: DatHangThanhCong
        public async Task<IActionResult> DatHangThanhCong()
        {
            int? id = HttpContext.Session.GetInt32("PAY_DH_ID");
            var userIdStr = User.FindFirst("ID")?.Value;
            if (string.IsNullOrEmpty(userIdStr))
                return RedirectToAction("Login", "Home");
            int userId = int.Parse(userIdStr);

            // Nạp đơn hàng + chi tiết
            var donHang = await _context.DonHang
                .Include(d => d.NguoiDung)
                .Include(d => d.DonHang_ChiTiet)!.ThenInclude(ct => ct.SanPham)
                .FirstOrDefaultAsync(d => d.ID == id && d.NguoiDungID == userId);

            if (donHang == null)
                return NotFound();

            var sentKey = $"MailSent_{id}";
            if (!(TempData[sentKey] is string))
            {
                try
                {
                    var mailInfo = new MailInfo { Subject = "Đặt hàng thành công tại OnlineShop.com" };
                    await _mail.GoiEmailDatHangThanhCong(donHang, mailInfo);
                    TempData[sentKey] = "1";
                }
                catch
                {
                    throw new Exception();
                }
            }

            // Xóa giỏ hàng (sau khi đã gửi mail)
            var gioHangLogic = new GioHangLogic(_context);
            gioHangLogic.XoaTatCa();
            HttpContext.Session.Remove("PAY_DH_ID");
            HttpContext.Session.Remove("CHECK_DH_ID");
            return View();
        }

        // GET: Index
        public IActionResult Index(string? successMessage)
        {
            int maNguoiDung = Convert.ToInt32(_httpContextAccessor.HttpContext!.User.Claims.FirstOrDefault(c => c.Type == "ID")?.Value);
            var nguoiDung = _context.NguoiDung.Where(r => r.ID == maNguoiDung).Include(s => s.DonHang).SingleOrDefault();
            if (nguoiDung == null)
            {
                return NotFound();
            }
            int soLuongDonHang = nguoiDung.DonHang!.Count();
            TempData["SoLuongDonHang"] = soLuongDonHang;
            if (!string.IsNullOrEmpty(successMessage))
                TempData["ThongBao"] = successMessage;
            return View(new NguoiDung_ChinhSua(nguoiDung));
        }
        // POST: CapNhatHoSo
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatHoSo(int id, [Bind("ID,HoVaTen,Email,DienThoai,DiaChi,TenDangNhap,MatKhau,XacNhanMatKhau")] NguoiDung_ChinhSua nguoiDung)
        {
            if (id != nguoiDung.ID)
            {
                return NotFound();
            }
            if (ModelState.IsValid)
            {
                try
                {
                    var n = _context.NguoiDung.Find(id);
                    // Giữ nguyên mật khẩu cũ
                    if (nguoiDung.MatKhau == null)
                    {
                        n!.ID = nguoiDung.ID;
                        n.HoVaTen = nguoiDung.HoVaTen;
                        n.Email = nguoiDung.Email;
                        n.DienThoai = nguoiDung.DienThoai;
                        n.DiaChi = nguoiDung.DiaChi;
                        n.TenDangNhap = n.TenDangNhap;
                        n.XacNhanMatKhau = n.MatKhau;
                        n.Quyen = n.Quyen;
                    }
                    else // Cập nhật mật khẩu mới
                    {
                        n!.ID = nguoiDung.ID;
                        n.HoVaTen = nguoiDung.HoVaTen;
                        n.Email = nguoiDung.Email;
                        n.DienThoai = nguoiDung.DienThoai;
                        n.DiaChi = nguoiDung.DiaChi;
                        n.TenDangNhap = n.TenDangNhap;
                        n.MatKhau = BC.HashPassword(nguoiDung.MatKhau);
                        n.XacNhanMatKhau = BC.HashPassword(nguoiDung.MatKhau);
                        n.Quyen = n.Quyen;
                    }
                    _context.Update(n);
                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    throw new Exception(ex.Message.ToString());
                }
                return RedirectToAction("Index", "KhachHang", new { Area = "", successMessage = "Đã cập nhật thông tin thành công." });
            }
            return View("Index", nguoiDung);
            }
            // GET: DonHangCuaToi
            public async Task<IActionResult> DonHangCuaToi()
            {
                int maNguoiDung = Convert.ToInt32(_httpContextAccessor.HttpContext!.User.Claims.FirstOrDefault(c => c.Type == "ID")?.Value);
                var datHang = _context.DonHang.Where(r => r.NguoiDungID == maNguoiDung)
                .Include(d => d.NguoiDung)
                .Include(d => d.TrangThai)
                .Include(d => d.DonHang_ChiTiet)!
                .ThenInclude(s => s.SanPham);
                return View(await datHang.ToListAsync());
            }
        private async Task<IActionResult> ReturnDiaChiAsync(string? success = null, string? error = null)
        {
            int userId = GetCurrentUserId();
            if (!string.IsNullOrEmpty(success)) TempData["ThongBao"] = success;
            if (!string.IsNullOrEmpty(error)) TempData["ThongBaoLoi"] = error;

            var nd = await _context.NguoiDung.FindAsync(userId);
            ViewBag.NguoiDung = nd;

            var macDinhId = await _context.NguoiDung_DiaChi
                .Where(x => x.NguoiDungID == userId && x.MacDinh)
                .Select(x => (int?)x.ID)
                .FirstOrDefaultAsync() ?? 0;
            ViewBag.MacDinhId = macDinhId;

            var list = await _context.NguoiDung_DiaChi
                .Where(x => x.NguoiDungID == userId)
                .OrderByDescending(x => x.MacDinh)
                .ThenByDescending(x => x.ID)
                .ToListAsync();

            return View("DiaChi", list);
        }

        // GET: /KhachHang/DiaChi
        public async Task<IActionResult> DiaChi(string? successMessage = null)
        {
            return await ReturnDiaChiAsync(success: successMessage);
        }

        // POST: /KhachHang/CreateDiaChi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDiaChi(NguoiDung_DiaChi model)
        {
            int userId = GetCurrentUserId();

            if (!ModelState.IsValid)
                return await ReturnDiaChiAsync(error: "Vui lòng điền đủ thông tin hợp lệ.");

            model.NguoiDungID = userId;

            if (model.MacDinh)
            {
                var others = await _context.NguoiDung_DiaChi
                    .Where(x => x.NguoiDungID == userId && x.MacDinh)
                    .ToListAsync();
                foreach (var o in others) o.MacDinh = false;
            }

            _context.NguoiDung_DiaChi.Add(model);
            await _context.SaveChangesAsync();

            // PRG: chuyển về GET DiaChi để tránh reload-form
            return RedirectToAction(nameof(DiaChi), new { successMessage = "Đã thêm địa chỉ." });
        }

        // POST: /KhachHang/EditDiaChi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditDiaChi(int id, NguoiDung_DiaChi model)
        {
            int userId = GetCurrentUserId();

            if (!ModelState.IsValid)
                return await ReturnDiaChiAsync(error: "Thông tin chưa hợp lệ.");

            var dc = await _context.NguoiDung_DiaChi
                .FirstOrDefaultAsync(x => x.ID == id && x.NguoiDungID == userId);
            if (dc == null) return NotFound();

            dc.HoTen = model.HoTen?.Trim() ?? "";
            dc.DienThoai = model.DienThoai?.Trim() ?? "";
            dc.DiaChiChiTiet = model.DiaChiChiTiet?.Trim() ?? "";
            dc.Tinh = model.Tinh?.Trim();
            dc.Quan = model.Quan?.Trim();
            dc.Phuong = model.Phuong?.Trim();

            if (model.MacDinh && !dc.MacDinh)
            {
                var others = await _context.NguoiDung_DiaChi
                    .Where(x => x.NguoiDungID == userId && x.MacDinh)
                    .ToListAsync();
                foreach (var o in others) o.MacDinh = false;
                dc.MacDinh = true;
            }
            else if (!model.MacDinh && dc.MacDinh)
            {
                // Không cho bỏ chọn nếu đang là mặc định (phải chuyển cho địa chỉ khác)
                return await ReturnDiaChiAsync(error: "Phải có ít nhất một địa chỉ mặc định.");
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(DiaChi), new { successMessage = "Đã cập nhật địa chỉ." });
        }

        // POST: /KhachHang/SetDefaultDiaChi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefaultDiaChi(int id)
        {
            int userId = GetCurrentUserId();

            var target = await _context.NguoiDung_DiaChi
                .FirstOrDefaultAsync(x => x.ID == id && x.NguoiDungID == userId);
            if (target == null) return NotFound();

            var currentDefaults = await _context.NguoiDung_DiaChi
                .Where(x => x.NguoiDungID == userId && x.MacDinh)
                .ToListAsync();
            foreach (var o in currentDefaults) o.MacDinh = false;

            target.MacDinh = true;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(DiaChi), new { successMessage = "Đã đặt làm địa chỉ mặc định." });
        }

        // POST: /KhachHang/DeleteDiaChi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDiaChi(int id)
        {
            int userId = GetCurrentUserId();

            var dc = await _context.NguoiDung_DiaChi
                .FirstOrDefaultAsync(x => x.ID == id && x.NguoiDungID == userId);
            if (dc == null) return NotFound();

            var count = await _context.NguoiDung_DiaChi.CountAsync(x => x.NguoiDungID == userId);
            if (count <= 1)
                return await ReturnDiaChiAsync(error: "Không thể xóa địa chỉ duy nhất.");

            bool wasDefault = dc.MacDinh;

            _context.NguoiDung_DiaChi.Remove(dc);
            await _context.SaveChangesAsync();

            if (wasDefault)
            {
                var newest = await _context.NguoiDung_DiaChi
                    .Where(x => x.NguoiDungID == userId)
                    .OrderByDescending(x => x.ID)
                    .FirstOrDefaultAsync();

                if (newest != null)
                {
                    newest.MacDinh = true;
                    await _context.SaveChangesAsync();
                }
            }

            return RedirectToAction(nameof(DiaChi), new { successMessage = "Đã xóa địa chỉ." });
        }
        // using Microsoft.AspNetCore.Http; // để dùng Session extensions

        [HttpGet]
        public async Task<IActionResult> ChuyenKhoan()
        {
            int? id = HttpContext.Session.GetInt32("PAY_DH_ID");
            if (id is null)
            {
                var userIdStr = User.FindFirst("ID")?.Value;
                if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Login", "Home");
                int userId = int.Parse(userIdStr);

                id = await _context.DonHang
                    .Where(d => d.NguoiDungID == userId
                                && d.TrangThaiID == 1
                                && d.PhuongThucThanhToan == PhuongThucThanhToan.ChuyenKhoan)
                    .OrderByDescending(d => d.NgayDatHang)
                    .Select(d => (int?)d.ID)
                    .FirstOrDefaultAsync();

                if (id is null) return RedirectToAction("DonHangCuaToi");
                HttpContext.Session.SetInt32("PAY_DH_ID", id.Value);
            }

            var dh = await _context.DonHang
                .Include(x => x.DonHang_ChiTiet!)
                .ThenInclude(x => x.SanPham)
                .FirstOrDefaultAsync(x => x.ID == id.Value);

            if (dh == null) return NotFound();
            HttpContext.Session.SetInt32("CHECK_DH_ID", dh.ID);
            TempData["CHECK_DH_ID"] = dh.ID;
            decimal total = dh.DonHang_ChiTiet!.Sum(c => c.SoLuong * c.DonGia);
            long amount = (long)Math.Round(total, 0, MidpointRounding.AwayFromZero);

            string addInfo = $"DH{dh.ID:00000000}_{dh.NguoiDungID}";

            string? qr = await _vietQr.GenerateAsync(amount, addInfo);

            var vm = new ChuyenKhoanVM
            {
                DonHang = dh,
                Amount = amount,
                AddInfo = addInfo,
                QrDataUrl = qr
            };

            return View(vm);
        }
        [HttpGet]
        public async Task<IActionResult> CheckTrangThaiDonHang()
        {
            var userIdStr = User.FindFirst("ID")?.Value;
            if (string.IsNullOrEmpty(userIdStr)) return RedirectToAction("Login", "Home");
            int userId = int.Parse(userIdStr);

            int? id = HttpContext.Session.GetInt32("CHECK_DH_ID");
            if (id == null && TempData.ContainsKey("CHECK_DH_ID"))
            {
                id = Convert.ToInt32(TempData["CHECK_DH_ID"]);
                HttpContext.Session.SetInt32("CHECK_DH_ID", id.Value);
            }
            if (id == null) return RedirectToAction("DonHangCuaToi");

            var don = await _context.DonHang
                .AsNoTracking()
                .Where(d => d.ID == id.Value && d.NguoiDungID == userId)
                .Select(d => new { d.ID, d.TrangThaiID })
                .FirstOrDefaultAsync();
            if (don == null) return NotFound();

            if (don.TrangThaiID >= 2)
                return RedirectToAction(nameof(DatHangThanhCong), new { id = don.ID });

            ViewBag.DonHangId = don.ID;
            ViewBag.CheckUrl = Url.Action(nameof(ApiTrangThaiDonHang));
            ViewBag.RedirectUrl = Url.Action(nameof(DatHangThanhCong), new { id = don.ID });
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> ApiTrangThaiDonHang()
        {
            var userIdStr = User.FindFirst("ID")?.Value;
            if (string.IsNullOrEmpty(userIdStr)) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var id = HttpContext.Session.GetInt32("CHECK_DH_ID");
            if (id == null) return BadRequest(new { message = "Session hết hạn." });

            var status = await _context.DonHang
                .AsNoTracking()
                .Where(d => d.ID == id.Value && d.NguoiDungID == userId)
                .Select(d => d.TrangThaiID)
                .FirstOrDefaultAsync();

            if (status == 0) return NotFound();
            return Json(new { statusId = status });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HuyDon(int id)
        {
            var userIdStr = User.FindFirst("ID")?.Value;
            if (string.IsNullOrEmpty(userIdStr))
                return RedirectToAction("Login", "Home");
            int userId = int.Parse(userIdStr);

            await using var tx = await _context.Database.BeginTransactionAsync();

            var dh = await _context.DonHang
                .Include(x => x.DonHang_ChiTiet)!.ThenInclude(ct => ct.SanPham)
                .FirstOrDefaultAsync(x => x.ID == id && x.NguoiDungID == userId);

            if (dh == null)
            {
                TempData["ThongBaoLoi"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("DonHangCuaToi");
            }

            if (dh.TrangThaiID != 1 && dh.TrangThaiID != 2)
            {
                TempData["ThongBaoLoi"] = "Đơn hàng không ở trạng thái cho phép hủy.";
                return RedirectToAction("DonHangCuaToi");
            }
            if (dh.DonHang_ChiTiet != null)
            {
                foreach (var ct in dh.DonHang_ChiTiet)
                {
                    if (ct.SanPham == null) continue;
                    ct.SanPham.SoLuong += ct.SoLuong;
                }
            }

            dh.TrangThaiID = 5;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["ThongBao"] = $"Đã hủy đơn #{dh.ID:00000000}.";
            return RedirectToAction("DonHangCuaToi");
        }

    }
}
