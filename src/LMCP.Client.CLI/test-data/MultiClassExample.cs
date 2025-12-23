using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text.Json;

namespace TestNamespace;

public class MultiClassExample
{
    private readonly HttpClient _httpClient;
    private readonly ILogger _logger;

    public MultiClassExample(HttpClient httpClient, ILogger logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<UserProfile> GetUserProfileAsync(int userId)
    {
        var response = await _httpClient.GetAsync($"api/users/{userId}");
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        var user = JsonSerializer.Deserialize<UserProfile>(json);

        return user;
    }

    public async Task<Order> CreateOrderAsync(UserProfile user, decimal amount)
    {
        var order = new Order
        {
            UserId = user.Id,
            Amount = amount,
            CreatedDate = DateTime.Now
        };

        // Save order logic here
        _logger.LogInformation("Created order for user {UserId}", user.Id);

        return order;
    }

    public async Task<PaymentResult> ProcessPaymentAsync(Order order, PaymentInfo paymentInfo)
    {
        var paymentProcessor = new PaymentProcessor(_httpClient);
        var result = await paymentProcessor.ProcessPaymentAsync(order, paymentInfo);

        if (result.Success)
        {
            _logger.LogInformation("Payment processed successfully for order {OrderId}", order.Id);
        }
        else
        {
            _logger.LogError("Payment failed: {Reason}", result.FailureReason);
        }

        return result;
    }

    public async Task SendConfirmationEmailAsync(Order order, UserProfile user)
    {
        var emailService = new EmailService();
        await emailService.SendOrderConfirmationAsync(order, user);
    }
}

public interface IPaymentGateway
{
    Task<PaymentResult> ChargeAsync(PaymentInfo payment, decimal amount);
    Task<RefundResult> RefundAsync(int orderId, decimal amount);
}

public interface ILogger
{
    void LogInformation(string message, params object[] args);
    void LogWarning(string message, params object[] args);
    void LogError(Exception ex, string message, params object[] args);
}

public class HeyThere : DateTime
{
    public int hey = 0;
}