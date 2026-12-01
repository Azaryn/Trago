using TraGo.Models;
using TraGo.Views;

namespace TraGo.Controller
{
    public class PaymentController
    {
        private readonly BookingModel _bookingModel = new();
        private readonly PaymentView _paymentView = new();

        private static string GenerateRedeemCode()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            string randomPart = new string(Enumerable.Repeat(chars, 6)
                .Select(s => s[Random.Shared.Next(s.Length)]).ToArray());
            return $"RDM-{randomPart}";
        }

        public string Checkout(Customer customer)
        {
            _paymentView.ClearAndBanner();
            var unpaidBookings = _bookingModel.GetUnpaidBookingsByUser(customer.Id);
            _paymentView.DisplayUnpaidBookings(unpaidBookings);

            if (unpaidBookings.Count == 0)
            {
                _paymentView.PromptInput("\nTekan Enter untuk kembali...");
                return "[INFO] Tidak ada pesanan UNPAID untuk dibayar.";
            }

            if (!int.TryParse(_paymentView.PromptInput("\nMasukkan ID Pesanan yang ingin dibayar (0 untuk batal): "), out int bookingId))
                return "[GAGAL] ID Pesanan harus berupa angka.";

            if (bookingId == 0)
                return "[INFO] Pembayaran dibatalkan.";

            var target = unpaidBookings.FirstOrDefault(b => b.Id == bookingId);
            if (target == null)
                return $"[GAGAL] Pesanan dengan ID {bookingId} tidak ditemukan atau sudah dibayar.";

            string methodChoice = _paymentView.ShowPaymentMethodMenu();
            IPaymentStrategy? strategy = methodChoice switch
            {
                "1" => new VirtualAccountPaymentStrategy("BCA"),
                "2" => new VirtualAccountPaymentStrategy("Mandiri"),
                "3" => new EWalletPaymentStrategy("GoPay"),
                "4" => new EWalletPaymentStrategy("OVO"),
                _ => null
            };

            if (strategy == null)
                return methodChoice == "0" ? "[INFO] Pembayaran dibatalkan." : "[GAGAL] Metode pembayaran tidak valid.";

            string detail = strategy.GenerateInstructionDetail();
            bool isConfirmed = _paymentView.PromptPaymentConfirmation(strategy.MethodName, target.BookingCode, target.TotalAmount, detail);

            if (!strategy.ProcessPayment(target.BookingCode, target.TotalAmount, isConfirmed, detail, out string receiptNote))
                return $"[INFO] {receiptNote}";

            var redeemCodes = _bookingModel.CompleteBookingPayment(target.Id, strategy.MethodName, GenerateRedeemCode, out string errorMsg);
            if (redeemCodes.Count == 0 && !string.IsNullOrEmpty(errorMsg))
                return $"[GAGAL] {errorMsg}";

            _paymentView.DisplayPaymentSuccess(target.BookingCode, receiptNote, redeemCodes);
            return $"[SUKSES] Pembayaran {target.BookingCode} lunas! Status tiket kini PAID.";
        }

        public void ViewAllBookingsByAdmin()
        {
            var bookings = _bookingModel.GetAllBookings();
            _paymentView.ShowAllBookingsForAdmin(bookings);
        }
    }
}
