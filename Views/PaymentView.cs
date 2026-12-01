using TraGo.Models;

namespace TraGo.Views
{
    public class PaymentView
    {
        private readonly TrainView _trainView = new();

        public void ClearAndBanner(string? statusMessage = null) => _trainView.ClearAndBanner(statusMessage);

        public void DisplayUnpaidBookings(List<BookingSummary> bookings)
        {
            Console.WriteLine("\n--- DAFTAR PESANAN BELUM DIBAYAR (UNPAID) ---");
            if (bookings.Count == 0)
            {
                Console.WriteLine("[INFO] Tidak ada pesanan yang menunggu pembayaran.");
                return;
            }

            Console.WriteLine(new string('-', 95));
            Console.WriteLine($"| {"ID",-3} | {"Kode Booking",-18} | {"Kereta",-20} | {"Rute",-11} | {"Berangkat",-16} | {"Total",12} |");
            Console.WriteLine(new string('-', 95));
            foreach (var b in bookings)
            {
                Console.WriteLine($"| {b.Id,-3} | {b.BookingCode,-18} | {b.TrainName,-20} | {b.Route,-11} | {b.DepartureTime:yyyy-MM-dd HH:mm} | {b.TotalAmount,12:N0} |");
            }
            Console.WriteLine(new string('-', 95));
        }

        public string ShowPaymentMethodMenu()
        {
            Console.WriteLine("\nPilih Metode Pembayaran:");
            Console.WriteLine("1. Virtual Account BCA");
            Console.WriteLine("2. Virtual Account Mandiri");
            Console.WriteLine("3. E-Wallet GoPay");
            Console.WriteLine("4. E-Wallet OVO");
            Console.WriteLine("0. Batal");
            Console.Write("Pilih metode: ");
            return Console.ReadLine()?.Trim() ?? "";
        }

        public bool PromptPaymentConfirmation(string methodName, string bookingCode, decimal amount, string instructionDetail)
        {
            Console.WriteLine($"\n--- PEMBAYARAN {methodName.ToUpper()} ---");
            Console.WriteLine($"Kode Booking   : {bookingCode}");
            if (!string.IsNullOrEmpty(instructionDetail))
                Console.WriteLine($"Nomor VA       : {instructionDetail}");
            Console.WriteLine($"Total Tagihan  : Rp {amount:N0}");

            string prompt = string.IsNullOrEmpty(instructionDetail)
                ? "Masukkan PIN / konfirmasi bayar di aplikasi (ketik 'y' untuk bayar): "
                : "Konfirmasi transfer sudah dilakukan? (y/n): ";

            Console.Write(prompt);
            string confirm = Console.ReadLine()?.Trim() ?? "";
            return confirm.Equals("y", StringComparison.OrdinalIgnoreCase);
        }

        public void DisplayPaymentSuccess(string bookingCode, string receiptNote, List<string> redeemCodes)
        {
            Console.WriteLine("\n=============================================");
            Console.WriteLine("           PEMBAYARAN BERHASIL");
            Console.WriteLine("=============================================");
            Console.WriteLine($"Kode Booking : {bookingCode}");
            Console.WriteLine($"Keterangan   : {receiptNote}");
            Console.WriteLine("Kode Redeem Tiket Anda:");
            foreach (var code in redeemCodes)
            {
                Console.WriteLine($"  -> {code}");
            }
            Console.WriteLine("=============================================");
            Console.Write("Tekan Enter untuk kembali...");
            Console.ReadLine();
        }

        public void ShowAllBookingsForAdmin(List<BookingSummary> bookings)
        {
            ClearAndBanner();
            Console.WriteLine("\n--- DAFTAR SEMUA PEMESANAN (ADMIN) ---");
            if (bookings.Count == 0)
            {
                Console.WriteLine("[INFO] Belum ada data pemesanan.");
            }
            else
            {
                Console.WriteLine(new string('-', 122));
                Console.WriteLine($"| {"ID",-3} | {"Kode Booking",-18} | {"Customer",-16} | {"Kereta",-18} | {"Rute",-11} | {"Total",10} | {"Metode",-21} | {"Status",-7} |");
                Console.WriteLine(new string('-', 122));
                foreach (var b in bookings)
                {
                    Console.WriteLine($"| {b.Id,-3} | {b.BookingCode,-18} | {b.CustomerName,-16} | {b.TrainName,-18} | {b.Route,-11} | {b.TotalAmount,10:N0} | {b.PaymentMethod,-21} | {b.Status,-7} |");
                }
                Console.WriteLine(new string('-', 122));
            }

            Console.Write("\nTekan Enter untuk kembali ke Menu Admin...");
            Console.ReadLine();
        }

        public string PromptInput(string label) => _trainView.PromptInput(label);
    }
}
