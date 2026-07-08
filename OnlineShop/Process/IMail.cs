using OnlineShop.Models;

namespace OnlineShop.Process
{
    public interface IMail
    {
        Task GoiEmail(MailInfo mailInfo);
        Task GoiEmailDatHangThanhCong(DonHang donHang, MailInfo mailInfo);
    }
}
