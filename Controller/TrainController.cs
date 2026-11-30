using System.Globalization;
using TraGo.Models;
using TraGo.Views;

namespace TraGo.Controller
{
    public class TrainController
    {
        private readonly TrainModel _trainModel = new();
        private readonly TrainView _trainView = new();

        public void ManageSchedulesByAdmin()
        {
            string? feedback = null;

            while (true)
            {
                var schedules = _trainModel.GetAllSchedules();
                string choice = _trainView.ShowAdminScheduleMenu(schedules, feedback);
                feedback = null;

                if (choice == "0") break;

                switch (choice)
                {
                    case "1":
                        feedback = HandleCreateSchedule();
                        break;
                    case "2":
                        feedback = HandleUpdateSchedule();
                        break;
                    case "3":
                        feedback = HandleDeleteSchedule();
                        break;
                    default:
                        feedback = "[INFO] Pilihan tidak valid.";
                        break;
                }
            }
        }

        private string HandleCreateSchedule()
        {
            Console.WriteLine("\n--- TAMBAH JADWAL KERETA BARU ---");
            var trains = _trainModel.GetAllTrains();
            var stations = _trainModel.GetAllStations();

            if (stations.Count < 2)
                return "[GAGAL] Minimal harus ada 2 stasiun di database untuk membuat jadwal.";

            _trainView.DisplayTrains(trains);
            Console.WriteLine("  [0] Tambah Kereta Baru");
            if (!int.TryParse(_trainView.PromptInput("Pilih ID Kereta (atau 0 untuk buat baru): "), out int trainId))
                return "[GAGAL] ID Kereta harus berupa angka.";

            if (trainId == 0)
            {
                string trainName = _trainView.PromptInput("Nama Kereta Baru: ");
                if (string.IsNullOrWhiteSpace(trainName))
                    return "[GAGAL] Nama kereta tidak boleh kosong.";

                string classInput = _trainView.PromptInput("Kelas (Ekonomi / Bisnis / Eksekutif): ");
                if (!Enum.TryParse<TrainClass>(classInput, ignoreCase: true, out var trainClass))
                    return "[GAGAL] Kelas kereta tidak valid. Pilih Ekonomi, Bisnis, atau Eksekutif.";

                if (!int.TryParse(_trainView.PromptInput("Jumlah Kursi: "), out int totalSeats) || totalSeats <= 0)
                    return "[GAGAL] Jumlah kursi harus berupa angka lebih dari 0.";

                trainId = _trainModel.CreateTrain(trainName, trainClass, totalSeats);
            }
            else if (!trains.Any(t => t.Id == trainId))
            {
                return $"[GAGAL] Kereta dengan ID {trainId} tidak ditemukan.";
            }

            _trainView.DisplayStations(stations);
            if (!int.TryParse(_trainView.PromptInput("ID Stasiun Asal: "), out int originId) || !stations.Any(s => s.Id == originId))
                return "[GAGAL] ID Stasiun Asal tidak valid.";

            if (!int.TryParse(_trainView.PromptInput("ID Stasiun Tujuan: "), out int destId) || !stations.Any(s => s.Id == destId))
                return "[GAGAL] ID Stasiun Tujuan tidak valid.";

            if (originId == destId)
                return "[GAGAL] Stasiun asal dan tujuan tidak boleh sama.";

            string depInput = _trainView.PromptInput("Waktu Berangkat (yyyy-MM-dd HH:mm): ");
            if (!DateTime.TryParseExact(depInput, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var depTime))
                return "[GAGAL] Format waktu berangkat salah. Gunakan format yyyy-MM-dd HH:mm (contoh: 2026-12-05 08:30).";

            string arrInput = _trainView.PromptInput("Waktu Tiba (yyyy-MM-dd HH:mm): ");
            if (!DateTime.TryParseExact(arrInput, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var arrTime))
                return "[GAGAL] Format waktu tiba salah. Gunakan format yyyy-MM-dd HH:mm (contoh: 2026-12-05 14:30).";

            if (arrTime <= depTime)
                return "[GAGAL] Waktu tiba harus lebih lambat dari waktu berangkat.";

            if (!decimal.TryParse(_trainView.PromptInput("Harga Tiket (Rp): "), out decimal price) || price <= 0)
                return "[GAGAL] Harga tiket harus berupa angka lebih dari 0.";

            int newScheduleId = _trainModel.CreateSchedule(trainId, originId, destId, depTime, arrTime, price);
            return $"[SUKSES] Jadwal baru (ID: {newScheduleId}) beserta kursi berhasil ditambahkan!";
        }

        private string HandleUpdateSchedule()
        {
            if (!int.TryParse(_trainView.PromptInput("Masukkan ID Jadwal yang ingin diubah: "), out int scheduleId))
                return "[GAGAL] ID Jadwal harus berupa angka.";

            var existing = _trainModel.GetScheduleById(scheduleId);
            if (existing == null)
                return $"[GAGAL] Jadwal dengan ID {scheduleId} tidak ditemukan.";

            Console.WriteLine($"\nMengubah Jadwal: {existing.TrainName} ({existing.OriginCode} -> {existing.DestinationCode})");
            string depInput = _trainView.PromptInput($"Waktu Berangkat Baru [{existing.DepartureTime:yyyy-MM-dd HH:mm}] (kosongkan jika tetap): ");
            DateTime depTime = existing.DepartureTime;
            if (!string.IsNullOrWhiteSpace(depInput) &&
                !DateTime.TryParseExact(depInput, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out depTime))
            {
                return "[GAGAL] Format waktu berangkat salah.";
            }

            string arrInput = _trainView.PromptInput($"Waktu Tiba Baru [{existing.ArrivalTime:yyyy-MM-dd HH:mm}] (kosongkan jika tetap): ");
            DateTime arrTime = existing.ArrivalTime;
            if (!string.IsNullOrWhiteSpace(arrInput) &&
                !DateTime.TryParseExact(arrInput, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out arrTime))
            {
                return "[GAGAL] Format waktu tiba salah.";
            }

            if (arrTime <= depTime)
                return "[GAGAL] Waktu tiba harus lebih lambat dari waktu berangkat.";

            string priceInput = _trainView.PromptInput($"Harga Baru [{existing.Price:0}] (kosongkan jika tetap): ");
            decimal price = existing.Price;
            if (!string.IsNullOrWhiteSpace(priceInput) && (!decimal.TryParse(priceInput, out price) || price <= 0))
            {
                return "[GAGAL] Harga tiket harus berupa angka lebih dari 0.";
            }

            return _trainModel.UpdateSchedule(scheduleId, depTime, arrTime, price)
                ? $"[SUKSES] Jadwal ID {scheduleId} berhasil diperbarui."
                : $"[GAGAL] Gagal memperbarui jadwal ID {scheduleId}.";
        }

        private string HandleDeleteSchedule()
        {
            if (!int.TryParse(_trainView.PromptInput("Masukkan ID Jadwal yang akan dihapus: "), out int scheduleId))
                return "[GAGAL] ID Jadwal harus berupa angka.";

            var existing = _trainModel.GetScheduleById(scheduleId);
            if (existing == null)
                return $"[GAGAL] Jadwal dengan ID {scheduleId} tidak ditemukan.";

            string confirm = _trainView.PromptInput($"Yakin hapus jadwal {existing.TrainName} ({existing.OriginCode} -> {existing.DestinationCode})? (y/n): ");
            if (!confirm.Equals("y", StringComparison.OrdinalIgnoreCase))
                return "[INFO] Penghapusan jadwal dibatalkan.";

            if (_trainModel.DeleteSchedule(scheduleId, out string errorMsg))
                return $"[SUKSES] Jadwal ID {scheduleId} berhasil dihapus.";

            return string.IsNullOrWhiteSpace(errorMsg)
                ? $"[GAGAL] Gagal menghapus jadwal ID {scheduleId}."
                : $"[GAGAL] {errorMsg}";
        }
    }
}
