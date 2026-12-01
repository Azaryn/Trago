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

    public class BookingSummary
    {
        public int Id { get; set; }
        public string BookingCode { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string TrainName { get; set; } = string.Empty;
        public string Route { get; set; } = string.Empty;
        public DateTime DepartureTime { get; set; }
        public decimal TotalAmount { get; set; }
        public string PaymentMethod { get; set; } = "-";
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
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

        public List<BookingSummary> GetUnpaidBookingsByUser(int userId)
        {
            const string sql = @"
                SELECT b.id, b.booking_code, u.full_name, t.name,
                       orig.code || ' -> ' || dest.code AS route,
                       s.departure_time, b.total_amount,
                       COALESCE(b.payment_method, '-'), b.status::text, b.created_at
                FROM bookings b
                JOIN users u ON b.user_id = u.id
                JOIN schedules s ON b.schedule_id = s.id
                JOIN trains t ON s.train_id = t.id
                JOIN stations orig ON s.origin_station_id = orig.id
                JOIN stations dest ON s.destination_station_id = dest.id
                WHERE b.user_id = @uid AND b.status = 'UNPAID'
                ORDER BY b.created_at DESC;";

            return QueryBookings(sql, cmd => cmd.Parameters.AddWithValue("uid", userId));
        }

        public List<BookingSummary> GetAllBookings()
        {
            const string sql = @"
                SELECT b.id, b.booking_code, u.full_name, t.name,
                       orig.code || ' -> ' || dest.code AS route,
                       s.departure_time, b.total_amount,
                       COALESCE(b.payment_method, '-'), b.status::text, b.created_at
                FROM bookings b
                JOIN users u ON b.user_id = u.id
                JOIN schedules s ON b.schedule_id = s.id
                JOIN trains t ON s.train_id = t.id
                JOIN stations orig ON s.origin_station_id = orig.id
                JOIN stations dest ON s.destination_station_id = dest.id
                ORDER BY b.created_at DESC, b.id DESC;";

            return QueryBookings(sql);
        }

        private List<BookingSummary> QueryBookings(string sql, Action<NpgsqlCommand>? configureParams = null)
        {
            var list = new List<BookingSummary>();
            using var conn = _db.GetConnection();
            using var cmd = new NpgsqlCommand(sql, conn);
            configureParams?.Invoke(cmd);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new BookingSummary
                {
                    Id = reader.GetInt32(0),
                    BookingCode = reader.GetString(1),
                    CustomerName = reader.GetString(2),
                    TrainName = reader.GetString(3),
                    Route = reader.GetString(4),
                    DepartureTime = reader.GetDateTime(5),
                    TotalAmount = reader.GetDecimal(6),
                    PaymentMethod = reader.GetString(7),
                    Status = reader.GetString(8),
                    CreatedAt = reader.GetDateTime(9)
                });
            }
            return list;
        }

        public List<string> CompleteBookingPayment(int bookingId, string paymentMethod, Func<string> generateRedeemCode, out string errorMessage)
        {
            errorMessage = string.Empty;
            var redeemCodes = new List<string>();
            using var conn = _db.GetConnection();
            using var tx = conn.BeginTransaction();

            try
            {
                const string updateBookingSql = @"
                    UPDATE bookings
                    SET status = 'PAID', payment_method = @method
                    WHERE id = @bid AND status = 'UNPAID';";

                using (var cmd = new NpgsqlCommand(updateBookingSql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("method", paymentMethod);
                    cmd.Parameters.AddWithValue("bid", bookingId);
                    if (cmd.ExecuteNonQuery() == 0)
                    {
                        tx.Rollback();
                        errorMessage = "Pesanan tidak ditemukan atau sudah dibayar.";
                        return redeemCodes;
                    }
                }

                var ticketIds = new List<int>();
                const string getTicketsSql = "SELECT id FROM tickets WHERE booking_id = @bid ORDER BY id ASC;";
                using (var cmd = new NpgsqlCommand(getTicketsSql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("bid", bookingId);
                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                        ticketIds.Add(reader.GetInt32(0));
                }

                const string updateTicketSql = @"
                    UPDATE tickets
                    SET status = 'PAID', redeem_code = @code
                    WHERE id = @tid;";

                foreach (int tid in ticketIds)
                {
                    string code = generateRedeemCode();
                    using var tktCmd = new NpgsqlCommand(updateTicketSql, conn, tx);
                    tktCmd.Parameters.AddWithValue("code", code);
                    tktCmd.Parameters.AddWithValue("tid", tid);
                    tktCmd.ExecuteNonQuery();
                    redeemCodes.Add(code);
                }

                tx.Commit();
                return redeemCodes;
            }
            catch (Exception ex)
            {
                tx.Rollback();
                errorMessage = $"Gagal memproses pembayaran: {ex.Message}";
                return new List<string>();
            }
        }
    }
}
