using System.Text.Json;

namespace BusTicketBookingSystem.Services
{
    public class SSLCommerzService
    {
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;
        private readonly ILogger<SSLCommerzService> _logger;

        public SSLCommerzService(
            IConfiguration configuration,
            HttpClient httpClient,
            ILogger<SSLCommerzService> logger)
        {
            _configuration = configuration;
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<string?> CreatePaymentSession(
            decimal amount,
            string transactionId,
            string customerName,
            string customerEmail,
            string customerPhone,
            string successUrl,
            string failUrl,
            string cancelUrl,
            string ipnUrl)
        {
            var storeId = _configuration["SSLCommerz:StoreId"];
            var storePassword = _configuration["SSLCommerz:StorePassword"];
            var isSandbox = _configuration.GetValue<bool>("SSLCommerz:IsSandbox", true);

            var url = isSandbox
                ? "https://sandbox-gw.sslcommerz.com/gwprocess/v4/api.php"
                : "https://securepay.sslcommerz.com/gwprocess/v4/api.php";

            if (string.IsNullOrWhiteSpace(storeId))
            {
                _logger.LogError("SSLCommerz StoreId is missing.");
                return null;
            }

            if (string.IsNullOrWhiteSpace(storePassword))
            {
                _logger.LogError("SSLCommerz StorePassword is missing.");
                return null;
            }

            if (amount < 10m || amount > 500000m)
            {
                _logger.LogError("SSLCommerz amount is outside the sandbox range: {Amount}", amount);
                return null;
            }

            var data = new Dictionary<string, string>
            {
                ["store_id"] = storeId,
                ["store_passwd"] = storePassword,
                ["total_amount"] = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                ["currency"] = "BDT",
                ["tran_id"] = transactionId,
                ["success_url"] = successUrl,
                ["fail_url"] = failUrl,
                ["cancel_url"] = cancelUrl,
                ["ipn_url"] = ipnUrl,
                ["cus_name"] = string.IsNullOrWhiteSpace(customerName) ? "BusGo Customer" : customerName,
                ["cus_email"] = string.IsNullOrWhiteSpace(customerEmail) ? "customer@busgo.com" : customerEmail,
                ["cus_phone"] = string.IsNullOrWhiteSpace(customerPhone) ? "01700000000" : customerPhone,
                ["cus_add1"] = "Dhaka",
                ["cus_city"] = "Dhaka",
                ["cus_postcode"] = "1000",
                ["cus_country"] = "Bangladesh",
                ["shipping_method"] = "NO",
                ["product_name"] = "BusGo Bus Ticket",
                ["product_category"] = "Travel",
                ["product_profile"] = "general",
                ["num_of_item"] = "1"
            };

            try
            {
                using var content = new FormUrlEncodedContent(data);

                _logger.LogInformation(
                    "Starting SSLCommerz {Mode} payment. TransactionId: {TransactionId}, Amount: {Amount}",
                    isSandbox ? "Sandbox" : "Live", transactionId, amount);

                using var response = await _httpClient.PostAsync(url, content);
                var responseText = await response.Content.ReadAsStringAsync();

                _logger.LogInformation(
                    "SSLCommerz HTTP {StatusCode}. Response: {Response}",
                    (int)response.StatusCode, responseText);

                if (!response.IsSuccessStatusCode || string.IsNullOrWhiteSpace(responseText))
                    return null;

                using var json = JsonDocument.Parse(responseText);
                var root = json.RootElement;

                var status = root.TryGetProperty("status", out var statusElement)
                    ? statusElement.GetString()
                    : null;

                if (!string.IsNullOrWhiteSpace(status) &&
                    !status.Equals("SUCCESS", StringComparison.OrdinalIgnoreCase))
                {
                    var reason = root.TryGetProperty("failedreason", out var reasonElement)
                        ? reasonElement.GetString()
                        : "Unknown SSLCommerz error.";

                    _logger.LogError(
                        "SSLCommerz initiation failed. Status: {Status}; Reason: {Reason}",
                        status, reason);
                    return null;
                }

                if (root.TryGetProperty("GatewayPageURL", out var gatewayElement))
                {
                    var gatewayUrl = gatewayElement.GetString();
                    if (!string.IsNullOrWhiteSpace(gatewayUrl))
                        return gatewayUrl;
                }

                _logger.LogError("SSLCommerz response did not contain GatewayPageURL.");
                return null;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "SSLCommerz returned invalid JSON.");
                return null;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Could not connect to SSLCommerz.");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected SSLCommerz error.");
                return null;
            }
        }
    }
}
