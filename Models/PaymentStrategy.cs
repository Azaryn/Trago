namespace TraGo.Models
{
    public interface IPaymentStrategy
    {
        string MethodName { get; }
        string GenerateInstructionDetail();
        bool ProcessPayment(string bookingCode, decimal amount, bool isConfirmed, string detail, out string receiptNote);
    }

    public class VirtualAccountPaymentStrategy : IPaymentStrategy
    {
        public string MethodName { get; }

        public VirtualAccountPaymentStrategy(string bankName)
        {
            MethodName = $"Virtual Account {bankName}";
        }

        public string GenerateInstructionDetail() => $"8808{Random.Shared.Next(10000000, 99999999)}";

        public bool ProcessPayment(string bookingCode, decimal amount, bool isConfirmed, string vaNumber, out string receiptNote)
        {
            if (!isConfirmed)
            {
                receiptNote = "Pembayaran Virtual Account dibatalkan.";
                return false;
            }

            receiptNote = $"Pembayaran berhasil melalui {MethodName} (VA: {vaNumber}).";
            return true;
        }
    }

    public class EWalletPaymentStrategy : IPaymentStrategy
    {
        public string MethodName { get; }

        public EWalletPaymentStrategy(string providerName)
        {
            MethodName = $"E-Wallet {providerName}";
        }

        public string GenerateInstructionDetail() => string.Empty;

        public bool ProcessPayment(string bookingCode, decimal amount, bool isConfirmed, string detail, out string receiptNote)
        {
            if (!isConfirmed)
            {
                receiptNote = "Pembayaran E-Wallet dibatalkan.";
                return false;
            }

            receiptNote = $"Pembayaran berhasil melalui {MethodName}.";
            return true;
        }
    }
}
