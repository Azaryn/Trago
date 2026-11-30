using TraGo.Models;

namespace TraGo.Views
{
    public class BookingView
    {
        private readonly TrainView _trainView = new();

        public string ShowCustomerBookingMenu(List<Schedule> schedules, string? statusMessage = null)
        {
            _trainView.ClearAndBanner(statusMessage);
            Console.WriteLine("\n--- CARI JADWAL & PESAN TIKET KERETA ---");
            _trainView.DisplayScheduleTable(schedules);

            Console.WriteLine("\n1. Cari Jadwal (Filter Stasiun Asal & Tujuan)");
            Console.WriteLine("2. Tampilkan Semua Jadwal");
            Console.WriteLine("3. Pesan Tiket");
            Console.WriteLine("0. Kembali");
            Console.Write("Pilih aksi: ");
            return Console.ReadLine()?.Trim() ?? "";
        }

        public void DisplayStations(List<Station> stations) => _trainView.DisplayStations(stations);

        public void DisplayAvailableSeats(List<ScheduleSeat> seats)
        {
            Console.WriteLine("\nKursi Tersedia:");
            for (int i = 0; i < seats.Count; i++)
            {
                Console.Write($"  [{seats[i].Id}] {seats[i].SeatNumber,-8}");
                if ((i + 1) % 4 == 0) Console.WriteLine();
            }
            if (seats.Count % 4 != 0) Console.WriteLine();
        }

        public void DisplayBookingSummary(string bookingCode, Schedule schedule, List<PassengerBookingInput> passengers)
        {
            Console.WriteLine("\n=============================================");
            Console.WriteLine("       RINGKASAN PEMESANAN (UNPAID)");
            Console.WriteLine("=============================================");
            Console.WriteLine($"Kode Booking : {bookingCode}");
            Console.WriteLine($"Kereta       : {schedule.TrainName} ({schedule.TrainClass})");
            Console.WriteLine($"Rute         : {schedule.OriginCode} -> {schedule.DestinationCode}");
            Console.WriteLine($"Berangkat    : {schedule.DepartureTime:yyyy-MM-dd HH:mm}");
            Console.WriteLine($"Total Bayar  : Rp {schedule.Price * passengers.Count:N0}");
            Console.WriteLine("Penumpang    :");
            foreach (var p in passengers)
            {
                Console.WriteLine($"  - Kursi {p.SeatNumber}: {p.PassengerName} (NIK: {p.PassengerNik})");
            }
            Console.WriteLine("=============================================");
            Console.WriteLine("Silakan lanjutkan ke menu Pembayaran (Checkout) untuk melunasi tiket.");
            Console.Write("Tekan Enter untuk melanjutkan...");
            Console.ReadLine();
        }

        public string PromptInput(string label) => _trainView.PromptInput(label);
    }
}
