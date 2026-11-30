using Npgsql;

namespace TraGo.Models
{
    public class TrainModel
    {
        private readonly Database _db = Database.Instance;

        public List<Station> GetAllStations()
        {
            var stations = new List<Station>();
            using var conn = _db.GetConnection();
            const string sql = "SELECT id, code, name, city FROM stations ORDER BY id ASC;";
            using var cmd = new NpgsqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                stations.Add(new Station
                {
                    Id = reader.GetInt32(0),
                    Code = reader.GetString(1),
                    Name = reader.GetString(2),
                    City = reader.GetString(3)
                });
            }
            return stations;
        }

        public List<Train> GetAllTrains()
        {
            var trains = new List<Train>();
            using var conn = _db.GetConnection();
            const string sql = "SELECT id, name, class, total_seats FROM trains ORDER BY id ASC;";
            using var cmd = new NpgsqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                if (!Enum.TryParse<TrainClass>(reader.GetString(2), ignoreCase: true, out var trainClass))
                    trainClass = TrainClass.Ekonomi;

                trains.Add(new Train
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Class = trainClass,
                    TotalSeats = reader.GetInt32(3)
                });
            }
            return trains;
        }

        public List<Schedule> GetAllSchedules()
        {
            var schedules = new List<Schedule>();
            using var conn = _db.GetConnection();
            const string sql = @"
                SELECT s.id, s.train_id, t.name, t.class::text, t.total_seats,
                       s.origin_station_id, orig.code, orig.name,
                       s.destination_station_id, dest.code, dest.name,
                       s.departure_time, s.arrival_time, s.price,
                       COALESCE((SELECT COUNT(*) FROM schedule_seats ss WHERE ss.schedule_id = s.id AND ss.is_available = TRUE), 0) AS available_seats
                FROM schedules s
                JOIN trains t ON s.train_id = t.id
                JOIN stations orig ON s.origin_station_id = orig.id
                JOIN stations dest ON s.destination_station_id = dest.id
                ORDER BY s.departure_time ASC, s.id ASC;";

            using var cmd = new NpgsqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                schedules.Add(MapReaderToSchedule(reader));
            }
            return schedules;
        }

        public List<Schedule> SearchSchedules(int? originStationId, int? destinationStationId)
        {
            var schedules = new List<Schedule>();
            using var conn = _db.GetConnection();
            const string sql = @"
                SELECT s.id, s.train_id, t.name, t.class::text, t.total_seats,
                       s.origin_station_id, orig.code, orig.name,
                       s.destination_station_id, dest.code, dest.name,
                       s.departure_time, s.arrival_time, s.price,
                       COALESCE((SELECT COUNT(*) FROM schedule_seats ss WHERE ss.schedule_id = s.id AND ss.is_available = TRUE), 0) AS available_seats
                FROM schedules s
                JOIN trains t ON s.train_id = t.id
                JOIN stations orig ON s.origin_station_id = orig.id
                JOIN stations dest ON s.destination_station_id = dest.id
                WHERE (@orig IS NULL OR s.origin_station_id = @orig)
                  AND (@dest IS NULL OR s.destination_station_id = @dest)
                ORDER BY s.departure_time ASC, s.id ASC;";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("orig", (object?)originStationId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("dest", (object?)destinationStationId ?? DBNull.Value);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                schedules.Add(MapReaderToSchedule(reader));
            }
            return schedules;
        }

        public List<ScheduleSeat> GetAvailableSeats(int scheduleId)
        {
            var seats = new List<ScheduleSeat>();
            using var conn = _db.GetConnection();
            const string sql = @"
                SELECT id, schedule_id, seat_number, is_available
                FROM schedule_seats
                WHERE schedule_id = @sid AND is_available = TRUE
                ORDER BY id ASC;";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("sid", scheduleId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                seats.Add(new ScheduleSeat
                {
                    Id = reader.GetInt32(0),
                    ScheduleId = reader.GetInt32(1),
                    SeatNumber = reader.GetString(2),
                    IsAvailable = reader.GetBoolean(3)
                });
            }
            return seats;
        }

        public Schedule? GetScheduleById(int scheduleId)
        {
            using var conn = _db.GetConnection();
            const string sql = @"
                SELECT s.id, s.train_id, t.name, t.class::text, t.total_seats,
                       s.origin_station_id, orig.code, orig.name,
                       s.destination_station_id, dest.code, dest.name,
                       s.departure_time, s.arrival_time, s.price,
                       COALESCE((SELECT COUNT(*) FROM schedule_seats ss WHERE ss.schedule_id = s.id AND ss.is_available = TRUE), 0) AS available_seats
                FROM schedules s
                JOIN trains t ON s.train_id = t.id
                JOIN stations orig ON s.origin_station_id = orig.id
                JOIN stations dest ON s.destination_station_id = dest.id
                WHERE s.id = @id;";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", scheduleId);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapReaderToSchedule(reader) : null;
        }

        private static Schedule MapReaderToSchedule(NpgsqlDataReader reader)
        {
            if (!Enum.TryParse<TrainClass>(reader.GetString(3), ignoreCase: true, out var trainClass))
                trainClass = TrainClass.Ekonomi;

            return new Schedule
            {
                Id = reader.GetInt32(0),
                TrainId = reader.GetInt32(1),
                TrainName = reader.GetString(2),
                TrainClass = trainClass,
                TotalSeats = reader.GetInt32(4),
                OriginStationId = reader.GetInt32(5),
                OriginCode = reader.GetString(6),
                OriginName = reader.GetString(7),
                DestinationStationId = reader.GetInt32(8),
                DestinationCode = reader.GetString(9),
                DestinationName = reader.GetString(10),
                DepartureTime = reader.GetDateTime(11),
                ArrivalTime = reader.GetDateTime(12),
                Price = reader.GetDecimal(13),
                AvailableSeats = Convert.ToInt32(reader.GetInt64(14))
            };
        }

        public int CreateTrain(string name, TrainClass trainClass, int totalSeats)
        {
            using var conn = _db.GetConnection();
            const string sql = @"
                INSERT INTO trains (name, class, total_seats)
                VALUES (@name, @class::train_class, @seats)
                RETURNING id;";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("name", name);
            cmd.Parameters.AddWithValue("class", trainClass.ToString());
            cmd.Parameters.AddWithValue("seats", totalSeats);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public int CreateSchedule(int trainId, int originId, int destinationId, DateTime departure, DateTime arrival, decimal price)
        {
            using var conn = _db.GetConnection();
            using var tx = conn.BeginTransaction();

            const string insertScheduleSql = @"
                INSERT INTO schedules (train_id, origin_station_id, destination_station_id, departure_time, arrival_time, price)
                VALUES (@train_id, @origin_id, @dest_id, @dep, @arr, @price)
                RETURNING id;";

            int scheduleId;
            using (var cmd = new NpgsqlCommand(insertScheduleSql, conn, tx))
            {
                cmd.Parameters.AddWithValue("train_id", trainId);
                cmd.Parameters.AddWithValue("origin_id", originId);
                cmd.Parameters.AddWithValue("dest_id", destinationId);
                cmd.Parameters.AddWithValue("dep", departure);
                cmd.Parameters.AddWithValue("arr", arrival);
                cmd.Parameters.AddWithValue("price", price);
                scheduleId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            // Ambil informasi kelas & jumlah kursi kereta untuk generate schedule_seats
            TrainClass trainClass = TrainClass.Ekonomi;
            int totalSeats = 50;
            const string trainInfoSql = "SELECT class::text, total_seats FROM trains WHERE id = @id;";
            using (var cmd = new NpgsqlCommand(trainInfoSql, conn, tx))
            {
                cmd.Parameters.AddWithValue("id", trainId);
                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    Enum.TryParse(reader.GetString(0), ignoreCase: true, out trainClass);
                    totalSeats = reader.GetInt32(1);
                }
            }

            string prefix = trainClass switch
            {
                TrainClass.Eksekutif => "EKS",
                TrainClass.Bisnis => "BIS",
                _ => "EKO"
            };

            const string insertSeatSql = @"
                INSERT INTO schedule_seats (schedule_id, seat_number, is_available)
                VALUES (@schedule_id, @seat_number, TRUE);";

            for (int i = 0; i < totalSeats; i++)
            {
                int row = (i / 4) + 1;
                char col = (char)('A' + (i % 4));
                string seatNumber = $"{prefix}-{row}{col}";

                using var seatCmd = new NpgsqlCommand(insertSeatSql, conn, tx);
                seatCmd.Parameters.AddWithValue("schedule_id", scheduleId);
                seatCmd.Parameters.AddWithValue("seat_number", seatNumber);
                seatCmd.ExecuteNonQuery();
            }

            tx.Commit();
            return scheduleId;
        }

        public bool UpdateSchedule(int scheduleId, DateTime departure, DateTime arrival, decimal price)
        {
            using var conn = _db.GetConnection();
            const string sql = @"
                UPDATE schedules
                SET departure_time = @dep, arrival_time = @arr, price = @price
                WHERE id = @id;";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("dep", departure);
            cmd.Parameters.AddWithValue("arr", arrival);
            cmd.Parameters.AddWithValue("price", price);
            cmd.Parameters.AddWithValue("id", scheduleId);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool DeleteSchedule(int scheduleId, out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                using var conn = _db.GetConnection();
                const string sql = "DELETE FROM schedules WHERE id = @id;";
                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("id", scheduleId);
                return cmd.ExecuteNonQuery() > 0;
            }
            catch (PostgresException ex) when (ex.SqlState == "23503")
            {
                errorMessage = "Jadwal tidak dapat dihapus karena sudah memiliki data pemesanan (booking).";
                return false;
            }
        }
    }
}
