using Npgsql;

namespace TraGo.Models
{
    public class PassengerBookingInput
    {
        public int SeatId { get; set; }
        public string SeatNumber { get; set; } = string.Empty;
        public string PassengerName { get; set; } = string.Empty;
        public string PassengerNik { get; set; } = string.Empty;
    }

    public class BookingModel
    {
        private readonly Database _db = Database.Instance;

        public string? CreateBooking(int userId, int scheduleId, decimal ticketPrice, List<PassengerBookingInput> passengers, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (passengers.Count == 0)
            {
                errorMessage = "Minimal harus memilih 1 kursi.";
                return null;
            }

            using var conn = _db.GetConnection();
            using var tx = conn.BeginTransaction();

            try
            {
                // Validasi ketersediaan kursi di dalam transaksi
                foreach (var p in passengers)
                {
                    const string checkSeatSql = "SELECT is_available FROM schedule_seats WHERE id = @seat_id AND schedule_id = @sid FOR UPDATE;";
                    using var checkCmd = new NpgsqlCommand(checkSeatSql, conn, tx);
                    checkCmd.Parameters.AddWithValue("seat_id", p.SeatId);
                    checkCmd.Parameters.AddWithValue("sid", scheduleId);
                    var result = checkCmd.ExecuteScalar();
                    if (result == null || !(bool)result)
                    {
                        tx.Rollback();
                        errorMessage = $"Kursi {p.SeatNumber} sudah tidak tersedia.";
                        return null;
                    }
                }

                string bookingCode = $"TKT-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpper()}";
                decimal totalAmount = ticketPrice * passengers.Count;

                const string insertBookingSql = @"
                    INSERT INTO bookings (booking_code, user_id, schedule_id, total_amount, payment_method, status)
                    VALUES (@code, @uid, @sid, @total, NULL, 'UNPAID')
                    RETURNING id;";

                int bookingId;
                using (var bookCmd = new NpgsqlCommand(insertBookingSql, conn, tx))
                {
                    bookCmd.Parameters.AddWithValue("code", bookingCode);
                    bookCmd.Parameters.AddWithValue("uid", userId);
                    bookCmd.Parameters.AddWithValue("sid", scheduleId);
                    bookCmd.Parameters.AddWithValue("total", totalAmount);
                    bookingId = Convert.ToInt32(bookCmd.ExecuteScalar());
                }

                const string insertTicketSql = @"
                    INSERT INTO tickets (booking_id, seat_id, passenger_name, passenger_nik, redeem_code, status)
                    VALUES (@bid, @seat_id, @name, @nik, NULL, 'UNPAID');";

                const string lockSeatSql = @"
                    UPDATE schedule_seats
                    SET is_available = FALSE
                    WHERE id = @seat_id;";

                foreach (var p in passengers)
                {
                    using (var tktCmd = new NpgsqlCommand(insertTicketSql, conn, tx))
                    {
                        tktCmd.Parameters.AddWithValue("bid", bookingId);
                        tktCmd.Parameters.AddWithValue("seat_id", p.SeatId);
                        tktCmd.Parameters.AddWithValue("name", p.PassengerName);
                        tktCmd.Parameters.AddWithValue("nik", p.PassengerNik);
                        tktCmd.ExecuteNonQuery();
                    }

                    using (var seatCmd = new NpgsqlCommand(lockSeatSql, conn, tx))
                    {
                        seatCmd.Parameters.AddWithValue("seat_id", p.SeatId);
                        seatCmd.ExecuteNonQuery();
                    }
                }

                tx.Commit();
                return bookingCode;
            }
            catch (Exception ex)
            {
                tx.Rollback();
                errorMessage = $"Gagal membuat pesanan: {ex.Message}";
                return null;
            }
        }
    }
}
