using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text.Json;

namespace TestNamespace;


public class RefundResult
{
    public bool Success { get; set; }
    public string TransactionId { get; set; }
    public decimal RefundedAmount { get; set; }
}
