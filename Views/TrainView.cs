using TraGo.Models;

namespace TraGo.Views
{
    public class TrainView
    {
        public void ClearAndBanner(string? statusMessage = null)
        {
            Console.Write("\x1b[2J\x1b[3J\x1b[H");
            Console.Clear();
            if (!string.IsNullOrWhiteSpace(statusMessage))
            {
                Console.WriteLine(statusMessage);
                Console.WriteLine(new string('=', 105));
            }
        }

        public string ShowAdminScheduleMenu(List<Schedule> schedules, string? statusMessage = null)
        {
            ClearAndBanner(statusMessage);
            Console.WriteLine("\n--- MANAJEMEN JADWAL KERETA (ADMIN) ---");
            DisplayScheduleTable(schedules);

            Console.WriteLine("\n1. Tambah Jadwal Kereta");
            Console.WriteLine("2. Ubah Jadwal Kereta");
            Console.WriteLine("3. Hapus Jadwal Kereta");
            Console.WriteLine("0. Kembali");
            Console.Write("Pilih aksi: ");
            return Console.ReadLine()?.Trim() ?? "";
        }

        public void DisplayScheduleTable(List<Schedule> schedules)
        {
            if (schedules.Count == 0)
            {
                Console.WriteLine("[INFO] Belum ada jadwal kereta yang terdaftar.");
                return;
            }

            Console.WriteLine(new string('-', 105));
            Console.WriteLine($"| {"ID",-3} | {"Nama Kereta",-20} | {"Kelas",-10} | {"Rute",-11} | {"Berangkat",-16} | {"Tiba",-16} | {"Harga",10} | {"Kursi",7} |");
            Console.WriteLine(new string('-', 105));
            foreach (var s in schedules)
            {
                string route = $"{s.OriginCode} -> {s.DestinationCode}";
                string dep = s.DepartureTime.ToString("yyyy-MM-dd HH:mm");
                string arr = s.ArrivalTime.ToString("yyyy-MM-dd HH:mm");
                string seats = $"{s.AvailableSeats}/{s.TotalSeats}";
                Console.WriteLine($"| {s.Id,-3} | {s.TrainName,-20} | {s.TrainClass,-10} | {route,-11} | {dep,-16} | {arr,-16} | {s.Price,10:N0} | {seats,7} |");
            }
            Console.WriteLine(new string('-', 105));
        }

        public void DisplayTrains(List<Train> trains)
        {
            Console.WriteLine("\nDaftar Kereta Tersedia:");
            foreach (var t in trains)
            {
                Console.WriteLine($"  [{t.Id}] {t.Name} ({t.Class}) - {t.TotalSeats} kursi");
            }
        }

        public void DisplayStations(List<Station> stations)
        {
            Console.WriteLine("\nDaftar Stasiun:");
            foreach (var st in stations)
            {
                Console.WriteLine($"  [{st.Id}] {st.Code} - {st.Name} ({st.City})");
            }
        }

        public string PromptInput(string label)
        {
            Console.Write(label);
            return Console.ReadLine()?.Trim() ?? "";
        }
    }
}
