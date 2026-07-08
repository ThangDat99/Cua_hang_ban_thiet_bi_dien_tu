using Microsoft.Extensions.Options;

namespace OnlineShop.Services
{
    public class VietQrOptions
    {
        public string ClientId { get; set; } = "";
        public string ApiKey { get; set; } = "";
        public int AcqId { get; set; }
        public string AccountNo { get; set; } = "";
        public string AccountName { get; set; } = "";
        public string Template { get; set; } = "compact";
    }

    public class VietQrResponse
    {
        public int Code { get; set; }
        public string? Desc { get; set; }
        public VietQrData? Data { get; set; }
    }
    public class VietQrData
    {
        public string? QrDataURL { get; set; }
        public string? QrCode { get; set; } 
    }

    public class VietQRService
    {
        private readonly HttpClient _http;
        private readonly VietQrOptions _opt;

        public VietQRService(HttpClient http, IOptions<VietQrOptions> opt)
        {
            _http = http;
            _opt = opt.Value;
            _http.DefaultRequestHeaders.Add("x-client-id", _opt.ClientId);
            _http.DefaultRequestHeaders.Add("x-api-key", _opt.ApiKey);
        }

        public async Task<string?> GenerateAsync(long amount, string addInfo)
        {
            var payload = new
            {
                accountNo = _opt.AccountNo,
                accountName = _opt.AccountName,
                acqId = _opt.AcqId,
                amount = amount,
                addInfo = addInfo,
                format = "image",
                template = _opt.Template
            };

            var res = await _http.PostAsJsonAsync("https://api.vietqr.io/v2/generate", payload);
            res.EnsureSuccessStatusCode();
            var body = await res.Content.ReadFromJsonAsync<VietQrResponse>();
            if (body?.Code == 0 && !string.IsNullOrEmpty(body.Data?.QrDataURL))
                return body.Data.QrDataURL;

            return null;
        }
    }
}
