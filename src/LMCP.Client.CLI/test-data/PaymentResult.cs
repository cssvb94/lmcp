using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text.Json;

namespace TestNamespace;


public class PaymentResult
{
    public bool Success { get; set; }
    public string TransactionId { get; set; }
    public string FailureReason { get; set; }
}
