using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using OnlineShop.Models;

namespace OnlineShop.Process
{
    public class Mail : IMail
    {
        private readonly MailSettings _mailSettings;
        public Mail(IOptions<MailSettings> mailSettings)
        {
            _mailSettings = mailSettings.Value;
        }
        public async Task GoiEmail(MailInfo mailInfo)
        {
            var email = new MimeMessage();
            email.From.Add(new MailboxAddress(_mailSettings.DisplayName, _mailSettings.Address));
            email.To.Add(new MailboxAddress(null, mailInfo.ToEmail));
            email.Subject = mailInfo.Subject;
            var builder = new BodyBuilder();
            if (mailInfo.Attachments != null)
            {
                byte[] fileBytes;
                foreach (var file in mailInfo.Attachments)
                {
                    if (file.Length > 0)
                    {
                        using (var ms = new MemoryStream())
                        {
                            file.CopyTo(ms);
                            fileBytes = ms.ToArray();
                        }
                        builder.Attachments.Add(file.FileName, fileBytes, ContentType.Parse(file.ContentType));
                    }
                }
            }
            builder.HtmlBody = mailInfo.Body;
            email.Body = builder.ToMessageBody();
            var smtp = new SmtpClient();
            smtp.Connect(_mailSettings.Host, _mailSettings.Port, SecureSocketOptions.StartTls);
            smtp.Authenticate(_mailSettings.Address, _mailSettings.Password);
            await smtp.SendAsync(email);
            smtp.Disconnect(true);
        }
        public async Task GoiEmailDatHangThanhCong(DonHang donHang, MailInfo mailInfo)
        {
            string filePath = Path.Combine(Directory.GetCurrentDirectory(), "Emails", "DatHangThanhCong.html");
            string mailText = await File.ReadAllTextAsync(filePath);

            string chiTiet = "";
            int stt = 1;
            decimal tongTienSanPham = 0m;

            foreach (var item in donHang.DonHang_ChiTiet!)
            {
                chiTiet += "<tr>" +
                           $"<td>{stt}</td>" +
                           $"<td>{item.SanPham!.TenSanPham}</td>" +
                           $"<td style='text-align:center'>{item.SoLuong}</td>" +
                           $"<td style='text-align:right'>{string.Format("{0:N0}", item.DonGia)}</td>" +
                           $"<td style='text-align:right'>{string.Format("{0:N0}", item.SoLuong * item.DonGia)}<sup>đ</sup></td>" +
                           "</tr>";
                tongTienSanPham += item.SoLuong * item.DonGia;
                stt++;
            }

            decimal phiVanChuyen = 50000m;
            decimal tongThanhToan = tongTienSanPham + phiVanChuyen;

            string ptttLabel = donHang.PhuongThucThanhToan == PhuongThucThanhToan.ChuyenKhoan
                ? "Chuyển khoản (VietQR)"
                : "Thanh toán khi nhận hàng (COD)";

            mailText = mailText
                .Replace("[HoVaTen]", donHang.NguoiDung!.HoVaTen)
                .Replace("[DienThoaiGiaoHang]", donHang.DienThoaiGiaoHang)
                .Replace("[DiaChiGiaoHang]", donHang.DiaChiGiaoHang)
                .Replace("[PhuongThucThanhToan]", ptttLabel)
                .Replace("[DatHang_ChiTiet]", chiTiet)
                .Replace("[TongTienSanPham]", string.Format("{0:N0}", tongTienSanPham))
                .Replace("[PhiVanChuyen]", string.Format("{0:N0}", phiVanChuyen))
                .Replace("[TongThanhToan]", string.Format("{0:N0}", tongThanhToan));

            var email = new MimeMessage();
            email.From.Add(new MailboxAddress(_mailSettings.DisplayName, _mailSettings.Address));
            email.To.Add(new MailboxAddress(donHang.NguoiDung.HoVaTen, donHang.NguoiDung.Email));
            email.Subject = mailInfo.Subject;

            var builder = new BodyBuilder { HtmlBody = mailText };
            email.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            smtp.Connect(_mailSettings.Host, _mailSettings.Port, SecureSocketOptions.StartTls);
            smtp.Authenticate(_mailSettings.Address, _mailSettings.Password);
            await smtp.SendAsync(email);
            await smtp.DisconnectAsync(true);
        }

    }
}
