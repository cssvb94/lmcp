using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text.Json;

namespace TestNamespace;


public class EmailService
{
    public async Task SendOrderConfirmationAsync(Order order, UserProfile user)
    {
        // Email sending logic
        Console.WriteLine($"Sending confirmation email to {user.Email} for order {order.Id}");
    }

    public async Task SendPaymentFailureNotificationAsync(Order order, UserProfile user, string reason)
    {
        // Email sending logic
        Console.WriteLine($"Sending payment failure notification to {user.Email}: {reason}");
    }
}
