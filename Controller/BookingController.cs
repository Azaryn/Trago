using System.Text.RegularExpressions;
using TraGo.Models;
using TraGo.Views;

namespace TraGo.Controller
{
    public class BookingController
    {
        private readonly TrainModel _trainModel = new();
        private readonly BookingModel _bookingModel = new();
        private readonly BookingView _bookingView = new();

        public void SearchAndBook(Customer customer)
        {
            string? feedback = null;
            int? filterOriginId = null;
            int? filterDestId = null;

            while (true)
            {
                var schedules = (filterOriginId.HasValue || filterDestId.HasValue)
                    ? _trainModel.SearchSchedules(filterOriginId, filterDestId)
                    : _trainModel.GetAllSchedules();

                string choice = _bookingView.ShowCustomerBookingMenu(schedules, feedback);
                feedback = null;

                if (choice == "0") break;

                switch (choice)
                {
                    case "1":
                        (filterOriginId, filterDestId, feedback) = HandleFilterSchedules();
                        break;
                    case "2":
                        filterOriginId = null;
                        filterDestId = null;
                        feedback = "[INFO] Menampilkan semua jadwal kereta.";
                        break;
                    case "3":
                        feedback = HandleCreateBooking(customer);
                        break;
                    default:
                        feedback = "[INFO] Pilihan tidak valid.";
                        break;
                }
            }
        }

        private (int? originId, int? destId, string feedback) HandleFilterSchedules()
        {
            var stations = _trainModel.GetAllStations();
            _bookingView.DisplayStations(stations);

            string origInput = _bookingView.PromptInput("ID Stasiun Asal (kosongkan untuk semua): ");
            int? originId = null;
            if (!string.IsNullOrWhiteSpace(origInput))
            {
                if (!int.TryParse(origInput, out int parsedOrig) || !stations.Any(s => s.Id == parsedOrig))
                    return (null, null, "[GAGAL] ID Stasiun Asal tidak valid.");
                originId = parsedOrig;
            }

            string destInput = _bookingView.PromptInput("ID Stasiun Tujuan (kosongkan untuk semua): ");
            int? destId = null;
            if (!string.IsNullOrWhiteSpace(destInput))
            {
                if (!int.TryParse(destInput, out int parsedDest) || !stations.Any(s => s.Id == parsedDest))
                    return (null, null, "[GAGAL] ID Stasiun Tujuan tidak valid.");
                destId = parsedDest;
            }

            if (originId.HasValue && destId.HasValue && originId == destId)
                return (null, null, "[GAGAL] Stasiun asal dan tujuan tidak boleh sama.");

            return (originId, destId, "[INFO] Filter jadwal diterapkan.");
        }

        private string HandleCreateBooking(Customer customer)
        {
            if (!int.TryParse(_bookingView.PromptInput("Masukkan ID Jadwal yang ingin dipesan: "), out int scheduleId))
                return "[GAGAL] ID Jadwal harus berupa angka.";

            var schedule = _trainModel.GetScheduleById(scheduleId);
            if (schedule == null)
                return $"[GAGAL] Jadwal dengan ID {scheduleId} tidak ditemukan.";

            var availableSeats = _trainModel.GetAvailableSeats(scheduleId);
            if (availableSeats.Count == 0)
                return "[GAGAL] Maaf, seluruh kursi pada jadwal ini sudah habis.";

            if (!int.TryParse(_bookingView.PromptInput($"Jumlah tiket yang ingin dipesan (tersedia {availableSeats.Count}): "), out int ticketCount) || ticketCount <= 0)
                return "[GAGAL] Jumlah tiket harus lebih dari 0.";

            if (ticketCount > availableSeats.Count)
                return $"[GAGAL] Kursi tidak mencukupi. Tersedia {availableSeats.Count} kursi.";

            var passengers = new List<PassengerBookingInput>();
            var selectedSeatIds = new HashSet<int>();

            for (int i = 1; i <= ticketCount; i++)
            {
                var remainingSeats = availableSeats.Where(s => !selectedSeatIds.Contains(s.Id)).ToList();
                _bookingView.DisplayAvailableSeats(remainingSeats);

                if (!int.TryParse(_bookingView.PromptInput($"Pilih ID Kursi untuk Penumpang #{i}: "), out int seatId))
                    return "[GAGAL] ID Kursi harus berupa angka.";

                var seat = remainingSeats.FirstOrDefault(s => s.Id == seatId);
                if (seat == null)
                    return "[GAGAL] ID Kursi tidak valid atau sudah dipilih.";

                string name = _bookingView.PromptInput($"Nama Penumpang #{i} (kosongkan jika '{customer.FullName}'): ");
                if (string.IsNullOrWhiteSpace(name)) name = customer.FullName;

                if (!Regex.IsMatch(name, @"^[a-zA-Z\s]+$") || name.Length < 2)
                    return "[GAGAL] Nama penumpang hanya boleh berisi huruf dan spasi (minimal 2 karakter).";

                string nik = _bookingView.PromptInput($"NIK Penumpang #{i} (16 digit, kosongkan jika '{customer.Nik}'): ");
                if (string.IsNullOrWhiteSpace(nik)) nik = customer.Nik;

                if (nik.Length != 16 || !nik.All(char.IsDigit))
                    return "[GAGAL] NIK penumpang wajib terdiri dari tepat 16 digit angka.";

                selectedSeatIds.Add(seat.Id);
                passengers.Add(new PassengerBookingInput
                {
                    SeatId = seat.Id,
                    SeatNumber = seat.SeatNumber,
                    PassengerName = name,
                    PassengerNik = nik
                });
            }

            string? bookingCode = _bookingModel.CreateBooking(customer.Id, scheduleId, schedule.Price, passengers, out string errorMsg);
            if (bookingCode == null)
                return $"[GAGAL] {errorMsg}";

            _bookingView.DisplayBookingSummary(bookingCode, schedule, passengers);
            return $"[SUKSES] Pemesanan berhasil dibuat dengan Kode Booking: {bookingCode} (Status: UNPAID).";
        }
    }
}
